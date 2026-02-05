using Google.Cloud.TextToSpeech.V1;

namespace Allen.Application;

[RegisterService(typeof(IGoogleTtsService))]
public class GoogleTtsService(TextToSpeechClient _client) : IGoogleTtsService
{
    public async Task<byte[]> SynthesizeAsync(string text, string lang)
    {
        if (string.IsNullOrWhiteSpace(text))
            throw new ArgumentException("Text cannot be empty", nameof(text));

        var input = new SynthesisInput { Text = text };

        // Cấu hình giọng nói
        var voice = new VoiceSelectionParams
        {
            LanguageCode = lang,
            Name = GetVoiceName(lang)
        };

        var config = new AudioConfig { AudioEncoding = AudioEncoding.Mp3 };

        try
        {
            var response = await _client.SynthesizeSpeechAsync(input, voice, config);
            return response.AudioContent.ToByteArray();
        }
        catch (Exception ex)
        {
            // Bạn có thể log lỗi ở đây
            throw new Exception($"Google TTS API Error: {ex.Message}");
        }
    }

    private string GetVoiceName(string lang)
    {
        return lang switch
        {
            "en-GB" => "en-GB-Neural2-B",
            "vi-VN" => "vi-VN-Neural2-A",
            "en-US" => "en-US-Neural2-J",
            _ => null // Để Google tự chọn giọng mặc định nếu không khớp
        };
    }
}