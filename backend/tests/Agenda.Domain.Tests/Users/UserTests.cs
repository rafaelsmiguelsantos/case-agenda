using Agenda.Domain.Common;
using Agenda.Domain.Users;

namespace Agenda.Domain.Tests.Users;

/// <summary>BR-15.</summary>
public sealed class UserTests
{
    private static readonly DateTimeOffset Now = new(2026, 5, 10, 12, 0, 0, TimeSpan.Zero);

    private static string FakeHash(string plain) => $"hashed:{plain}";

    [Fact]
    public void Register_builds_a_user_with_a_hashed_password()
    {
        var user = User.Register(" Demo User ", "DEMO@Agenda.dev", "agenda123", FakeHash, Now);

        user.Id.Should().NotBeEmpty();
        user.DisplayName.Should().Be("Demo User");
        user.Email.Value.Should().Be("demo@agenda.dev");
        user.PasswordHash.Should().Be("hashed:agenda123");
        user.CreatedAtUtc.Should().Be(Now);
        user.LastLoginAtUtc.Should().BeNull();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("A")]
    public void Register_requires_a_display_name(string? displayName)
    {
        var act = () => User.Register(displayName, "demo@agenda.dev", "agenda123", FakeHash, Now);

        act.Should().Throw<InvalidValueException>().Which.Code.Should().Be("BR-15");
    }

    [Theory]
    [InlineData(null, "Password is required")]
    [InlineData("short1", "between 8 and 128")]
    [InlineData("alphabetical", "one letter and one digit")]
    [InlineData("12345678", "one letter and one digit")]
    public void Register_enforces_password_strength(string? password, string expectedMessage)
    {
        var act = () => User.Register("Demo User", "demo@agenda.dev", password, FakeHash, Now);

        act.Should().Throw<InvalidValueException>().WithMessage($"*{expectedMessage}*");
    }

    [Fact]
    public void Register_rejects_an_invalid_email()
    {
        var act = () => User.Register("Demo User", "not-an-email", "agenda123", FakeHash, Now);

        act.Should().Throw<InvalidValueException>().Which.Code.Should().Be("BR-02");
    }

    [Fact]
    public void RegisterSuccessfulLogin_records_the_moment()
    {
        var user = User.Register("Demo User", "demo@agenda.dev", "agenda123", FakeHash, Now);

        user.RegisterSuccessfulLogin(Now.AddHours(3));

        user.LastLoginAtUtc.Should().Be(Now.AddHours(3));
    }
}
