namespace Allen.Infrastructure;

[RegisterService(typeof(IDashboardsRepository))]
public class DashboardsRepository(SqlApplicationDbContext context) : IDashboardsRepository
{
	private readonly SqlApplicationDbContext _context = context;

	public async Task<GoalModel?> GetCurrentScoresAsync(Guid userId)
	{
		var query = from uta in _context.UserTestAttempts.AsNoTracking()
					where uta.UserId == userId
					join learningUnit in _context.LearningUnits.AsNoTracking()
					on uta.LearningUnitId equals learningUnit.Id
					select new { uta, learningUnit };

		// Tính trung bình cho từng kỹ năng, tránh lỗi nếu không có bài nào
		var reading = await query
			.Where(x => x.learningUnit.LearningUnitType == LearningUnitType.Ielts &&
						x.learningUnit.SkillType == SkillType.Reading)
			.AverageAsync(x => (double?)x.uta.OverallBand) ?? 0;

		var speaking = await query
			.Where(x => x.learningUnit.LearningUnitType == LearningUnitType.Ielts &&
						x.learningUnit.SkillType == SkillType.Speaking)
			.AverageAsync(x => (double?)x.uta.OverallBand) ?? 0;

		var listening = await query
			.Where(x => x.learningUnit.LearningUnitType == LearningUnitType.Ielts &&
						x.learningUnit.SkillType == SkillType.Listening)
			.AverageAsync(x => (double?)x.uta.OverallBand) ?? 0;

		var writing = await query
			.Where(x => x.learningUnit.LearningUnitType == LearningUnitType.Ielts &&
						x.learningUnit.SkillType == SkillType.Writing)
			.AverageAsync(x => (double?)x.uta.OverallBand) ?? 0;

		var overallRaw = (reading + speaking + listening + writing) / 4;

		// Làm tròn theo quy tắc IELTS
		double RoundIelts(double score)
		{
			var fraction = score - Math.Floor(score);
			if (fraction < 0.25) return Math.Floor(score);
			if (fraction < 0.75) return Math.Floor(score) + 0.5;
			return Math.Ceiling(score);
		}

		var result = new GoalModel
		{
			UserId = userId,
			Reading = (decimal)RoundIelts(reading),
			Speaking = (decimal)RoundIelts(speaking),
			Listening = (decimal)RoundIelts(listening),
			Writing = (decimal)RoundIelts(writing),
			Overall = (decimal)RoundIelts(overallRaw)
		};

		return result;
	}

	public async Task<QueryResult<ActivityModel>> GetActivityAsync(Guid userId, QueryInfo queryInfo)
	{
		var today = DateTime.UtcNow.Date;

		// Mỗi trang = 2 tháng
		int monthsPerPage = 2;

		// Trang bắt đầu từ 0 hoặc 1, nên tính offset tháng
		// skip = 0 → 2 tháng gần nhất
		// skip = 1 → 2 tháng kế trước đó
		int pageIndex = queryInfo.Skip; // Skip ở đây coi như "index" của trang

		var endDate = today.AddMonths(-monthsPerPage * pageIndex);
		var startDate = endDate.AddMonths(-monthsPerPage).AddDays(1 - endDate.Day); // bắt đầu từ ngày đầu tháng của khoảng đó

		// Base query
		var query = _context.UserTestAttempts
			.AsNoTracking()
			.Where(x => x.UserId == userId &&
						x.CreatedAt.HasValue &&
						x.CreatedAt.Value.Date >= startDate &&
						x.CreatedAt.Value.Date <= endDate);

		// Gom nhóm theo ngày
		var grouped = query
			.GroupBy(x => x.CreatedAt!.Value.Date)
			.Select(g => new ActivityModel
			{
				Date = g.Key,
				CompletedTasks = g.Count()
			});

		// Sắp xếp
		grouped = queryInfo.OrderType == OrderType.Ascending
			? grouped.OrderBy(x => x.Date)
			: grouped.OrderByDescending(x => x.Date);

		var data = await grouped.Take(queryInfo.Top).ToListAsync();

		return new QueryResult<ActivityModel>
		{
			Data = data,
			TotalCount = data.Count
		};
	}

