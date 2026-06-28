using FluentValidation;

namespace AcceptanceSystem.Application.Features.Contracts.Queries.GetContracts;

public sealed class GetContractsQueryValidator : AbstractValidator<GetContractsQuery>
{
    public GetContractsQueryValidator()
    {
        RuleFor(x => x.Page)
            .GreaterThan(0).WithMessage("Page must be greater than 0.");

        RuleFor(x => x.PageSize)
            .InclusiveBetween(1, 100).WithMessage("Page size must be between 1 and 100.");
    }
}
