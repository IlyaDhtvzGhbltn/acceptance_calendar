using FluentValidation;

namespace AcceptanceSystem.Application.Features.Calendar.Queries.GetPsiWindows;

public sealed class GetPsiWindowsQueryValidator : AbstractValidator<GetPsiWindowsQuery>
{
    private const int MaxRangeDays = 366;

    public GetPsiWindowsQueryValidator()
    {
        RuleFor(x => x.From)
            .NotEqual(default(DateOnly)).WithMessage("From date is required.");

        RuleFor(x => x.To)
            .NotEqual(default(DateOnly)).WithMessage("To date is required.");

        RuleFor(x => x.To)
            .GreaterThanOrEqualTo(x => x.From)
            .WithMessage("To date must be on or after From date.");

        RuleFor(x => x)
            .Must(x => (x.To.DayNumber - x.From.DayNumber) <= MaxRangeDays)
            .WithMessage($"Date range must not exceed {MaxRangeDays} days.");
    }
}