	public async Task<List<SummaryModel?>> GetWeeklySummaryAsync(Guid userId)
	{
		var today = DateTime.UtcNow.Date;
		int dayOfWeek = (int)today.DayOfWeek;
		var startOfWeek = today.AddDays(dayOfWeek == 0 ? -6 : -dayOfWeek + 1);
		var endOfWeek = startOfWeek.AddDays(6);

		var query = from uta in _context.UserTestAttempts.AsNoTracking()
					where uta.UserId == userId
					join learningUnit in _context.LearningUnits.AsNoTracking()
					on uta.LearningUnitId equals learningUnit.Id
					where learningUnit.LearningUnitType == LearningUnitType.Ielts
					select new { uta, learningUnit };

		var grouped = await query
			.Where(x => x.uta.CreatedAt!.Value.Date >= startOfWeek &&
						x.uta.CreatedAt!.Value.Date <= endOfWeek)
			.GroupBy(x => x.uta.CreatedAt!.Value.Date)
			.Select(g => new SummaryModel
			{
				Date = g.Key,
				ReadingCount = g.Count(x => x.learningUnit.SkillType == SkillType.Reading),
				ListeningCount = g.Count(x => x.learningUnit.SkillType == SkillType.Listening),
				WritingCount = g.Count(x => x.learningUnit.SkillType == SkillType.Writing),
				SpeakingCount = g.Count(x => x.learningUnit.SkillType == SkillType.Speaking),
				TotalMinutes = g.Sum(x => x.uta.TimeSpent)
			})
			.OrderBy(x => x.Date)
			.ToListAsync();

		return grouped!;
	}


	public async Task<QueryResult<HistoryModel>> GetSubmissionHistoryAsync(
	Guid userId,
	QueryInfo queryInfo,
	SkillIeltsType skillIeltsType)
	{
		var baseQuery = from uta in _context.UserTestAttempts.AsNoTracking()
						join learningUnit in _context.LearningUnits.AsNoTracking()
							on uta.LearningUnitId equals learningUnit.Id
						where uta.UserId == userId
							  && learningUnit.SkillType.HasValue
							  && (SkillIeltsType)learningUnit.SkillType.Value == skillIeltsType
							  && learningUnit.LearningUnitType == LearningUnitType.Ielts
						select new { uta, learningUnit };

		var testList = await baseQuery
			.OrderByDescending(x => x.uta.CreatedAt)
			.Skip(queryInfo.Skip)
			.Take(queryInfo.Top)
			.ToListAsync();

		var totalCount = queryInfo.NeedTotalCount
			? await baseQuery.CountAsync()
			: 0;

		if (!testList.Any())
		{
			return new QueryResult<HistoryModel>
			{
				Data = new List<HistoryModel>(),
				TotalCount = totalCount
			};
		}

		Dictionary<Guid, List<UserAnswerEntity>> userAnswersByAttempt = new();

		if (skillIeltsType == SkillIeltsType.Reading || skillIeltsType == SkillIeltsType.Listening)
		{
			var attemptIds = testList.Select(x => x.uta.Id).ToList();

			userAnswersByAttempt = await _context.UserAnswers
				.AsNoTracking()
				.Where(a => attemptIds.Contains(a.AttemptId))
				.GroupBy(a => a.AttemptId)
				.ToDictionaryAsync(g => g.Key, g => g.ToList());
		}

		var data = testList.Select(x =>
		{
			var answers = userAnswersByAttempt.ContainsKey(x.uta.Id)
				? userAnswersByAttempt[x.uta.Id]
				: new List<UserAnswerEntity>();

			var total = answers.Count;
			var correct = answers.Count(a => a.IsCorrect == true);
			var incorrect = answers.Count(a => a.IsCorrect == false);
			var percent = total > 0 ? (double)correct / total * 100 : 0;

			return new HistoryModel
			{
				Id = x.uta.Id,
				LearningUnitId = x.learningUnit.Id,
				Title = x.learningUnit.Title,
				SubmitAt = x.uta.CreatedAt ?? DateTime.MinValue,
				TimeToDo = x.uta.TimeSpent,
				CorrectAnswers = correct,
				UnCorrectAnswers = incorrect,
				TotalQuestions = total,
				PercentageCorrect = percent,
				Type = x.learningUnit.SkillType.ToString() ?? string.Empty,
				Score = (double)x.uta.OverallBand
			};
		}).ToList();

		return new QueryResult<HistoryModel>
		{
			Data = data,
			TotalCount = totalCount
		};
	}

