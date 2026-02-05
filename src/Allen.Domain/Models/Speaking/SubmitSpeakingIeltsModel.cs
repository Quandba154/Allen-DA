namespace Allen.Domain;

public class SubmitSpeakingIeltsModel
{
	//public Guid QuestionId { get; set; }
	//public Guid SessionId { get; set; }
	//public int SectionIndex { get; set; }
	//public int Label { get; set; }
	public string Question { get; set; } = null!;
	public IFormFile AudioFile { get; set; } = null!;
	public string ReferenceText { get; set; } = string.Empty;
	public string? Accent { get; set; } = "US";
}
