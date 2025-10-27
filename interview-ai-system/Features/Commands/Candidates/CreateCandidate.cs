using FluentValidation;
using scommon;
using scommon.Utils.Constants;
using InterviewAI.Contexts;
using InterviewAI.Domains.Candidates;

namespace InterviewAI.Features.Commands.Candidates;

public static class CreateCandidate
{
    public class CreateCandidateCommand : Command<FeatureObjectResultModel<CreateCandidateResponse>>
    {
        public string? FirstName { get; set; }
        public string? LastName { get; set; }
        public string? Email { get; set; }
        public string? Phone { get; set; }
        public string? Position { get; set; }
        public int? YearsOfExperience { get; set; }
    }

    public class CreateCandidateResponse
    {
        public Guid Id { get; set; }
        public string? FullName { get; set; }
    }

    #region Validations

    public class CreateCandidateCommandValidation : AbstractValidator<CreateCandidateCommand>
    {
        public CreateCandidateCommandValidation()
        {
            RuleFor(x => x.FirstName)
                .NotEmpty().WithErrorCode(CommonResourceConstants.COMMON_MESSAGE_VALUE_EMPTY)
                .MaximumLength(100).WithErrorCode(CommonResourceConstants.COMMON_MESSAGE_VALUE_MAX_LENGHT_ERROR);

            RuleFor(x => x.LastName)
                .NotEmpty().WithErrorCode(CommonResourceConstants.COMMON_MESSAGE_VALUE_EMPTY)
                .MaximumLength(100).WithErrorCode(CommonResourceConstants.COMMON_MESSAGE_VALUE_MAX_LENGHT_ERROR);

            RuleFor(x => x.Email)
                .NotEmpty().WithErrorCode(CommonResourceConstants.COMMON_MESSAGE_VALUE_EMPTY)
                .EmailAddress().WithErrorCode("INVALID_EMAIL_FORMAT")
                .MaximumLength(256).WithErrorCode(CommonResourceConstants.COMMON_MESSAGE_VALUE_MAX_LENGHT_ERROR);

            RuleFor(x => x.Position)
                .NotEmpty().WithErrorCode(CommonResourceConstants.COMMON_MESSAGE_VALUE_EMPTY)
                .MaximumLength(200).WithErrorCode(CommonResourceConstants.COMMON_MESSAGE_VALUE_MAX_LENGHT_ERROR);
        }
    }

    #endregion

    public class CreateCandidateHandler : ICommandHandler<CreateCandidateCommand, FeatureObjectResultModel<CreateCandidateResponse>>
    {
        private readonly InterviewContext _dbContext;

        public CreateCandidateHandler(InterviewContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<FeatureObjectResultModel<CreateCandidateResponse>> HandleAsync(CreateCandidateCommand cmd, CancellationToken ct)
        {
            var candidateResult = Candidate.Create(
                cmd.FirstName!,
                cmd.LastName!,
                cmd.Email!,
                cmd.Phone,
                cmd.Position!,
                cmd.YearsOfExperience
            );

            if (!candidateResult.IsSuccess)
            {
                return FeatureObjectResultModel<CreateCandidateResponse>.Error(candidateResult.Messages);
            }

            await _dbContext.Set<Candidate>().AddAsync(candidateResult.Data!, ct);
            await _dbContext.SaveChangesAsync(ct);

            return FeatureObjectResultModel<CreateCandidateResponse>.Ok(new CreateCandidateResponse
            {
                Id = candidateResult.Data!.Id,
                FullName = candidateResult.Data!.GetFullName()
            });
        }
    }
}
