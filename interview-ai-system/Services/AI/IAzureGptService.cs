namespace InterviewAI.Services.AI;

public interface IAzureGptService
{
    Task<string> GenerateResponseAsync(string prompt, string systemMessage, CancellationToken cancellationToken = default);
    Task<string> AnalyzeAnswerAsync(string question, string answer, CancellationToken cancellationToken = default);
    Task<InterviewAnalysisResult> GenerateInterviewAnalysisAsync(List<InterviewQuestionAnswer> questionAnswers, CancellationToken cancellationToken = default);
}

public class InterviewQuestionAnswer
{
    public string Question { get; set; } = string.Empty;
    public string Answer { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
}

public class InterviewAnalysisResult
{
    public decimal OverallScore { get; set; }
    public string Summary { get; set; } = string.Empty;
    public List<CategoryScore> CategoryScores { get; set; } = new();
    public List<string> Strengths { get; set; } = new();
    public List<string> AreasForImprovement { get; set; } = new();
}

public class CategoryScore
{
    public string Category { get; set; } = string.Empty;
    public decimal Score { get; set; }
    public string Feedback { get; set; } = string.Empty;
}
