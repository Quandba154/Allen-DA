using Allen.Common;

namespace Allen.Infrastructure;

public interface IDeckRepository : IRepositoryBase<DeckEntity>
{
    Task<DeckModel> GetDeckModelById(Guid deckId);
    Task<QueryResult<DeckModel>> GetDeckModelByUserId(Guid userId, QueryInfo queryInfo);
    Task<QueryResult<DeckModel>> GetPublicDeck(QueryInfo queryInfo, Guid userId);
    Task<QueryResult<DeckModel>> GetTopHighestUsed(QueryInfo queryInfo);
    Task<bool> CheckDeckOwnerAsync(Guid deckId, Guid userId);
    Task<DeckPropsModel> GetDeckPropsAsync(Guid deckId);
}