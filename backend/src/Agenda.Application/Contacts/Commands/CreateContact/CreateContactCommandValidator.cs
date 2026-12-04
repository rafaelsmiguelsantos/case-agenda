using Agenda.Domain.Contacts;
using Agenda.Domain.Contacts.ValueObjects;
using FluentValidation;

namespace Agenda.Application.Contacts.Commands.CreateContact;

/// <summary>
/// Shape validation. It mirrors the domain rules so the API can answer with a
/// field-by-field 422 instead of a single domain error, but the domain remains
/// the authority: the value objects re-check everything.
/// </summary>
public sealed class CreateContactCommandValidator : AbstractValidator<CreateContactCommand>
{
    public CreateContactCommandValidator()
    {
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

        RuleFor(c => c.Category)
            .IsInEnum().WithMessage("Category is not a known value.");

        RuleFor(c => c.Notes)
            .MaximumLength(Contact.MaxNotesLength);
    }
}
