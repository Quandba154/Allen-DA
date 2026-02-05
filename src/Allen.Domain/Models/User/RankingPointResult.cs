namespace Allen.Domain;

public class RankingPointResult
{
	public List<RankingPoint> RankingPoints { get; set; } = new();
	public RankingPoint UserRankingPoint { get; set; } = null!;
}
public class RankingPoint
{
	public int Rank { get; set; }
	public string UserName { get; set; } = null!;
	public int TotalPoints { get; set; }
}