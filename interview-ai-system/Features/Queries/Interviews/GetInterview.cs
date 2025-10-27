using Microsoft.EntityFrameworkCore;
using scommon;
using InterviewAI.Contexts;
using InterviewAI.Domains.Interviews;

namespace InterviewAI.Features.Queries.Interviews;

public static class GetInterview
{
    public class GetInterviewQuery : Query<FeatureObjectResultModel<GetInterviewResponse>>
    {
        public Guid InterviewId { get; set; }
    }

    public class GetInterviewResponse
    {
        public Guid Id { get; set; }
        public Guid CandidateId { get; set; }
        public string? CandidateName { get; set; }
        public string? Position { get; set; }
        public InterviewStatus Status { get; set; }
        public DateTime? StartedAt { get; set; }
        public DateTime? EndedAt { get; set; }
        public decimal? OverallScore { get; set; }
        public string? AnalysisReport { get; set; }
        public List<MessageDto>? Messages { get; set; }
    }

    public class MessageDto
    {
        public Guid Id { get; set; }
        public string? Sender { get; set; }
        public string? Content { get; set; }
        public MessageType MessageType { get; set; }
        public DateTime Timestamp { get; set; }
    }

    public class GetInterviewHandler : IQueryHandler<GetInterviewQuery, FeatureObjectResultModel<GetInterviewResponse>>
    {
        private readonly InterviewContext _dbContext;

        public GetInterviewHandler(InterviewContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<FeatureObjectResultModel<GetInterviewResponse>> HandleAsync(GetInterviewQuery query, CancellationToken ct)
        {
            var interview = await _dbContext.Set<Interview>()
                .Include(i => i.Candidate)
                .Include(i => i.Messages)
                .AsNoTracking()
                .FirstOrDefaultAsync(i => i.Id == query.InterviewId, ct);

            if (interview == null)
            {
                return FeatureObjectResultModel<GetInterviewResponse>.NotFound();
            }

            var response = new GetInterviewResponse
            {
                Id = interview.Id,
                CandidateId = interview.CandidateId,
                CandidateName = interview.Candidate?.GetFullName(),
                Position = interview.Candidate?.Position,
                Status = interview.Status,
                StartedAt = interview.StartedAt,
                EndedAt = interview.EndedAt,
                OverallScore = interview.OverallScore,
                AnalysisReport = interview.AnalysisReport,
                Messages = interview.Messages
                    .OrderBy(m => m.Timestamp)
                    .Select(m => new MessageDto
                    {
                        Id = m.Id,
                        Sender = m.Sender,
                        Content = m.Content,
                        MessageType = m.MessageType,
                        Timestamp = m.Timestamp
                    }).ToList()
            };

            return FeatureObjectResultModel<GetInterviewResponse>.Ok(response);
        }
    }
}
