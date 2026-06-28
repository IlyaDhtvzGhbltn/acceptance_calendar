using AcceptanceSystem.Domain.Entities;
using FluentValidation;

namespace AcceptanceSystem.Application.Features.Users.Commands.UpdateUser;

public sealed class UpdateUserCommandValidator : AbstractValidator<UpdateUserCommand>
{
    public UpdateUserCommandValidator()
    {
        RuleFor(x => x.UserId)
            .NotEmpty();

        RuleFor(x => x.FullName)
            .NotEmpty()
            .MaximumLength(200);

        RuleFor(x => x.Email)
            .NotEmpty()
            .EmailAddress()
            .MaximumLength(200);

        RuleFor(x => x.Role)
            .IsInEnum();

        RuleFor(x => x.Role)
            .Must(User.IsLeadEligible)
            .When(x => x.IsLead)
            .WithMessage("Only SRE, Analyst, or ReleaseManager can be a lead.");
    }
}
