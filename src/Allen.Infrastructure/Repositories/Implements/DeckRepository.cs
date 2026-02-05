


using Microsoft.EntityFrameworkCore;

namespace Allen.Infrastructure;

[RegisterService(typeof(IDeckRepository))]
public class DeckRepository(SqlApplicationDbContext context)
    : RepositoryBase<DeckEntity>(context), IDeckRepository
{
    private readonly SqlApplicationDbContext _context = context;
    public async Task<DeckModel> GetDeckModelById(Guid deckId)
    {
        return await _context.Decks
            .AsNoTracking()
            .Where(d => d.Id == deckId)
            .Select(d => new DeckModel
            {
                Id = d.Id,
                DeckName = d.DeckName,
                Description = d.Description,
                IsPublic = d.IsPublic,
                TotalUsersUsing = d.TotalUsersUsing,
                IsClone = d.IsClone,
                Level = d.Level.ToString(),
                TotalFlashCard = d.FlashCards == null ? 0 : d.FlashCards.Count(),
            })
            .SingleOrDefaultAsync() ?? throw new NotFoundException(
                 ErrorMessageBase.Format(ErrorMessageBase.NotFound, nameof(DeckEntity), deckId));
    }

    public async Task<bool> CheckDeckOwnerAsync(Guid deckId, Guid userId)
    {
        return await _context.Decks
            .AsNoTracking()
        .AnyAsync(d => d.Id == deckId && d.UserCreateId == userId);
    }

    public async Task<DeckPropsModel> GetDeckPropsAsync(Guid deckId)
    {
        var deckPropsQuery = _context.Decks
            .AsNoTracking()
            .Where(d => d.Id == deckId)
            .Select(d => new DeckPropsModel
            {
                IsPublic = d.IsPublic,
                NormalModeEnabled = d.NormalModeEnabled,
                NumberFlashCardsPerSession = d.NumberFlashCardsPerSession,
                DesiredRetention = d.DesiredRetention
            });

        var result = await deckPropsQuery.SingleOrDefaultAsync();

        return result == null
            ? throw new NotFoundException(
                ErrorMessageBase.Format(ErrorMessageBase.NotFound, nameof(DeckEntity), deckId))
            : result;
    }
    public async Task<QueryResult<DeckModel>> GetDeckModelByUserId(Guid userId, QueryInfo queryInfo)
    {
        var query = _context.Decks
            .AsNoTracking()
            .Where(d => d.UserCreateId == userId);

        if (!string.IsNullOrWhiteSpace(queryInfo.SearchText))
        {
            string search = queryInfo.SearchText.ToLower();
            query = query.Where(d => d.DeckName!.ToLower().Contains(search));
        }

        query = queryInfo.OrderBy?.ToLower() switch
        {
            "createdat" => queryInfo.OrderType == OrderType.Ascending
                ? query.OrderBy(d => d.CreatedAt)
                : query.OrderByDescending(d => d.CreatedAt),

            "level" => queryInfo.OrderType == OrderType.Ascending
                ? query.OrderBy(d => d.Level)
                : query.OrderByDescending(d => d.Level),

            "totalusers" => queryInfo.OrderType == OrderType.Ascending
                ? query.OrderBy(d => d.TotalUsersUsing)
                : query.OrderByDescending(d => d.TotalUsersUsing),

            _ => queryInfo.OrderType == OrderType.Ascending
                ? query.OrderBy(d => d.DeckName)
                : query.OrderByDescending(d => d.DeckName)
        };

        int totalCount = 0;
        if (queryInfo.NeedTotalCount)
        {
            totalCount = await query.CountAsync();
        }

        var data = await query
            .Skip(queryInfo.Skip)
            .Take(queryInfo.Top)
            .Select(d => new DeckModel
            {
                Id = d.Id,
                DeckName = d.DeckName,
                Description = d.Description,
                IsPublic = d.IsPublic,
                TotalUsersUsing = d.TotalUsersUsing,
                IsClone = d.IsClone,
                Level = d.Level.ToString(),
                TotalFlashCard = d.FlashCards.Count(),
                NumberFlashcardsPerSession = d.NumberFlashCardsPerSession
            })
            .ToListAsync();

        return new QueryResult<DeckModel>
        {
            Data = data,
            TotalCount = totalCount
        };
    }

    public async Task<QueryResult<DeckModel>> GetTopHighestUsed(QueryInfo queryInfo)
    {
        var query = _context.Decks
            .Include(d => d.UserCreate)
            .AsNoTracking()
            .OrderByDescending(d => d.TotalUsersUsing)
            .Select(d => new DeckModel
            {
                Id = d.Id,
                DeckName = d.DeckName,
                Description = d.Description,
                IsPublic = d.IsPublic,
                TotalUsersUsing = d.TotalUsersUsing,
                IsClone = d.IsClone,
                Level = d.Level.ToString(),
                TotalFlashCard = d.FlashCards.Count(),
                NumberFlashcardsPerSession = d.NumberFlashCardsPerSession,
                UserCreateName = d.UserCreate.Name
            });

        int totalCount = 0;
        if (queryInfo.NeedTotalCount)
        {
            totalCount = await query.CountAsync();
        }

        // Áp dụng paging và execute query
        var data = await query
            .Skip(queryInfo.Skip)
            .Take(queryInfo.Top)
            .ToListAsync();

        return new QueryResult<DeckModel>
        {
            Data = data,
            TotalCount = totalCount
        };
    }

    public async Task<QueryResult<DeckModel>> GetPublicDeck(QueryInfo queryInfo, Guid userID)
    {
        var query = _context.Decks
            .AsNoTracking()
            .Where(d => d.IsPublic && d.UserCreateId != userID);

        if (!string.IsNullOrWhiteSpace(queryInfo.SearchText))
        {
            string search = queryInfo.SearchText.ToLower();
            query = query.Where(d => d.DeckName!.ToLower().Contains(search));
        }

        query = queryInfo.OrderBy?.ToLower() switch
        {
            "createdat" => queryInfo.OrderType == OrderType.Ascending
                ? query.OrderBy(d => d.CreatedAt)
                : query.OrderByDescending(d => d.CreatedAt),

            "level" => queryInfo.OrderType == OrderType.Ascending
                ? query.OrderBy(d => d.Level)
                : query.OrderByDescending(d => d.Level),

            "totalusers" => queryInfo.OrderType == OrderType.Ascending
                ? query.OrderBy(d => d.TotalUsersUsing)
                : query.OrderByDescending(d => d.TotalUsersUsing),

            _ => queryInfo.OrderType == OrderType.Ascending
                ? query.OrderBy(d => d.DeckName)
                : query.OrderByDescending(d => d.DeckName)
        };

        int totalCount = 0;
        if (queryInfo.NeedTotalCount)
        {
            totalCount = await query.CountAsync();
        }

        var data = await query
            .Skip(queryInfo.Skip)
            .Take(queryInfo.Top)
            .Select(d => new DeckModel
            {
                Id = d.Id,
                DeckName = d.DeckName,
                Description = d.Description,
                IsPublic = d.IsPublic,
                TotalUsersUsing = d.TotalUsersUsing,
                IsClone = d.IsClone,
                Level = d.Level.ToString(),
                TotalFlashCard = d.FlashCards.Count(),
                NumberFlashcardsPerSession = d.NumberFlashCardsPerSession
            })
            .ToListAsync();

        return new QueryResult<DeckModel>
        {
            Data = data,
            TotalCount = totalCount
        };
    }

}