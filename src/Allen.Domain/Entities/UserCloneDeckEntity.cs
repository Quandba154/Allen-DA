namespace Allen.Domain;
public class UserCloneDeckEntity: EntityBase<Guid>
{
    public Guid UserId { get; set; }

    public Guid DeckId { get; set; }

    public static UserCloneDeckEntity Create(Guid userId, Guid deckId)
    {
        return new UserCloneDeckEntity
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            DeckId = deckId,
            CreatedAt = DateTime.UtcNow
        };
    }
}