	//#region revenue reports
	//public async Task<RevenueSummaryModel> GetRevenueSummaryAsync(RevenueSummaryQuery rsQuery)
	//{
	//	var fromDate = rsQuery.FromDate!.Value.Date;
	//	var toDate = rsQuery.ToDate!.Value.Date.AddDays(1).AddTicks(-1);

	//	var query = _context.Payments
	//		.AsNoTracking()
	//		.Where(p => p.Status == "PAID" && p.CreatedAt.HasValue &&
	//					p.CreatedAt.Value >= fromDate && p.CreatedAt.Value <= toDate);

	//	var groupMode = DetectGroupMode(fromDate, toDate);
	//	var items = await GetRevenueItemsAsync(query, fromDate, toDate, groupMode);

	//	var totalRevenue = items.Sum(x => x.TotalAmount);
	//	var totalOrders = items.Sum(x => x.TotalOrders);
	//	var averageRevenue = totalOrders > 0 ? totalRevenue / totalOrders : 0;

	//	return new RevenueSummaryModel
	//	{
	//		FromDate = fromDate,
	//		ToDate = toDate,
	//		GroupBy = groupMode,
	//		TotalRevenue = totalRevenue,
	//		TotalOrders = totalOrders,
	//		AverageRevenue = averageRevenue,
	//		Items = items
	//	};
	//}

	//private static string DetectGroupMode(DateTime fromDate, DateTime toDate)
	//{
	//	fromDate = fromDate.Date;
	//	toDate = toDate.Date;

	//	if (fromDate.Month == 1 && fromDate.Day == 1 &&
	//		toDate.Month == 12 && toDate.Day == 31 &&
	//		fromDate.Year == toDate.Year)
	//		return "year";

	//	var quarters = new[]
	//	{
	//		(Start: new DateTime(fromDate.Year, 1, 1), End: new DateTime(fromDate.Year, 3, 31)),
	//		(Start: new DateTime(fromDate.Year, 4, 1), End: new DateTime(fromDate.Year, 6, 30)),
	//		(Start: new DateTime(fromDate.Year, 7, 1), End: new DateTime(fromDate.Year, 9, 30)),
	//		(Start: new DateTime(fromDate.Year, 10, 1), End: new DateTime(fromDate.Year, 12, 31))
	//	};
	//	if (quarters.Any(q => q.Start == fromDate && q.End == toDate))
	//		return "quarter";

	//	if (fromDate.Year == toDate.Year && fromDate.Month == toDate.Month &&
	//		fromDate.Day == 1 && toDate.Day >= DateTime.DaysInMonth(toDate.Year, toDate.Month))
	//		return "month";

	//	var startOfWeek = fromDate.AddDays(-(int)fromDate.DayOfWeek + (fromDate.DayOfWeek == DayOfWeek.Sunday ? -6 : 1));
	//	var endOfWeek = startOfWeek.AddDays(6);
	//	if (fromDate == startOfWeek && toDate == endOfWeek)
	//		return "week";

	//	return "day";
	//}
	//private async Task<List<RevenueItem>> GetRevenueItemsAsync(IQueryable<PaymentEntity> query, DateTime fromDate, DateTime toDate, string groupMode)
	//{
	//	return groupMode switch
	//	{
	//		"year" => await GetYearlyRevenue(query, fromDate),
	//		"quarter" => await GetQuarterlyRevenue(query, fromDate),
	//		"month" => await GetMonthlyRevenue(query),
	//		"week" => await GetWeeklyRevenueAsync(query),
	//		_ => await GetDailyRevenueAsync(query)
	//	};
	//}
	//private async Task<List<RevenueItem>> GetYearlyRevenue(IQueryable<PaymentEntity> query, DateTime fromDate)
	//{
	//	var year = fromDate.Year;

