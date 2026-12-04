using Agenda.Domain.Contacts;
using FluentValidation;

namespace Agenda.Application.Contacts.Queries.SearchContacts;

public sealed class SearchContactsQueryValidator : AbstractValidator<SearchContactsQuery>
{
    public SearchContactsQueryValidator()
    {
        RuleFor(q => q.Page)
            .GreaterThan(0).WithMessage("Page must be 1 or greater.");

        RuleFor(q => q.PageSize)
            .InclusiveBetween(1, AgendaPolicy.MaxPageSize)
            .WithMessage($"Page size must be between 1 and {AgendaPolicy.MaxPageSize}.");

        RuleFor(q => q.Search)
            .MaximumLength(120);
    }
}
