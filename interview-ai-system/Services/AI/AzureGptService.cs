using Azure;
using Azure.AI.OpenAI;
using OpenAI.Chat;
using scommon;
using System.Text.Json;

namespace InterviewAI.Services.AI;

public class AzureGptService : IAzureGptService, IScopedDependency
{
    private readonly ILogger<AzureGptService> _logger;
    private readonly IConfiguration _configuration;
    private readonly AzureOpenAIClient _client;
    private readonly string _deploymentName;

    public AzureGptService(ILogger<AzureGptService> logger, IConfiguration configuration)
    {
        _logger = logger;
        _configuration = configuration;

        var endpoint = _configuration["AzureOpenAI:Endpoint"] ?? throw new InvalidOperationException("Azure OpenAI Endpoint not configured");
        var apiKey = _configuration["AzureOpenAI:ApiKey"] ?? throw new InvalidOperationException("Azure OpenAI ApiKey not configured");
        _deploymentName = _configuration["AzureOpenAI:DeploymentName"] ?? "gpt-4";

        _client = new AzureOpenAIClient(new Uri(endpoint), new AzureKeyCredential(apiKey));
    }

    public async Task<string> GenerateResponseAsync(string prompt, string systemMessage, CancellationToken cancellationToken = default)
    {
        try
        {
            var chatClient = _client.GetChatClient(_deploymentName);

            var messages = new List<ChatMessage>
            {
                new SystemChatMessage(systemMessage),
                new UserChatMessage(prompt)
            };

            var response = await chatClient.CompleteChatAsync(messages, cancellationToken: cancellationToken);

            return response.Value.Content[0].Text;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating GPT response");
            throw;
        }
    }

    public async Task<string> AnalyzeAnswerAsync(string question, string answer, CancellationToken cancellationToken = default)
    {
        var systemMessage = @"You are an experienced HR interviewer. Analyze the candidate's answer to the interview question.
Provide constructive feedback focusing on:
- Relevance and completeness
- Technical accuracy (if applicable)
- Communication clarity
- Areas for improvement

Keep your feedback concise and professional.";

        var prompt = $@"Question: {question}

Candidate's Answer: {answer}

Please provide your analysis:";

        return await GenerateResponseAsync(prompt, systemMessage, cancellationToken);
    }

    public async Task<InterviewAnalysisResult> GenerateInterviewAnalysisAsync(List<InterviewQuestionAnswer> questionAnswers, CancellationToken cancellationToken = default)
    {
        try
        {
            var systemMessage = @"You are an experienced HR interviewer conducting a comprehensive interview analysis.
Provide a detailed evaluation in JSON format with the following structure:
{
    ""overallScore"": 0-100,
    ""summary"": ""overall assessment"",
    ""categoryScores"": [
        {
            ""category"": ""category name"",
            ""score"": 0-100,
            ""feedback"": ""specific feedback""
        }
    ],
    ""strengths"": [""strength 1"", ""strength 2""],
    ""areasForImprovement"": [""area 1"", ""area 2""]
}";

            var questionsText = string.Join("\n\n", questionAnswers.Select((qa, index) =>
                $"Q{index + 1} [{qa.Category}]: {qa.Question}\nA{index + 1}: {qa.Answer}"));

            var prompt = $@"Please analyze the following interview responses and provide a comprehensive evaluation:

{questionsText}

Provide your analysis in the specified JSON format:";

            var response = await GenerateResponseAsync(prompt, systemMessage, cancellationToken);

            // Parse JSON response
            var analysisResult = JsonSerializer.Deserialize<InterviewAnalysisResult>(response, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

            return analysisResult ?? new InterviewAnalysisResult
            {
                OverallScore = 0,
                Summary = "Failed to parse analysis"
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating interview analysis");
            return new InterviewAnalysisResult
            {
                OverallScore = 0,
                Summary = $"Analysis failed: {ex.Message}"
            };
        }
    }
}
