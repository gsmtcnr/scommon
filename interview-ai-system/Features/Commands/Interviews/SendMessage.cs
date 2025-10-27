using FluentValidation;
using Microsoft.EntityFrameworkCore;
using scommon;
using scommon.Utils.Constants;
using InterviewAI.Contexts;
using InterviewAI.Domains.Interviews;
using InterviewAI.Services.AI;
using InterviewAI.Services.VoiceProcessing;

namespace InterviewAI.Features.Commands.Interviews;

public static class SendMessage
{
    public class SendMessageCommand : Command<FeatureObjectResultModel<SendMessageResponse>>
    {
        public Guid InterviewId { get; set; }
        public string? Message { get; set; }
    }

    public class SendMessageResponse
    {
        public Guid MessageId { get; set; }
        public string? AIResponse { get; set; }
        public string? AIResponseAudioBase64 { get; set; }
        public bool IsInterviewCompleted { get; set; }
    }

    #region Validations

    public class SendMessageCommandValidation : AbstractValidator<SendMessageCommand>
    {
        public SendMessageCommandValidation()
        {
            RuleFor(x => x.InterviewId)
                .NotEmpty().WithErrorCode(CommonResourceConstants.COMMON_MESSAGE_VALUE_EMPTY);

            RuleFor(x => x.Message)
                .NotEmpty().WithErrorCode(CommonResourceConstants.COMMON_MESSAGE_VALUE_EMPTY)
                .MaximumLength(4000).WithErrorCode(CommonResourceConstants.COMMON_MESSAGE_VALUE_MAX_LENGHT_ERROR);
        }
    }

    public class Validator : IValidationHandler<SendMessageCommand>
    {
        private readonly InterviewContext _dbContext;

        public Validator(InterviewContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<IResultModel> ValidateAsync(SendMessageCommand cmd, CancellationToken cancellationToken)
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

            if (interview.Status != InterviewStatus.InProgress)
            {
                return FeatureResultModel.Error(new MessageItem
                {
                    Table = nameof(Interview),
                    Code = "INTERVIEW_NOT_IN_PROGRESS"
                });
            }

            return FeatureResultModel.Ok();
        }
    }

    #endregion

    public class SendMessageHandler : ICommandHandler<SendMessageCommand, FeatureObjectResultModel<SendMessageResponse>>
    {
        private readonly InterviewContext _dbContext;
        private readonly IAzureGptService _gptService;
        private readonly IElevenLabsService _elevenLabsService;
        private readonly ILogger<SendMessageHandler> _logger;

        public SendMessageHandler(
            InterviewContext dbContext,
            IAzureGptService gptService,
            IElevenLabsService elevenLabsService,
            ILogger<SendMessageHandler> logger)
        {
            _dbContext = dbContext;
            _gptService = gptService;
            _elevenLabsService = elevenLabsService;
            _logger = logger;
        }

        public async Task<FeatureObjectResultModel<SendMessageResponse>> HandleAsync(SendMessageCommand cmd, CancellationToken ct)
        {
            var interview = await _dbContext.Set<Interview>()
                .Include(i => i.Messages)
                .Include(i => i.Candidate)
                .FirstOrDefaultAsync(i => i.Id == cmd.InterviewId, ct);

            if (interview == null)
            {
                return FeatureObjectResultModel<SendMessageResponse>.NotFound();
            }

            // Add candidate's message
            var candidateMessageResult = interview.AddMessage(interview.Candidate!.GetFullName(), cmd.Message!, MessageType.Answer);
            if (!candidateMessageResult.IsSuccess)
            {
                return FeatureObjectResultModel<SendMessageResponse>.Error(candidateMessageResult.Messages);
            }

            await _dbContext.SaveChangesAsync(ct);

            // Build conversation history for context
            var conversationHistory = string.Join("\n", interview.Messages
                .OrderBy(m => m.Timestamp)
                .Select(m => $"{m.Sender}: {m.Content}"));

            // Generate AI response
            var systemMessage = $@"You are an experienced HR interviewer conducting a job interview for the position of {interview.Candidate!.Position}.
Continue the interview naturally based on the conversation history.
Ask follow-up questions or move to the next topic as appropriate.
After about 5-7 questions, politely end the interview by thanking the candidate.
If you decide to end the interview, include the phrase '[END_INTERVIEW]' at the end of your response.";

            var prompt = $@"Conversation history:
{conversationHistory}

Based on the candidate's last response and the conversation flow, provide your next question or closing statement:";

            var aiResponse = await _gptService.GenerateResponseAsync(prompt, systemMessage, ct);

            // Check if interview should end
            var isCompleted = aiResponse.Contains("[END_INTERVIEW]");
            aiResponse = aiResponse.Replace("[END_INTERVIEW]", "").Trim();

            // Add AI response
            var aiMessageResult = interview.AddMessage("AI Interviewer", aiResponse, MessageType.Question);
            if (!aiMessageResult.IsSuccess)
            {
                _logger.LogWarning("Failed to add AI response message");
            }

            // End interview if needed
            if (isCompleted)
            {
                interview.End();
            }
            else
            {
                interview.MoveToNextQuestion();
            }

            await _dbContext.SaveChangesAsync(ct);

            // Generate audio from AI response using ElevenLabs
            string? audioBase64 = null;
            try
            {
                var audioBytes = await _elevenLabsService.TextToSpeechAsync(aiResponse, ct);
                audioBase64 = Convert.ToBase64String(audioBytes);
                _logger.LogInformation("Generated audio for AI response, size: {Size} bytes", audioBytes.Length);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to generate audio for AI response, continuing without audio");
                // Continue without audio if TTS fails
            }

            return FeatureObjectResultModel<SendMessageResponse>.Ok(new SendMessageResponse
            {
                MessageId = aiMessageResult.Data?.Id ?? Guid.Empty,
                AIResponse = aiResponse,
                AIResponseAudioBase64 = audioBase64,
                IsInterviewCompleted = isCompleted
            });
        }
    }
}
