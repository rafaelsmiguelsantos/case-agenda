using Agenda.Domain.Contacts.ValueObjects;
using Agenda.Domain.Users;
using FluentValidation;

namespace Agenda.Application.Users.Commands.RegisterUser;

public sealed class RegisterUserCommandValidator : AbstractValidator<RegisterUserCommand>
{
    public RegisterUserCommandValidator()
    {
        RuleFor(c => c.DisplayName)
            .NotEmpty()
            .MinimumLength(2)
            .MaximumLength(80);

        RuleFor(c => c.Email)
            .NotEmpty()
            .Must(value => EmailAddress.TryCreate(value, out _))
            .WithMessage("A valid e-mail address is required.");

        RuleFor(c => c.Password)
            .NotEmpty()
            .MinimumLength(User.MinPasswordLength)
            .MaximumLength(User.MaxPasswordLength)
            .Matches("[A-Za-z]").WithMessage("Password must contain at least one letter.")
            .Matches("[0-9]").WithMessage("Password must contain at least one digit.");
    }
}
