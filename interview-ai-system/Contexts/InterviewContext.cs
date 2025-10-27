using Microsoft.EntityFrameworkCore;
using scommon.Auths;
using scommon.DbSettings;

namespace InterviewAI.Contexts;

public class InterviewContext : BaseDbContext<InterviewContext>
{
    public InterviewContext(IServiceProvider serviceProvider, DbContextOptions<InterviewContext> option, ICurrentUser currentUser)
        : base(serviceProvider, option, currentUser)
    {
    }
}