	//	var data = await query
	//		.Where(p => p.CreatedAt!.Value.Year == year)
	//		.GroupBy(p => new { p.CreatedAt!.Value.Year, p.CreatedAt!.Value.Month })
	//		.Select(g => new
	//		{
	//			g.Key.Year,
	//			g.Key.Month,
	//			TotalAmount = g.Sum(x => x.Amount),
	//			TotalOrders = g.Count(),
	//			AverageAmount = g.Average(x => x.Amount)
	//		})
	//		.OrderBy(x => x.Year).ThenBy(x => x.Month)
	//		.ToListAsync();

	//	var result = data.Select(x => new RevenueItem
	//	{
	//		Period = $"{x.Year}-{x.Month:D2}",
	//		TotalAmount = x.TotalAmount,
	//		TotalOrders = x.TotalOrders,
	//		AverageAmount = x.AverageAmount
	//	}).ToList();

	//	for (int m = 1; m <= 12; m++)
	//	{
	//		var period = $"{year}-{m:D2}";
	//		if (!result.Any(x => x.Period == period))
	//			result.Add(new RevenueItem { Period = period });
	//	}

	//	return result.OrderBy(x => x.Period).ToList();
	//}
	//private async Task<List<RevenueItem>> GetQuarterlyRevenue(IQueryable<PaymentEntity> query, DateTime fromDate)
	//{
	//	int quarter = (fromDate.Month - 1) / 3 + 1;
	//	int startMonth = (quarter - 1) * 3 + 1;
	//	int endMonth = startMonth + 2;
	//	int year = fromDate.Year;

	//	var data = await query
	//		.Where(p => p.CreatedAt!.Value.Year == year &&
	//				p.CreatedAt!.Value.Month >= startMonth &&
	//				p.CreatedAt!.Value.Month <= endMonth)
	//		.GroupBy(p => new { p.CreatedAt!.Value.Year, p.CreatedAt!.Value.Month })
	//		.Select(g => new
	//		{
	//			g.Key.Year,
	//			g.Key.Month,
	//			TotalAmount = g.Sum(x => x.Amount),
	//			TotalOrders = g.Count(),
	//			AverageAmount = g.Average(x => x.Amount)
	//		})
	//		.OrderBy(x => x.Year).ThenBy(x => x.Month)
	//		.ToListAsync();

	//	var result = data.Select(x => new RevenueItem
	//	{
	//		Period = $"{x.Year}-{x.Month:D2}",
	//		TotalAmount = x.TotalAmount,
	//		TotalOrders = x.TotalOrders,
	//		AverageAmount = x.AverageAmount
	//	}).ToList();

	//	for (int m = startMonth; m < startMonth + 3; m++)
	//	{
	//		var period = $"{year}-{m:D2}";
	//		if (!result.Any(x => x.Period == period))
	//			result.Add(new RevenueItem { Period = period });
	//	}

	//	return result.OrderBy(x => x.Period).ToList();
	//}
	//private async Task<List<RevenueItem>> GetMonthlyRevenue(IQueryable<PaymentEntity> query)
	//{
	//	var data = await query
	//		.GroupBy(p => new { p.CreatedAt!.Value.Year, p.CreatedAt!.Value.Month })
	//		.Select(g => new
	//		{
	//			g.Key.Year,
	//			g.Key.Month,
	//			TotalAmount = g.Sum(x => x.Amount),
	//			TotalOrders = g.Count(),
	//			AverageAmount = g.Average(x => x.Amount)
	//		})
	//		.OrderBy(x => x.Year).ThenBy(x => x.Month)
	//		.ToListAsync();

	//	return data.Select(x => new RevenueItem
	//	{
	//		Period = $"{x.Year}-{x.Month:D2}",
	//		TotalAmount = x.TotalAmount,
	//		TotalOrders = x.TotalOrders,
	//		AverageAmount = x.AverageAmount
	//	}).ToList();
	//}
	//private async Task<List<RevenueItem>> GetWeeklyRevenueAsync(IQueryable<PaymentEntity> query)
	//{
	//	var data = await query
	//		.Select(p => new { p.Amount, p.CreatedAt })
	//		.ToListAsync();

