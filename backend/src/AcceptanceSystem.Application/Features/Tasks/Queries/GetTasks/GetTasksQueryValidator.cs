using FluentValidation;

namespace AcceptanceSystem.Application.Features.Tasks.Queries.GetTasks;

public sealed class GetTasksQueryValidator : AbstractValidator<GetTasksQuery>
{
    private static readonly string[] ValidStatusGroups = ["Active", "Completed"];

    public GetTasksQueryValidator()
    {
        RuleFor(x => x.Page)
            .GreaterThan(0).WithMessage("Page must be greater than 0.");

        RuleFor(x => x.PageSize)
            .InclusiveBetween(1, 100).WithMessage("Page size must be between 1 and 100.");

        RuleFor(x => x.StatusGroup)
            .Must(v => v is null || ValidStatusGroups.Contains(v))
            .WithMessage("StatusGroup must be 'Active' or 'Completed'.");
    }
}
