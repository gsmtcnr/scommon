using Microsoft.AspNetCore.Mvc;
using scommon;
using InterviewAI.Features.Commands.Interviews;
using InterviewAI.Features.Commands.Scoring;
using InterviewAI.Features.Queries.Interviews;

namespace InterviewAI.Controllers;

[Route("api/interviews")]
public class InterviewsController : BaseApiController
{
    private readonly IMediator _mediator;

    public InterviewsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpPost("start")]
    public async Task<FeatureObjectResultModel<StartInterview.StartInterviewResponse>> StartInterview(
        [FromBody] StartInterview.StartInterviewCommand command,
        CancellationToken ct)
    {
        var result = await _mediator.SendAsync(command, ct);
        return result;
    }

    [HttpPost("message")]
    public async Task<FeatureObjectResultModel<SendMessage.SendMessageResponse>> SendMessage(
        [FromBody] SendMessage.SendMessageCommand command,
        CancellationToken ct)
    {
        var result = await _mediator.SendAsync(command, ct);
        return result;
    }

    [HttpPost("voice-message")]
    public async Task<FeatureObjectResultModel<SendVoiceMessage.SendVoiceMessageResponse>> SendVoiceMessage(
        [FromForm] Guid interviewId,
        [FromForm] IFormFile audioFile,
        CancellationToken ct)
    {
        byte[] audioData;
        using (var memoryStream = new MemoryStream())
        {
            await audioFile.CopyToAsync(memoryStream, ct);
            audioData = memoryStream.ToArray();
        }

        var command = new SendVoiceMessage.SendVoiceMessageCommand
        {
            InterviewId = interviewId,
            AudioData = audioData,
            FileName = audioFile.FileName
        };

        var result = await _mediator.SendAsync(command, ct);
        return result;
    }

    [HttpGet("{interviewId}")]
    public async Task<FeatureObjectResultModel<GetInterview.GetInterviewResponse>> GetInterview(
        Guid interviewId,
        CancellationToken ct)
    {
        var result = await _mediator.FetchAsync(new GetInterview.GetInterviewQuery
        {
            InterviewId = interviewId
        }, ct);

        return result;
    }

    [HttpPost("{interviewId}/score")]
    public async Task<FeatureObjectResultModel<GenerateScore.GenerateScoreResponse>> GenerateScore(
        Guid interviewId,
        CancellationToken ct)
    {
        var result = await _mediator.SendAsync(new GenerateScore.GenerateScoreCommand
        {
            InterviewId = interviewId
        }, ct);

        return result;
    }
}
