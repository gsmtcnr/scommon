namespace InterviewAI.Services.VoiceProcessing;

public interface IElevenLabsService
{
    Task<byte[]> TextToSpeechAsync(string text, CancellationToken cancellationToken = default);
    Task<string> SpeechToTextAsync(byte[] audioData, CancellationToken cancellationToken = default);
}
