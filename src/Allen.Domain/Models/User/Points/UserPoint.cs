namespace Allen.Domain;

public class UserPoint
{
    public Guid UserId { get; set; }
    public string? UserName { get; set; }
    public int TotalPoints { get; set; }
    public int TotalCoints { get; set; }
}
