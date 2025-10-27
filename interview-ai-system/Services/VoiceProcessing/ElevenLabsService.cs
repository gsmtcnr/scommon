using scommon;

namespace InterviewAI.Services.VoiceProcessing;

public class ElevenLabsService : IElevenLabsService, IScopedDependency
{
    private readonly ILogger<ElevenLabsService> _logger;
    private readonly IConfiguration _configuration;
    private readonly HttpClient _httpClient;

    public ElevenLabsService(ILogger<ElevenLabsService> logger, IConfiguration configuration, HttpClient httpClient)
    {
        _logger = logger;
        _configuration = configuration;
        _httpClient = httpClient;

        var apiKey = _configuration["ElevenLabs:ApiKey"];
        if (!string.IsNullOrEmpty(apiKey))
        {
            _httpClient.DefaultRequestHeaders.Add("xi-api-key", apiKey);
        }
    }

    public async Task<byte[]> TextToSpeechAsync(string text, CancellationToken cancellationToken = default)
    {
        try
        {
            // TODO: Implement actual ElevenLabs API call
            // For now, return empty byte array as mock
            _logger.LogInformation("TextToSpeech called for text: {Text}", text.Substring(0, Math.Min(50, text.Length)));

            await Task.Delay(100, cancellationToken); // Simulate API call

            return Array.Empty<byte>();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in TextToSpeech");
            throw;
        }
    }

    public async Task<string> SpeechToTextAsync(byte[] audioData, CancellationToken cancellationToken = default)
    {
        try
        {
            // TODO: Implement actual speech-to-text conversion
            // For now, return mock response
            _logger.LogInformation("SpeechToText called for audio data length: {Length}", audioData.Length);

            await Task.Delay(100, cancellationToken); // Simulate API call

            return "Mock transcribed text";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in SpeechToText");
            throw;
        }
    }
}
