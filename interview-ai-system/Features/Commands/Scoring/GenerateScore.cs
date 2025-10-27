using FluentValidation;
using Microsoft.EntityFrameworkCore;
using scommon;
using scommon.Utils.Constants;
using InterviewAI.Contexts;
using InterviewAI.Domains.Interviews;
using InterviewAI.Services.AI;

namespace InterviewAI.Features.Commands.Scoring;

public static class GenerateScore
{
    public class GenerateScoreCommand : Command<FeatureObjectResultModel<GenerateScoreResponse>>
    {
        public Guid InterviewId { get; set; }
    }

    public class GenerateScoreResponse
    {
        public Guid InterviewId { get; set; }
        public decimal OverallScore { get; set; }
        public string? Summary { get; set; }
        public List<CategoryScoreDto>? CategoryScores { get; set; }
    }

    public class CategoryScoreDto
    {
        public string? Category { get; set; }
        public decimal Score { get; set; }
        public string? Feedback { get; set; }
    }

    #region Validations

    public class GenerateScoreCommandValidation : AbstractValidator<GenerateScoreCommand>
    {
        public GenerateScoreCommandValidation()
        {
            RuleFor(x => x.InterviewId)
                .NotEmpty().WithErrorCode(CommonResourceConstants.COMMON_MESSAGE_VALUE_EMPTY);
        }
    }

    public class Validator : IValidationHandler<GenerateScoreCommand>
    {
        private readonly InterviewContext _dbContext;

        public Validator(InterviewContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<IResultModel> ValidateAsync(GenerateScoreCommand cmd, CancellationToken cancellationToken)
        {
            var interview = await _dbContext.Set<Interview>()
                .FirstOrDefaultAsync(i => i.Id == cmd.InterviewId, cancellationToken);

            if (interview == null)
            {
                return FeatureResultModel.Error(new MessageItem
                {
                    Table = nameof(Interview),
                    Property = nameof(cmd.InterviewId),
                    Code = CommonResourceConstants.COMMON_MESSAGE_RECORD_NOT_FOUND
                });
            }

            if (interview.Status != InterviewStatus.Completed)
            {
                return FeatureResultModel.Error(new MessageItem
                {
                    Table = nameof(Interview),
                    Code = "INTERVIEW_NOT_COMPLETED"
                });
            }

            return FeatureResultModel.Ok();
        }
    }

    #endregion

    public class GenerateScoreHandler : ICommandHandler<GenerateScoreCommand, FeatureObjectResultModel<GenerateScoreResponse>>
    {
        private readonly InterviewContext _dbContext;
        private readonly IAzureGptService _gptService;

        public GenerateScoreHandler(InterviewContext dbContext, IAzureGptService gptService)
        {
            _dbContext = dbContext;
            _gptService = gptService;
        }

        public async Task<FeatureObjectResultModel<GenerateScoreResponse>> HandleAsync(GenerateScoreCommand cmd, CancellationToken ct)
        {
            var interview = await _dbContext.Set<Interview>()
                .Include(i => i.Messages)
                .Include(i => i.Candidate)
                .FirstOrDefaultAsync(i => i.Id == cmd.InterviewId, ct);

            if (interview == null)
            {
                return FeatureObjectResultModel<GenerateScoreResponse>.NotFound();
            }

            // Prepare question-answer pairs
            var messages = interview.Messages.OrderBy(m => m.Timestamp).ToList();
            var questionAnswers = new List<InterviewQuestionAnswer>();

            for (int i = 0; i < messages.Count - 1; i++)
            {
                if (messages[i].MessageType == MessageType.Question &&
                    i + 1 < messages.Count &&
                    messages[i + 1].MessageType == MessageType.Answer)
                {
                    questionAnswers.Add(new InterviewQuestionAnswer
                    {
                        Question = messages[i].Content ?? "",
                        Answer = messages[i + 1].Content ?? "",
                        Category = "General"
                    });
                }
            }

            // Generate analysis
            var analysisResult = await _gptService.GenerateInterviewAnalysisAsync(questionAnswers, ct);

            // Set score in interview
            var scoreResult = interview.SetScore(analysisResult.OverallScore, analysisResult.Summary);
            if (!scoreResult.IsSuccess)
            {
                return FeatureObjectResultModel<GenerateScoreResponse>.Error(scoreResult.Messages);
            }

            await _dbContext.SaveChangesAsync(ct);

            return FeatureObjectResultModel<GenerateScoreResponse>.Ok(new GenerateScoreResponse
            {
                InterviewId = interview.Id,
                OverallScore = analysisResult.OverallScore,
                Summary = analysisResult.Summary,
                CategoryScores = analysisResult.CategoryScores?.Select(cs => new CategoryScoreDto
                {
                    Category = cs.Category,
                    Score = cs.Score,
                    Feedback = cs.Feedback
                }).ToList()
            });
        }
    }
}
