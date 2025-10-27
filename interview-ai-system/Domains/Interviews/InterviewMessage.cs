using scommon;
using scommon.Utils.Constants;

namespace InterviewAI.Domains.Interviews;

public class InterviewMessage : BaseUserTrackModel
{
    private InterviewMessage()
    {
    }

    #region Properties

    public Guid InterviewId { get; private set; }
    public string? Sender { get; private set; }
    public string? Content { get; private set; }
    public MessageType MessageType { get; private set; }
    public DateTime Timestamp { get; private set; }

    #endregion

    #region Relations

    public Interview? Interview { get; set; }

    #endregion

    #region Methods

    public static ResultDomain<InterviewMessage> Create(Guid interviewId, string sender, string content, MessageType messageType)
    {
        #region Validations

        if (interviewId == Guid.Empty)
        {
            return ResultDomain<InterviewMessage>.Error(new MessageItem
            {
                Code = CommonResourceConstants.COMMON_MESSAGE_VALUE_EMPTY,
                Property = nameof(InterviewId),
                Table = nameof(InterviewMessage),
            });
        }

        if (string.IsNullOrWhiteSpace(content))
        {
            return ResultDomain<InterviewMessage>.Error(new MessageItem
            {
                Code = CommonResourceConstants.COMMON_MESSAGE_VALUE_EMPTY,
                Property = nameof(Content),
                Table = nameof(InterviewMessage),
            });
        }

        #endregion

        var message = new InterviewMessage
        {
            InterviewId = interviewId,
            Sender = sender,
            Content = content,
            MessageType = messageType,
            Timestamp = DateTime.UtcNow
        };

        return ResultDomain<InterviewMessage>.Ok(message);
    }

    #endregion
}
