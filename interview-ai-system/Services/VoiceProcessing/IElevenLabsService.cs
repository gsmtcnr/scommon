namespace InterviewAI.Services.VoiceProcessing;

public interface IElevenLabsService
{
    Task<byte[]> TextToSpeechAsync(string text, CancellationToken cancellationToken = default);
    Task<string> SpeechToTextAsync(byte[] audioData, string fileName, CancellationToken cancellationToken = default);
    Task<List<VoiceModel>> GetAvailableVoicesAsync(CancellationToken cancellationToken = default);
}

public class VoiceModel
{
    public string VoiceId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
}
