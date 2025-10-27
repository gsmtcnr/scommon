namespace InterviewAI.Services;

public static class ServiceExtensions
{
    public static void AddExternalServices(this IServiceCollection services, IConfiguration configuration)
    {
        // External services are already registered via IScopedDependency interface
        // This method can be used for additional configuration if needed

        // Configure HttpClient for services
        services.AddHttpClient();
    }
}
