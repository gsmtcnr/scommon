using Microsoft.EntityFrameworkCore;

namespace InterviewAI.Contexts;

public static class ContextExtensions
{
    public static void AddInMemoryContext(this IServiceCollection services)
    {
        services.AddDbContext<InterviewContext>(options =>
        {
            options.UseInMemoryDatabase("interview_ai_db");
        });
    }
}
