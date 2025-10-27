using scommon;
using scommon.Utils.Constants;

namespace InterviewAI.Domains.Templates;

public class InterviewTemplate : BaseUserTrackModel
{
    private InterviewTemplate()
    {
        Questions = new List<TemplateQuestion>();
    }

    #region Properties

    public string? Name { get; private set; }
    public string? Description { get; private set; }
    public string? Position { get; private set; }
    public int? EstimatedDurationMinutes { get; private set; }
    public bool IsActive { get; private set; }

    #endregion

    #region Collections

    public ICollection<TemplateQuestion> Questions { get; set; }

    #endregion

    #region Methods

    public static ResultDomain<InterviewTemplate> Create(string name, string description, string position, int estimatedDurationMinutes)
    {
        #region Validations

        if (string.IsNullOrWhiteSpace(name))
        {
            return ResultDomain<InterviewTemplate>.Error(new MessageItem
            {
                Code = CommonResourceConstants.COMMON_MESSAGE_VALUE_EMPTY,
                Property = nameof(Name),
                Table = nameof(InterviewTemplate),
            });
        }

        if (string.IsNullOrWhiteSpace(position))
        {
            return ResultDomain<InterviewTemplate>.Error(new MessageItem
            {
                Code = CommonResourceConstants.COMMON_MESSAGE_VALUE_EMPTY,
                Property = nameof(Position),
                Table = nameof(InterviewTemplate),
            });
        }

        #endregion

        var template = new InterviewTemplate
        {
            Name = name,
            Description = description,
            Position = position,
            EstimatedDurationMinutes = estimatedDurationMinutes,
            IsActive = true
        };

        return ResultDomain<InterviewTemplate>.Ok(template);
    }

    public ResultDomain<TemplateQuestion> AddQuestion(string questionText, int orderIndex, QuestionCategory category)
    {
        var questionResult = TemplateQuestion.Create(Id, questionText, orderIndex, category);
        if (!questionResult.IsSuccess)
        {
            return questionResult;
        }

        Questions.Add(questionResult.Data!);
        return ResultDomain<TemplateQuestion>.Ok(questionResult.Data!);
    }

    public void Activate()
    {
        IsActive = true;
    }

    public void Deactivate()
    {
        IsActive = false;
    }

    #endregion
}
