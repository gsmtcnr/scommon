using scommon;
using scommon.Utils.Constants;
using InterviewAI.Domains.Candidates;

namespace InterviewAI.Domains.Interviews;

public class Interview : BaseUserTrackModel
{
    private Interview()
    {
        Messages = new List<InterviewMessage>();
    }

    #region Properties

    public Guid CandidateId { get; private set; }
    public Guid? TemplateId { get; private set; }
    public InterviewStatus Status { get; private set; }
    public DateTime? StartedAt { get; private set; }
    public DateTime? EndedAt { get; private set; }
    public int CurrentQuestionIndex { get; private set; }
    public decimal? OverallScore { get; private set; }
    public string? AnalysisReport { get; private set; }
    public string? Notes { get; private set; }

    #endregion

    #region Relations

    public Candidate? Candidate { get; set; }

    #endregion

    #region Collections

    public ICollection<InterviewMessage> Messages { get; set; }

    #endregion

    #region Methods

    public static ResultDomain<Interview> Create(Guid candidateId, Guid? templateId)
    {
        #region Validations

        if (candidateId == Guid.Empty)
        {
            return ResultDomain<Interview>.Error(new MessageItem
            {
                Code = CommonResourceConstants.COMMON_MESSAGE_VALUE_EMPTY,
                Property = nameof(CandidateId),
                Table = nameof(Interview),
            });
        }

        #endregion

        var interview = new Interview
        {
            CandidateId = candidateId,
            TemplateId = templateId,
            Status = InterviewStatus.Created,
            CurrentQuestionIndex = 0
        };

        return ResultDomain<Interview>.Ok(interview);
    }

    public ResultDomain Start()
    {
        if (Status != InterviewStatus.Created)
        {
            return ResultDomain.Error(new MessageItem
            {
                Code = "INTERVIEW_ALREADY_STARTED",
                Table = nameof(Interview)
            });
        }

        Status = InterviewStatus.InProgress;
        StartedAt = DateTime.UtcNow;

        return ResultDomain.Ok();
    }

    public ResultDomain<InterviewMessage> AddMessage(string sender, string content, MessageType messageType)
    {
        if (Status != InterviewStatus.InProgress)
        {
            return ResultDomain<InterviewMessage>.Error(new MessageItem
            {
                Code = "INTERVIEW_NOT_IN_PROGRESS",
                Table = nameof(Interview)
            });
        }

        var messageResult = InterviewMessage.Create(Id, sender, content, messageType);
        if (!messageResult.IsSuccess)
        {
            return messageResult;
        }

        Messages.Add(messageResult.Data!);

        return ResultDomain<InterviewMessage>.Ok(messageResult.Data!);
    }

    public ResultDomain MoveToNextQuestion()
    {
        if (Status != InterviewStatus.InProgress)
        {
            return ResultDomain.Error(new MessageItem
            {
                Code = "INTERVIEW_NOT_IN_PROGRESS",
                Table = nameof(Interview)
            });
        }

        CurrentQuestionIndex++;
        return ResultDomain.Ok();
    }

    public ResultDomain End()
    {
        if (Status != InterviewStatus.InProgress)
        {
            return ResultDomain.Error(new MessageItem
            {
                Code = "INTERVIEW_NOT_IN_PROGRESS",
                Table = nameof(Interview)
            });
        }

        Status = InterviewStatus.Completed;
        EndedAt = DateTime.UtcNow;

        return ResultDomain.Ok();
    }

    public ResultDomain SetScore(decimal score, string analysisReport)
    {
        if (Status != InterviewStatus.Completed)
        {
            return ResultDomain.Error(new MessageItem
            {
                Code = "INTERVIEW_NOT_COMPLETED",
                Table = nameof(Interview)
            });
        }

        if (score < 0 || score > 100)
        {
            return ResultDomain.Error(new MessageItem
            {
                Code = "INVALID_SCORE_RANGE",
                Table = nameof(Interview)
            });
        }

        OverallScore = score;
        AnalysisReport = analysisReport;
        Status = InterviewStatus.Scored;

        return ResultDomain.Ok();
    }

    public void AddNotes(string notes)
    {
        Notes = notes;
    }

    #endregion
}

public enum InterviewStatus
{
    Created = 0,
    InProgress = 1,
    Completed = 2,
    Scored = 3,
    Cancelled = 4
}

public enum MessageType
{
    Question = 0,
    Answer = 1,
    System = 2
}
