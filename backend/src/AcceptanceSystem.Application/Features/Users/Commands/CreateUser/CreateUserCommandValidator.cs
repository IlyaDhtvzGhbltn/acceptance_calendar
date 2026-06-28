using AcceptanceSystem.Domain.Entities;
using FluentValidation;

namespace AcceptanceSystem.Application.Features.Users.Commands.CreateUser;

public sealed class CreateUserCommandValidator : AbstractValidator<CreateUserCommand>
{
    public CreateUserCommandValidator()
    {
        RuleFor(x => x.FullName)
            .NotEmpty()
            .MaximumLength(200);

        RuleFor(x => x.Email)
            .NotEmpty()
            .EmailAddress()
            .MaximumLength(200);

        RuleFor(x => x.Password)
            .NotEmpty()
            .MinimumLength(8)
            .Matches("[A-Z]").WithMessage("Password must contain at least one uppercase letter.")
            .Matches("[a-z]").WithMessage("Password must contain at least one lowercase letter.")
            .Matches("[0-9]").WithMessage("Password must contain at least one digit.");

        RuleFor(x => x.Role)
            .IsInEnum();

        RuleFor(x => x.Role)
            .Must(User.IsLeadEligible)
            .When(x => x.IsLead)
            .WithMessage("Only SRE, Analyst, or ReleaseManager can be a lead.");
    }
}
