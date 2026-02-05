namespace Allen.Infrastructure;

[RegisterService(typeof(IUserPointRepository))]
public class UserPointRepository(SqlApplicationDbContext context) : RepositoryBase<UserPointEntity>(context), IUserPointRepository
{
	private readonly SqlApplicationDbContext _context = context;

	public async Task<QueryResult<UserPoint>> GetAllUserPointsAsync(QueryInfo queryInfo)
	{
		var query = _context.UserPoints
			.AsNoTracking()
			.Where(u => queryInfo.SearchText == null ||
						EF.Functions.Collate(u.User!.Name, "Latin1_General_CI_AI").Contains(queryInfo.SearchText))
			.OrderByDescending(u => u.TotalPoints)
			.Select(p => new UserPoint
			{
				UserId = p.UserId,
				UserName = p.User != null ? p.User.Name : null,
				TotalPoints = p.TotalPoints
			});

		var total = queryInfo.NeedTotalCount ? await query.CountAsync() : 0;
		var data = await query
			.Skip(queryInfo.Skip)
			.Take(queryInfo.Top)
			.ToListAsync();

		return new QueryResult<UserPoint>
		{
			Data = data,
			TotalCount = total
		};
	}

	public async Task<UserPoint?> GetUserPointByUserIdAsync(Guid userId)
	{
		return await (from user in _context.Users.AsNoTracking()
					  join userPoint in _context.UserPoints.AsNoTracking()
					  on user.Id equals userPoint.UserId into upGroup
					  from userPoint in upGroup.DefaultIfEmpty()
					  join pointHistory in _context.PointHistories.AsNoTracking()
					   on user.Id equals pointHistory.UserId into phGroup
					  from pointHistory in phGroup.DefaultIfEmpty()
					  where user.Id == userId
					  select new UserPoint
					  {
						  UserId = user.Id,
						  UserName = user.Name,
						  TotalCoints = userPoint != null ? userPoint.TotalPoints : 0,
						  TotalPoints = pointHistory.Point
					  } into result
					  select result).FirstOrDefaultAsync();
	}
}
