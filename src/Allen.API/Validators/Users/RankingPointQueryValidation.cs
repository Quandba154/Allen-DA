namespace Allen.API;

public class RankingPointQueryValidation : AbstractValidator<RankingPointQuery>
{
	public RankingPointQueryValidation()
	{
		RuleFor(x => x.TimeRage)
			.NotEmpty().WithMessage("TimeRage is required.")
			.Must(tr => tr == "week" || tr == "month" || tr == "year")
			.WithMessage("TimeRage must be one of the following values: week, month, year.");
	}
}
