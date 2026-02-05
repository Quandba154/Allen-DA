namespace Allen.Domain;

public class FlashCardBulkActionResultModel
{
    public int SuccessCount { get; set; }
    public int SkippedCount { get; set; }
    public List<string> SkippedWords { get; set; } = new();
}