	//	return data
	//		.GroupBy(p => new
	//		{
	//			Year = p.CreatedAt!.Value.Year,
	//			Week = System.Globalization.ISOWeek.GetWeekOfYear(p.CreatedAt!.Value)
	//		})
	//		.Select(g => new RevenueItem
	//		{
	//			Period = $"{g.Key.Year}-W{g.Key.Week:D2}",
	//			TotalAmount = g.Sum(x => x.Amount),
	//			TotalOrders = g.Count(),
	//			AverageAmount = g.Average(x => x.Amount)
	//		})
	//		.OrderBy(x => x.Period)
	//		.ToList();
	//}
	//private async Task<List<RevenueItem>> GetDailyRevenueAsync(IQueryable<PaymentEntity> query)
	//{
	//	var start = DateTime.UtcNow.AddHours(7).Date;
	//	var end = start.AddDays(1);

	//	var filteredQuery = query.Where(p =>
	//		p.CreatedAt.HasValue &&
	//		p.CreatedAt.Value >= start &&
	//		p.CreatedAt.Value < end
	//	);

	//	// 2️⃣ Group theo giờ (KHÔNG làm mất hour)
	//	var rawData = await filteredQuery
	//		.GroupBy(p => new
	//		{
	//			p.CreatedAt!.Value.Year,
	//			p.CreatedAt!.Value.Month,
	//			p.CreatedAt!.Value.Day,
	//			p.CreatedAt!.Value.Hour
	//		})
	//		.Select(g => new
	//		{
	//			DateTime = new DateTime(
	//				g.Key.Year,
	//				g.Key.Month,
	//				g.Key.Day,
	//				g.Key.Hour,
	//				0,
	//				0),
	//			TotalAmount = g.Sum(x => x.Amount),
	//			TotalOrders = g.Count(),
	//			AverageAmount = g.Average(x => x.Amount)
	//		})
	//		.ToListAsync();

	//	// 3️⃣ Sinh đủ 24 mốc giờ
	//	var hours = Enumerable.Range(0, 24)
	//		.Select(h => start.AddHours(h))
	//		.ToList();

	//	// 4️⃣ Merge dữ liệu thật + giờ trống
	//	var result = hours
	//		.Select(h =>
	//		{
	//			var data = rawData.FirstOrDefault(r => r.DateTime == h);

	//			return new RevenueItem
	//			{
	//				Period = h.ToString("yyyy-MM-dd HH:mm"),
	//				TotalAmount = data?.TotalAmount ?? 0,
	//				TotalOrders = data?.TotalOrders ?? 0,
	//				AverageAmount = data?.AverageAmount ?? 0
	//			};
	//		})
	//		.ToList();

	//	return result;
	//}
	//private RevenueItem MapToRevenueItem(dynamic g)
	//{
	//	return new RevenueItem
	//	{
	//		Period = $"{g.Year}-{g.Month:D2}",
	//		TotalAmount = g.TotalAmount,
	//		TotalOrders = g.TotalOrders,
	//		AverageAmount = g.AverageAmount
	//	};
	//}
	//#endregion

	public async Task<RevenueSummaryModel> GetRevenueSummaryAsync(RevenueSummaryQuery rsQuery)
	{
		var fromDate = rsQuery.FromDate!.Value.Date;
		var toDate = rsQuery.ToDate!.Value.Date.AddDays(1).AddTicks(-1);

		var query = _context.Payments
			.AsNoTracking()
			.Where(p =>
				p.Status == "PAID" &&
				p.CreatedAt.HasValue &&
				p.CreatedAt.Value >= fromDate &&
				p.CreatedAt.Value <= toDate
			);

		var groupMode = DetectGroupMode(fromDate, toDate);

		var items = await GetRevenueItemsAsync(query, fromDate, toDate, groupMode);

		var totalRevenue = items.Sum(x => x.TotalAmount);
		var totalOrders = items.Sum(x => x.TotalOrders);

		return new RevenueSummaryModel
		{
			FromDate = fromDate,
			ToDate = toDate,
			GroupBy = groupMode,
			TotalRevenue = totalRevenue,
			TotalOrders = totalOrders,
			AverageRevenue = totalOrders == 0 ? 0 : totalRevenue / totalOrders,
			Items = items
		};
	}
	private static string DetectGroupMode(DateTime fromDate, DateTime toDate)
	{
		fromDate = fromDate.Date;
		toDate = toDate.Date;




		// WEEK (ISO – chuẩn)
		if (System.Globalization.ISOWeek.GetWeekOfYear(fromDate) ==
			System.Globalization.ISOWeek.GetWeekOfYear(toDate) &&
			fromDate.AddDays(6) == toDate)
			return "week";
		// MONTH
		if (fromDate.Year == toDate.Year &&
			fromDate.Month == toDate.Month &&
			fromDate.Day == 1 &&
			toDate.Day == DateTime.DaysInMonth(toDate.Year, toDate.Month))
			return "month";
		// QUARTER
		if (fromDate.Year == toDate.Year)
		{
			int q1 = (fromDate.Month - 1) / 3;
			int q2 = (toDate.Month - 1) / 3;

			if (q1 == q2 &&
				fromDate.Day == 1 &&
				toDate.Day == DateTime.DaysInMonth(toDate.Year, toDate.Month))
				return "quarter";
		}

		// YEAR
		if (fromDate.Year == toDate.Year &&
			fromDate.Month == 1 && fromDate.Day == 1 &&
			toDate.Month == 12 && toDate.Day == 31)
			return "year";
		return "day";
	}

