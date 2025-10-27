using FluentValidation;
using Microsoft.EntityFrameworkCore;
using scommon;
using scommon.Utils.Constants;
using InterviewAI.Contexts;
using InterviewAI.Domains.Interviews;
using InterviewAI.Services.AI;
using InterviewAI.Services.VoiceProcessing;

namespace InterviewAI.Features.Commands.Interviews;

public static class SendVoiceMessage
{
    public class SendVoiceMessageCommand : Command<FeatureObjectResultModel<SendVoiceMessageResponse>>
    {
        public Guid InterviewId { get; set; }
        public byte[]? AudioData { get; set; }
        public string? FileName { get; set; }
    }

    public class SendVoiceMessageResponse
    {
        public Guid MessageId { get; set; }
        public string? TranscribedText { get; set; }
        public string? AIResponse { get; set; }
        public string? AIResponseAudioBase64 { get; set; }
        public bool IsInterviewCompleted { get; set; }
    }

    #region Validations

    public class SendVoiceMessageCommandValidation : AbstractValidator<SendVoiceMessageCommand>
    {
        public SendVoiceMessageCommandValidation()
        {
            RuleFor(x => x.InterviewId)
                .NotEmpty().WithErrorCode(CommonResourceConstants.COMMON_MESSAGE_VALUE_EMPTY);

            RuleFor(x => x.AudioData)
                .NotEmpty().WithErrorCode(CommonResourceConstants.COMMON_MESSAGE_VALUE_EMPTY)
                .Must(x => x == null || x.Length < 100 * 1024 * 1024) // 100MB limit
                .WithErrorCode("AUDIO_FILE_TOO_LARGE");

            RuleFor(x => x.FileName)
                .NotEmpty().WithErrorCode(CommonResourceConstants.COMMON_MESSAGE_VALUE_EMPTY);
        }
    }

    public class Validator : IValidationHandler<SendVoiceMessageCommand>
    {
        private readonly InterviewContext _dbContext;

        public Validator(InterviewContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<IResultModel> ValidateAsync(SendVoiceMessageCommand cmd, CancellationToken cancellationToken)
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

    public class SendVoiceMessageHandler : ICommandHandler<SendVoiceMessageCommand, FeatureObjectResultModel<SendVoiceMessageResponse>>
    {
        private readonly InterviewContext _dbContext;
        private readonly IAzureGptService _gptService;
        private readonly IElevenLabsService _elevenLabsService;
        private readonly ILogger<SendVoiceMessageHandler> _logger;

        public SendVoiceMessageHandler(
            InterviewContext dbContext,
            IAzureGptService gptService,
            IElevenLabsService elevenLabsService,
            ILogger<SendVoiceMessageHandler> logger)
        {
            _dbContext = dbContext;
            _gptService = gptService;
            _elevenLabsService = elevenLabsService;
            _logger = logger;
        }

        public async Task<FeatureObjectResultModel<SendVoiceMessageResponse>> HandleAsync(SendVoiceMessageCommand cmd, CancellationToken ct)
        {
            var interview = await _dbContext.Set<Interview>()
                .Include(i => i.Messages)
                .Include(i => i.Candidate)
                .FirstOrDefaultAsync(i => i.Id == cmd.InterviewId, ct);

            if (interview == null)
            {
                return FeatureObjectResultModel<SendVoiceMessageResponse>.NotFound();
            }

            // Step 1: Transcribe audio to text using ElevenLabs Scribe
            string transcribedText;
            try
            {
                transcribedText = await _elevenLabsService.SpeechToTextAsync(cmd.AudioData!, cmd.FileName!, ct);
                _logger.LogInformation("Transcribed audio to text: {Text}", transcribedText.Substring(0, Math.Min(100, transcribedText.Length)));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to transcribe audio");
                return FeatureObjectResultModel<SendVoiceMessageResponse>.Error(new MessageItem
                {
                    Code = "TRANSCRIPTION_FAILED",
                    Table = nameof(Interview)
                });
            }

            // Step 2: Add candidate's transcribed message
            var candidateMessageResult = interview.AddMessage(interview.Candidate!.GetFullName(), transcribedText, MessageType.Answer);
            if (!candidateMessageResult.IsSuccess)
            {
                return FeatureObjectResultModel<SendVoiceMessageResponse>.Error(candidateMessageResult.Messages);
            }

            await _dbContext.SaveChangesAsync(ct);

            // Step 3: Build conversation history for context
            var conversationHistory = string.Join("\n", interview.Messages
                .OrderBy(m => m.Timestamp)
                .Select(m => $"{m.Sender}: {m.Content}"));

            // Step 4: Generate AI response using GPT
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

            // Step 5: Add AI response message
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

            // Step 6: Generate audio from AI response using ElevenLabs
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

            return FeatureObjectResultModel<SendVoiceMessageResponse>.Ok(new SendVoiceMessageResponse
            {
                MessageId = aiMessageResult.Data?.Id ?? Guid.Empty,
                TranscribedText = transcribedText,
                AIResponse = aiResponse,
                AIResponseAudioBase64 = audioBase64,
                IsInterviewCompleted = isCompleted
            });
        }
    }
}
