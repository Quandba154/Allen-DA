namespace Allen.Domain;

[Table("PointHistories")]
public class PointHistoryEntity : EntityBase<Guid>
{
	public Guid UserId { get; set; }
	public int Point { get; set; } = 0;
}
