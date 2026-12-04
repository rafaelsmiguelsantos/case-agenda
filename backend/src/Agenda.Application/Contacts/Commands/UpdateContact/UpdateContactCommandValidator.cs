using Agenda.Domain.Contacts;
using Agenda.Domain.Contacts.ValueObjects;
using FluentValidation;

namespace Agenda.Application.Contacts.Commands.UpdateContact;

public sealed class UpdateContactCommandValidator : AbstractValidator<UpdateContactCommand>
{
    public UpdateContactCommandValidator()
    {
        RuleFor(c => c.Id).NotEmpty();

        RuleFor(c => c.Name)
            .NotEmpty().WithMessage("Name is required.")
            .MinimumLength(ContactName.MinLength)
            .MaximumLength(ContactName.MaxLength);

        RuleFor(c => c.Email)
            .NotEmpty().WithMessage("E-mail is required.")
            .MaximumLength(EmailAddress.MaxLength)
            .Must(value => EmailAddress.TryCreate(value, out _))
            .WithMessage("A valid e-mail address is required.");

        RuleFor(c => c.Phone)
            .NotEmpty().WithMessage("Phone is required.")
            .Must(value => PhoneNumber.TryCreate(value, out _))
            .WithMessage("Phone must be a valid Brazilian landline (10 digits) or mobile (11 digits) number.");

        RuleFor(c => c.Category).IsInEnum();

        RuleFor(c => c.Notes).MaximumLength(Contact.MaxNotesLength);
    }
}