	private Task<List<RevenueItem>> GetRevenueItemsAsync(
	IQueryable<PaymentEntity> query,
	DateTime fromDate,
	DateTime toDate,
	string groupMode)
	{
		return groupMode switch
		{
			"day" => GetDailyRevenueAsync(query, fromDate),
			"week" => GetWeeklyRevenueAsync(query, fromDate),
			"month" => GetMonthlyRevenueAsync(query, fromDate),
			"quarter" => GetQuarterlyRevenueAsync(query, fromDate),
			"year" => GetYearlyRevenueAsync(query, fromDate),
			_ => throw new ArgumentOutOfRangeException()
		};
	}
	private async Task<List<RevenueItem>> GetDailyRevenueAsync(
		IQueryable<PaymentEntity> query,
		DateTime date)
	{
		var start = date.Date;
		var end = start.AddDays(1);

		var raw = await query
			.Where(p => p.CreatedAt >= start && p.CreatedAt < end)
			.GroupBy(p => p.CreatedAt!.Value.Hour)
			.Select(g => new
			{
				Hour = g.Key,
				TotalAmount = g.Sum(x => x.Amount),
				TotalOrders = g.Count()
			})
			.ToListAsync();

		return Enumerable.Range(0, 24)
			.Select(h =>
			{
				var r = raw.FirstOrDefault(x => x.Hour == h);
				return new RevenueItem
				{
					Period = $"{start:yyyy-MM-dd} {h:D2}:00",
					TotalAmount = r?.TotalAmount ?? 0,
					TotalOrders = r?.TotalOrders ?? 0,
					AverageAmount = r == null ? 0 : r.TotalAmount / r.TotalOrders
				};
			})
			.ToList();
	}
	private async Task<List<RevenueItem>> GetWeeklyRevenueAsync(
		IQueryable<PaymentEntity> query,
		DateTime fromDate)
	{
		var startOfWeek = fromDate.Date.AddDays(-(int)fromDate.DayOfWeek + 1);
		var endOfWeek = startOfWeek.AddDays(7);

		var raw = await query
			.Where(p => p.CreatedAt >= startOfWeek && p.CreatedAt < endOfWeek)
			.GroupBy(p => p.CreatedAt!.Value.Date)
			.Select(g => new
			{
				Date = g.Key,
				TotalAmount = g.Sum(x => x.Amount),
				TotalOrders = g.Count()
			})
			.ToListAsync();

		return Enumerable.Range(0, 7)
			.Select(i =>
			{
				var d = startOfWeek.AddDays(i);
				var r = raw.FirstOrDefault(x => x.Date == d);
				return new RevenueItem
				{
					Period = d.ToString("yyyy-MM-dd"),
					TotalAmount = r?.TotalAmount ?? 0,
					TotalOrders = r?.TotalOrders ?? 0,
					AverageAmount = r == null ? 0 : r.TotalAmount / r.TotalOrders
				};
			})
			.ToList();
	}
	private async Task<List<RevenueItem>> GetMonthlyRevenueAsync(
		IQueryable<PaymentEntity> query,
		DateTime fromDate)
	{
		var monthStart = new DateTime(fromDate.Year, fromDate.Month, 1);
		var monthEnd = monthStart.AddMonths(1);

		// Kéo data trong tháng về (SQL lọc tháng, group sẽ làm in-memory hoặc EF đều được)
		var raw = await query
			.Where(p => p.CreatedAt >= monthStart && p.CreatedAt < monthEnd)
			.Select(p => new { p.Amount, CreatedAt = p.CreatedAt!.Value })
			.ToListAsync();

		// Group theo tuần trong tháng (W1..W4)
		int GetWeekOfMonth(DateTime d)
		{
			// 1-7 => 1; 8-14 => 2; 15-21 => 3; 22+ => 4
			if (d.Day <= 7) return 1;
			if (d.Day <= 14) return 2;
			if (d.Day <= 21) return 3;
			return 4;
		}

		var grouped = raw
			.GroupBy(x => GetWeekOfMonth(x.CreatedAt))
			.ToDictionary(g => g.Key, g => new
			{
				TotalAmount = g.Sum(x => x.Amount),
				TotalOrders = g.Count()
			});

		// Luôn trả đủ 4 tuần
		var result = Enumerable.Range(1, 4)
			.Select(w =>
			{
				if (!grouped.TryGetValue(w, out var g))
					return new RevenueItem { Period = $"W{w}", TotalAmount = 0, TotalOrders = 0, AverageAmount = 0 };

				return new RevenueItem
				{
					Period = $"W{w}",
					TotalAmount = g.TotalAmount,
					TotalOrders = g.TotalOrders,
					AverageAmount = g.TotalOrders == 0 ? 0 : g.TotalAmount / g.TotalOrders
				};
			})
			.ToList();

		return result;
	}

