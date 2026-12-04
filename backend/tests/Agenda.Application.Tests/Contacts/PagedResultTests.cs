using Agenda.Application.Common.Models;

namespace Agenda.Application.Tests.Contacts;

public sealed class PagedResultTests
{
    [Theory]
    [InlineData(0, 10, 0)]
    [InlineData(10, 10, 1)]
    [InlineData(11, 10, 2)]
    [InlineData(95, 10, 10)]
    public void TotalPages_rounds_up(long totalItems, int pageSize, int expected) =>
        new PagedResult<string>([], 1, pageSize, totalItems).TotalPages.Should().Be(expected);

    [Fact]
    public void Navigation_flags_follow_the_current_page()
    {
        var middle = new PagedResult<string>([], 2, 10, 35);

        middle.HasPrevious.Should().BeTrue();
        middle.HasNext.Should().BeTrue();

        var first = new PagedResult<string>([], 1, 10, 5);

        first.HasPrevious.Should().BeFalse();
        first.HasNext.Should().BeFalse();
    }
}
