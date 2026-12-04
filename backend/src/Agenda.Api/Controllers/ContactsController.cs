using Agenda.Api.Contracts;
using Agenda.Application.Common.Models;
using Agenda.Application.Contacts.Commands.CreateContact;
using Agenda.Application.Contacts.Commands.DeleteContact;
using Agenda.Application.Contacts.Commands.RestoreContact;
using Agenda.Application.Contacts.Commands.SetFavorite;
using Agenda.Application.Contacts.Dtos;
using Agenda.Application.Contacts.Queries.GetAgendaStats;
using Agenda.Application.Contacts.Queries.GetContactById;
using Agenda.Application.Contacts.Queries.SearchContacts;
using Agenda.Domain.Contacts;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Agenda.Api.Controllers;

/// <summary>
/// The agenda itself. Every endpoint is scoped to the authenticated owner
/// (BR-11); the controller only translates HTTP to a use case and back.
/// </summary>
[ApiController]
[Authorize]
[Route("api/contacts")]
[Produces("application/json")]
public sealed class ContactsController(ISender sender) : ControllerBase
{
    /// <summary>Lists the caller's contacts with search, filtering, sorting and paging.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<ContactDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<PagedResult<ContactDto>>> Search(
        [FromQuery] string? search,
        [FromQuery] ContactCategory? category,
        [FromQuery] bool? onlyFavorites,
        [FromQuery] bool deletedOnly = false,
        [FromQuery] ContactSortField sortBy = ContactSortField.Name,
        [FromQuery] bool descending = false,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = AgendaPolicy.DefaultPageSize,
        CancellationToken cancellationToken = default)
    {
        var result = await sender.Send(
            new SearchContactsQuery(
                search,
                category,
                onlyFavorites,
                deletedOnly,
                sortBy,
                descending,
                page,
                pageSize),
            cancellationToken);

        return Ok(result);
    }

    /// <summary>Dashboard counters for the caller's agenda.</summary>
    [HttpGet("stats")]
    [ProducesResponseType(typeof(AgendaStatsDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<AgendaStatsDto>> Stats(CancellationToken cancellationToken)
        => Ok(await sender.Send(new GetAgendaStatsQuery(), cancellationToken));

    /// <summary>Returns a single contact.</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ContactDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ContactDto>> GetById(
        Guid id,
        [FromQuery] bool includeDeleted = false,
        CancellationToken cancellationToken = default)
        => Ok(await sender.Send(new GetContactByIdQuery(id, includeDeleted), cancellationToken));

    /// <summary>Creates a contact.</summary>
    /// <response code="409">A business rule spanning several contacts was violated (BR-04, BR-05, BR-09, BR-12).</response>
    [HttpPost]
    [ProducesResponseType(typeof(ContactDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<ContactDto>> Create(
        [FromBody] CreateContactRequest request,
        CancellationToken cancellationToken)
    {
        var contact = await sender.Send(request.ToCommand(), cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id = contact.Id }, contact);
    }

    /// <summary>Replaces the editable fields of a contact.</summary>
    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(ContactDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<ContactDto>> Update(
        Guid id,
        [FromBody] UpdateContactRequest request,
        CancellationToken cancellationToken)
        => Ok(await sender.Send(request.ToCommand(id), cancellationToken));

    /// <summary>Flags or unflags a contact as favourite (BR-09).</summary>
    [HttpPatch("{id:guid}/favorite")]
    [ProducesResponseType(typeof(ContactDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ContactDto>> SetFavorite(
        Guid id,
        [FromBody] SetFavoriteRequest request,
        CancellationToken cancellationToken)
        => Ok(await sender.Send(new SetFavoriteCommand(id, request.IsFavorite), cancellationToken));

    /// <summary>Soft deletes a contact; it stays recoverable for 30 days (BR-10).</summary>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new DeleteContactCommand(id), cancellationToken);

        return NoContent();
    }

    /// <summary>Restores a soft deleted contact (BR-10).</summary>
    [HttpPost("{id:guid}/restore")]
    [ProducesResponseType(typeof(ContactDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ContactDto>> Restore(Guid id, CancellationToken cancellationToken)
        => Ok(await sender.Send(new RestoreContactCommand(id), cancellationToken));
}
