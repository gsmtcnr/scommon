using scommon;
using scommon.Utils.Constants;
using InterviewAI.Domains.Interviews;

namespace InterviewAI.Domains.Candidates;

public class Candidate : BaseUserTrackModel
{
    private Candidate()
    {
        Interviews = new List<Interview>();
    }

    #region Properties

    public string? FirstName { get; private set; }
    public string? LastName { get; private set; }
    public string? Email { get; private set; }
    public string? Phone { get; private set; }
    public string? Position { get; private set; }
    public int? YearsOfExperience { get; private set; }
    public string? Resume { get; private set; }

    #endregion

    #region Collections

    public ICollection<Interview> Interviews { get; set; }

    #endregion

    #region Methods

    public static ResultDomain<Candidate> Create(string firstName, string lastName, string email, string? phone, string position, int? yearsOfExperience)
    {
        #region Validations

        if (string.IsNullOrWhiteSpace(firstName))
        {
            return ResultDomain<Candidate>.Error(new MessageItem
            {
                Code = CommonResourceConstants.COMMON_MESSAGE_VALUE_EMPTY,
                Property = nameof(FirstName),
                Table = nameof(Candidate),
            });
        }

        if (string.IsNullOrWhiteSpace(lastName))
        {
            return ResultDomain<Candidate>.Error(new MessageItem
            {
                Code = CommonResourceConstants.COMMON_MESSAGE_VALUE_EMPTY,
                Property = nameof(LastName),
                Table = nameof(Candidate),
            });
        }

        if (string.IsNullOrWhiteSpace(email))
        {
            return ResultDomain<Candidate>.Error(new MessageItem
            {
                Code = CommonResourceConstants.COMMON_MESSAGE_VALUE_EMPTY,
                Property = nameof(Email),
                Table = nameof(Candidate),
            });
        }

        if (string.IsNullOrWhiteSpace(position))
        {
            return ResultDomain<Candidate>.Error(new MessageItem
            {
                Code = CommonResourceConstants.COMMON_MESSAGE_VALUE_EMPTY,
                Property = nameof(Position),
                Table = nameof(Candidate),
            });
        }

        #endregion

        var candidate = new Candidate
        {
            FirstName = firstName,
            LastName = lastName,
            Email = email,
            Phone = phone,
            Position = position,
            YearsOfExperience = yearsOfExperience
        };

        return ResultDomain<Candidate>.Ok(candidate);
    }

    public void UpdateResume(string resume)
    {
        Resume = resume;
    }

    public string GetFullName() => $"{FirstName} {LastName}";

    #endregion
}
