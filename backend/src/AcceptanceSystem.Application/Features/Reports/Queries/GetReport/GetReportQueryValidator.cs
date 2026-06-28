using FluentValidation;

namespace AcceptanceSystem.Application.Features.Reports.Queries.GetReport;

public sealed class GetReportQueryValidator : AbstractValidator<GetReportQuery>
{
    private const int MaxRangeDays = 366;

    public GetReportQueryValidator()
    {
        // Даты опциональны: без них отчёт за всё время. Диапазон проверяем только когда заданы обе границы.
        RuleFor(x => x.DateTo)
            .GreaterThanOrEqualTo(x => x.DateFrom)
            .When(x => x.DateFrom.HasValue && x.DateTo.HasValue)
            .WithMessage("Конечная дата должна быть не раньше начальной.");

        RuleFor(x => x)
            .Must(x => (x.DateTo!.Value.DayNumber - x.DateFrom!.Value.DayNumber) <= MaxRangeDays)
            .When(x => x.DateFrom.HasValue && x.DateTo.HasValue)
            .WithMessage($"Период не должен превышать {MaxRangeDays} дней.");
    }
}
