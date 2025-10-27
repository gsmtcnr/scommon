using scommon;
using scommon.Utils.Constants;

namespace InterviewAI.Domains.Templates;

public class TemplateQuestion : BaseUserTrackModel
{
    private TemplateQuestion()
    {
    }

    #region Properties

    public Guid TemplateId { get; private set; }
    public string? QuestionText { get; private set; }
    public int OrderIndex { get; private set; }
    public QuestionCategory Category { get; private set; }
    public string? ExpectedAnswerKeywords { get; private set; }

    #endregion

    #region Relations

    public InterviewTemplate? Template { get; set; }

    #endregion

    #region Methods

    public static ResultDomain<TemplateQuestion> Create(Guid templateId, string questionText, int orderIndex, QuestionCategory category)
    {
        #region Validations

        if (templateId == Guid.Empty)
        {
            return ResultDomain<TemplateQuestion>.Error(new MessageItem
            {
                Code = CommonResourceConstants.COMMON_MESSAGE_VALUE_EMPTY,
                Property = nameof(TemplateId),
                Table = nameof(TemplateQuestion),
            });
        }

        if (string.IsNullOrWhiteSpace(questionText))
        {
            return ResultDomain<TemplateQuestion>.Error(new MessageItem
            {
                Code = CommonResourceConstants.COMMON_MESSAGE_VALUE_EMPTY,
                Property = nameof(QuestionText),
                Table = nameof(TemplateQuestion),
            });
        }

        #endregion

        var question = new TemplateQuestion
        {
            TemplateId = templateId,
            QuestionText = questionText,
            OrderIndex = orderIndex,
            Category = category
        };

        return ResultDomain<TemplateQuestion>.Ok(question);
    }

    public void SetExpectedKeywords(string keywords)
    {
        ExpectedAnswerKeywords = keywords;
    }

    #endregion
}

public enum QuestionCategory
{
    Technical = 0,
    Behavioral = 1,
    Experience = 2,
    Situational = 3,
    Cultural = 4
}
