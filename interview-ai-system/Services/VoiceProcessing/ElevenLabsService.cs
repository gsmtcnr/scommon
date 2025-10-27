using scommon;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace InterviewAI.Services.VoiceProcessing;

public class ElevenLabsService : IElevenLabsService, IScopedDependency
{
    private readonly ILogger<ElevenLabsService> _logger;
    private readonly IConfiguration _configuration;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly string _apiKey;
    private readonly string _voiceId;
    private const string BaseUrl = "https://api.elevenlabs.io/v1";

    public ElevenLabsService(
        ILogger<ElevenLabsService> logger,
        IConfiguration configuration,
        IHttpClientFactory httpClientFactory)
    {
        _logger = logger;
        _configuration = configuration;
        _httpClientFactory = httpClientFactory;

        _apiKey = _configuration["ElevenLabs:ApiKey"] ?? throw new InvalidOperationException("ElevenLabs:ApiKey not configured");
        _voiceId = _configuration["ElevenLabs:VoiceId"] ?? "21m00Tcm4TlvDq8ikWAM"; // Default: Rachel voice
    }

    public async Task<byte[]> TextToSpeechAsync(string text, CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Converting text to speech: {Text}", text.Substring(0, Math.Min(50, text.Length)));

            var httpClient = _httpClientFactory.CreateClient();
            httpClient.DefaultRequestHeaders.Add("xi-api-key", _apiKey);

            var requestBody = new
            {
                text = text,
                model_id = "eleven_flash_v2_5", // Fastest model with 75ms latency
                voice_settings = new
                {
                    stability = 0.5,
                    similarity_boost = 0.75,
                    style = 0.0,
                    use_speaker_boost = true
                }
            };

            var response = await httpClient.PostAsJsonAsync(
                $"{BaseUrl}/text-to-speech/{_voiceId}",
                requestBody,
                cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                var errorContent = await response.Content.ReadAsStringAsync(cancellationToken);
                _logger.LogError("ElevenLabs API error: {StatusCode} - {Error}", response.StatusCode, errorContent);
                throw new HttpRequestException($"ElevenLabs API returned {response.StatusCode}: {errorContent}");
            }

            var audioBytes = await response.Content.ReadAsByteArrayAsync(cancellationToken);
            _logger.LogInformation("Successfully converted text to speech, audio size: {Size} bytes", audioBytes.Length);

            return audioBytes;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in TextToSpeech");
            throw;
        }
    }

    public async Task<string> SpeechToTextAsync(byte[] audioData, string fileName, CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Converting speech to text, file size: {Size} bytes", audioData.Length);

            var httpClient = _httpClientFactory.CreateClient();
            httpClient.DefaultRequestHeaders.Add("xi-api-key", _apiKey);

            using var content = new MultipartFormDataContent();
            var audioContent = new ByteArrayContent(audioData);
            audioContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("audio/mpeg");
            content.Add(audioContent, "audio", fileName);

            // Add model parameter
            content.Add(new StringContent("scribe_v1"), "model");

            var response = await httpClient.PostAsync($"{BaseUrl}/speech-to-text", content, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                var errorContent = await response.Content.ReadAsStringAsync(cancellationToken);
                _logger.LogError("ElevenLabs Scribe API error: {StatusCode} - {Error}", response.StatusCode, errorContent);
                throw new HttpRequestException($"ElevenLabs Scribe API returned {response.StatusCode}: {errorContent}");
            }

            var jsonResponse = await response.Content.ReadAsStringAsync(cancellationToken);
            var transcription = JsonSerializer.Deserialize<TranscriptionResponse>(jsonResponse, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

            _logger.LogInformation("Successfully transcribed speech to text");
            return transcription?.Text ?? string.Empty;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in SpeechToText");
            throw;
        }
    }

    public async Task<List<VoiceModel>> GetAvailableVoicesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Fetching available voices from ElevenLabs");

            var httpClient = _httpClientFactory.CreateClient();
            httpClient.DefaultRequestHeaders.Add("xi-api-key", _apiKey);

            var response = await httpClient.GetAsync($"{BaseUrl}/voices", cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                var errorContent = await response.Content.ReadAsStringAsync(cancellationToken);
                _logger.LogError("ElevenLabs API error: {StatusCode} - {Error}", response.StatusCode, errorContent);
                throw new HttpRequestException($"ElevenLabs API returned {response.StatusCode}");
            }

            var content = await response.Content.ReadAsStringAsync(cancellationToken);
            var voicesResponse = JsonSerializer.Deserialize<VoicesResponse>(content, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

            return voicesResponse?.Voices?.Select(v => new VoiceModel
            {
                VoiceId = v.VoiceId,
                Name = v.Name,
                Category = v.Category ?? "general"
            }).ToList() ?? new List<VoiceModel>();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching available voices");
            throw;
        }
    }

    private class TranscriptionResponse
    {
        [JsonPropertyName("text")]
        public string Text { get; set; } = string.Empty;

        [JsonPropertyName("language_code")]
        public string? LanguageCode { get; set; }
    }

    private class VoicesResponse
    {
        [JsonPropertyName("voices")]
        public List<Voice> Voices { get; set; } = new();
    }

    private class Voice
    {
        [JsonPropertyName("voice_id")]
        public string VoiceId { get; set; } = string.Empty;

        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("category")]
        public string? Category { get; set; }
    }
}
