namespace Allen.Application;

public interface IGoogleTtsService
{
    Task<byte[]> SynthesizeAsync(string text, string lang);
}
