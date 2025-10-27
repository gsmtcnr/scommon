using scommon.Auths;

namespace InterviewAI.Auths;

public static class AuthExtensions
{
    public static void LoadCurrentUser(this IServiceCollection serviceCollection)
    {
        serviceCollection.AddTransient<ICurrentUser>(provider =>
        {
            //TODO: get from jwt
            return new CurrentUser
            {
                Id = Guid.NewGuid(),
                Name = "System User",
                Email = "system@interviewai.com",
                Phone = ""
            };
        });
    }
}
