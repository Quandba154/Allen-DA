namespace Allen.Domain;

public class SpeakingQuestionScoreCache
{
	public int Part { get; set; }
	public int QuestionNumber { get; set; }
	public double TaskResponse { get; set; }
	public double Fluency { get; set; }
	public double Lexical { get; set; }
	public double Grammar { get; set; }

	public DateTime SubmittedAt { get; set; }
}