	private async Task<List<RevenueItem>> GetQuarterlyRevenueAsync(
		IQueryable<PaymentEntity> query,
		DateTime fromDate)
	{
		int year = fromDate.Year;
		int quarter = (fromDate.Month - 1) / 3;       // 0..3
		int startMonth = quarter * 3 + 1;            // 1,4,7,10

		var start = new DateTime(year, startMonth, 1);
		var end = start.AddMonths(3);

		var raw = await query
			.Where(p => p.CreatedAt >= start && p.CreatedAt < end)
			.GroupBy(p => p.CreatedAt!.Value.Month)
			.Select(g => new
			{
				Month = g.Key,
				TotalAmount = g.Sum(x => x.Amount),
				TotalOrders = g.Count()
			})
			.ToListAsync();

		return Enumerable.Range(startMonth, 3)
			.Select(m =>
			{
				var r = raw.FirstOrDefault(x => x.Month == m);
				var totalAmount = r?.TotalAmount ?? 0;
				var totalOrders = r?.TotalOrders ?? 0;

				return new RevenueItem
				{
					Period = $"{year}-{m:D2}",
					TotalAmount = totalAmount,
					TotalOrders = totalOrders,
					AverageAmount = totalOrders == 0 ? 0 : totalAmount / totalOrders
				};
			})
			.ToList();
	}

	private async Task<List<RevenueItem>> GetYearlyRevenueAsync(
		IQueryable<PaymentEntity> query,
		DateTime fromDate)
	{
		int year = fromDate.Year;

		var raw = await query
			.Where(p => p.CreatedAt!.Value.Year == year)
			.GroupBy(p => p.CreatedAt!.Value.Month)
			.Select(g => new
			{
				Month = g.Key,
				TotalAmount = g.Sum(x => x.Amount),
				TotalOrders = g.Count()
			})
			.ToListAsync();

		return Enumerable.Range(1, 12)
			.Select(m =>
			{
				var r = raw.FirstOrDefault(x => x.Month == m);
				return new RevenueItem
				{
					Period = $"{year}-{m:D2}",
					TotalAmount = r?.TotalAmount ?? 0,
					TotalOrders = r?.TotalOrders ?? 0,
					AverageAmount = r == null ? 0 : r.TotalAmount / r.TotalOrders
				};
			})
			.ToList();
	}

}