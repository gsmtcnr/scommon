using FluentValidation;
using Microsoft.EntityFrameworkCore;
using scommon;
using scommon.Utils.Constants;
using InterviewAI.Contexts;
using InterviewAI.Domains.Candidates;
using InterviewAI.Domains.Interviews;
using InterviewAI.Services.AI;
using InterviewAI.Services.VoiceProcessing;

namespace InterviewAI.Features.Commands.Interviews;

public static class StartInterview
{
    public class StartInterviewCommand : Command<FeatureObjectResultModel<StartInterviewResponse>>
    {
        public Guid CandidateId { get; set; }
        public Guid? TemplateId { get; set; }
    }

    public class StartInterviewResponse
    {
        public Guid InterviewId { get; set; }
        public string? FirstQuestion { get; set; }
        public string? FirstQuestionAudioBase64 { get; set; }
        public string? CandidateName { get; set; }
    }

    #region Validations

    public class StartInterviewCommandValidation : AbstractValidator<StartInterviewCommand>
    {
        public StartInterviewCommandValidation()
        {
            RuleFor(x => x.CandidateId)
                .NotEmpty().WithErrorCode(CommonResourceConstants.COMMON_MESSAGE_VALUE_EMPTY);
        }
    }

    public class Validator : IValidationHandler<StartInterviewCommand>
    {
        private readonly InterviewContext _dbContext;

        public Validator(InterviewContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<IResultModel> ValidateAsync(StartInterviewCommand cmd, CancellationToken cancellationToken)
        {
            var candidateExists = await _dbContext.Set<Candidate>()
                .AnyAsync(c => c.Id == cmd.CandidateId, cancellationToken);

            if (!candidateExists)
            {
                return FeatureResultModel.Error(new MessageItem
                {
                    Table = nameof(Candidate),
                    Property = nameof(cmd.CandidateId),
                    Code = CommonResourceConstants.COMMON_MESSAGE_RECORD_NOT_FOUND
                });
            }

            return FeatureResultModel.Ok();
        }
    }

    #endregion

    public class StartInterviewHandler : ICommandHandler<StartInterviewCommand, FeatureObjectResultModel<StartInterviewResponse>>
    {
        private readonly InterviewContext _dbContext;
        private readonly IAzureGptService _gptService;
        private readonly IElevenLabsService _elevenLabsService;
        private readonly ILogger<StartInterviewHandler> _logger;

        public StartInterviewHandler(
            InterviewContext dbContext,
            IAzureGptService gptService,
            IElevenLabsService elevenLabsService,
            ILogger<StartInterviewHandler> logger)
        {
            _dbContext = dbContext;
            _gptService = gptService;
            _elevenLabsService = elevenLabsService;
            _logger = logger;
        }

        public async Task<FeatureObjectResultModel<StartInterviewResponse>> HandleAsync(StartInterviewCommand cmd, CancellationToken ct)
        {
            var candidate = await _dbContext.Set<Candidate>()
                .FirstOrDefaultAsync(c => c.Id == cmd.CandidateId, ct);

            if (candidate == null)
            {
                return FeatureObjectResultModel<StartInterviewResponse>.NotFound();
            }

            // Create interview
            var interviewResult = Interview.Create(cmd.CandidateId, cmd.TemplateId);
            if (!interviewResult.IsSuccess)
            {
                return FeatureObjectResultModel<StartInterviewResponse>.Error(interviewResult.Messages);
            }

            var interview = interviewResult.Data!;

            // Start interview
            var startResult = interview.Start();
            if (!startResult.IsSuccess)
            {
                return FeatureObjectResultModel<StartInterviewResponse>.Error(startResult.Messages);
            }

            await _dbContext.Set<Interview>().AddAsync(interview, ct);
            await _dbContext.SaveChangesAsync(ct);

            // Generate first question
            var systemMessage = $@"You are an experienced HR interviewer conducting a job interview for the position of {candidate.Position}.
The candidate's name is {candidate.GetFullName()} and they have {candidate.YearsOfExperience ?? 0} years of experience.
Start the interview with a warm greeting and ask the first question. Keep it professional and friendly.";

            var prompt = "Please start the interview with a greeting and the first question.";

            var firstQuestion = await _gptService.GenerateResponseAsync(prompt, systemMessage, ct);

            // Add AI greeting as a message
            var messageResult = interview.AddMessage("AI Interviewer", firstQuestion, MessageType.Question);
            if (!messageResult.IsSuccess)
            {
                _logger.LogWarning("Failed to add first question message");
            }

            await _dbContext.SaveChangesAsync(ct);

            // Generate audio from first question using ElevenLabs
            string? audioBase64 = null;
            try
            {
                var audioBytes = await _elevenLabsService.TextToSpeechAsync(firstQuestion, ct);
                audioBase64 = Convert.ToBase64String(audioBytes);
                _logger.LogInformation("Generated audio for first question, size: {Size} bytes", audioBytes.Length);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to generate audio for first question, continuing without audio");
                // Continue without audio if TTS fails
            }

            return FeatureObjectResultModel<StartInterviewResponse>.Ok(new StartInterviewResponse
            {
                InterviewId = interview.Id,
                FirstQuestion = firstQuestion,
                FirstQuestionAudioBase64 = audioBase64,
                CandidateName = candidate.GetFullName()
            });
        }
    }
}
