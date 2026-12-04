using Agenda.Application.Contacts.Dtos;
using Agenda.Application.Ports;
using Agenda.Domain.Contacts;
using AutoMapper;

namespace Agenda.Application.Common.Mapping;

/// <summary>
/// AutoMapper configuration for the write side. The read side is projected
/// directly by Dapper, so it does not go through AutoMapper at all; this profile
/// exists for the responses returned straight after a command.
/// </summary>
public sealed class ContactMappingProfile : Profile
{
    public ContactMappingProfile()
    {
        CreateMap<Contact, ContactDto>()
            .ForMember(dto => dto.Name, opt => opt.MapFrom(c => c.Name.Value))
            .ForMember(dto => dto.Initials, opt => opt.MapFrom(c => c.Name.Initials))
            .ForMember(dto => dto.Email, opt => opt.MapFrom(c => c.Email.Value))
            .ForMember(dto => dto.Phone, opt => opt.MapFrom(c => c.Phone.Digits))
            .ForMember(dto => dto.PhoneFormatted, opt => opt.MapFrom(c => c.Phone.Formatted))
            .ForMember(dto => dto.PhoneLineType, opt => opt.MapFrom(c => c.Phone.LineType.ToString()))
            .ForMember(dto => dto.Category, opt => opt.MapFrom(c => (int)c.Category))
            .ForMember(dto => dto.CategoryName, opt => opt.MapFrom(c => c.Category.ToString()))
            .ForMember(dto => dto.Age, opt => opt.MapFrom<ContactAgeResolver>());
    }
}

/// <summary>
/// Resolves the contact age against the injected clock instead of the ambient
/// system time, keeping the mapping deterministic under test.
/// </summary>
public sealed class ContactAgeResolver(IClock clock) : IValueResolver<Contact, ContactDto, int?>
{
    public int? Resolve(Contact source, ContactDto destination, int? destMember, ResolutionContext context) =>
        source.AgeOn(clock.Today);
}
