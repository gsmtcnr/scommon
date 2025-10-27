using Microsoft.AspNetCore.Mvc;
using scommon;
using InterviewAI.Features.Commands.Candidates;

namespace InterviewAI.Controllers;

[Route("api/candidates")]
public class CandidatesController : BaseApiController
{
    private readonly IMediator _mediator;

    public CandidatesController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpPost]
    public async Task<FeatureObjectResultModel<CreateCandidate.CreateCandidateResponse>> CreateCandidate(
        [FromBody] CreateCandidate.CreateCandidateCommand command,
        CancellationToken ct)
    {
        var result = await _mediator.SendAsync(command, ct);
        return result;
    }
}
