using Agenda.Application.Common.Exceptions;
using Agenda.Application.Ports;
using Agenda.Application.Tests.Infrastructure;
using Agenda.Application.Users.Commands.Login;
using Agenda.Application.Users.Commands.RegisterUser;
using Agenda.Domain.Users;
using NSubstitute;

namespace Agenda.Application.Tests.Users;

public sealed class AuthenticationHandlerTests
{
    private readonly IUserRepository _users = Substitute.For<IUserRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly IPasswordHasher _hasher = Substitute.For<IPasswordHasher>();
    private readonly IAccessTokenIssuer _tokens = Substitute.For<IAccessTokenIssuer>();
    private readonly FakeClock _clock = FakeClock.At(2026, 5, 10);

    public AuthenticationHandlerTests()
    {
        _hasher.Hash(Arg.Any<string>()).Returns(call => $"hashed:{call.Arg<string>()}");
        _tokens
            .Issue(Arg.Any<User>())
            .Returns(new AccessToken("a.jwt.token", _clock.UtcNow.AddHours(2)));
    }

    private RegisterUserCommandHandler RegisterHandler() =>
        new(_users, _unitOfWork, _hasher, _tokens, _clock);

    private LoginCommandHandler LoginHandler() =>
        new(_users, _unitOfWork, _hasher, _tokens, _clock);

    [Fact]
    public async Task Register_creates_the_account_and_returns_a_token()
    {
        var result = await RegisterHandler().Handle(
            new RegisterUserCommand("Demo User", "DEMO@agenda.dev", "agenda123"),
            CancellationToken.None);

        result.Email.Should().Be("demo@agenda.dev");
        result.DisplayName.Should().Be("Demo User");
        result.AccessToken.Should().Be("a.jwt.token");
        result.ExpiresAtUtc.Should().Be(_clock.UtcNow.AddHours(2));

        _users.Received(1).Add(Arg.Is<User>(u => u.PasswordHash == "hashed:agenda123"));
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Register_rejects_an_email_already_in_use_with_BR_16()
    {
        _users.EmailExistsAsync("demo@agenda.dev", Arg.Any<CancellationToken>()).Returns(true);

        var act = () => RegisterHandler().Handle(
            new RegisterUserCommand("Demo User", "demo@agenda.dev", "agenda123"),
            CancellationToken.None);

        (await act.Should().ThrowAsync<ConflictException>()).Which.Code.Should().Be("BR-16");
        _users.DidNotReceive().Add(Arg.Any<User>());
    }

    [Fact]
    public async Task Login_returns_a_token_and_records_the_moment()
    {
        var user = User.Register("Demo User", "demo@agenda.dev", "agenda123", _hasher.Hash, _clock.UtcNow);
        _users.GetByEmailAsync("demo@agenda.dev", Arg.Any<CancellationToken>()).Returns(user);
        _hasher.Verify("agenda123", user.PasswordHash).Returns(true);
        _clock.Advance(TimeSpan.FromDays(1));

        var result = await LoginHandler().Handle(
            new LoginCommand(" DEMO@agenda.dev ", "agenda123"),
            CancellationToken.None);

        result.UserId.Should().Be(user.Id);
        user.LastLoginAtUtc.Should().Be(_clock.UtcNow);
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Login_fails_the_same_way_for_an_unknown_account()
    {
        _users.GetByEmailAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns((User?)null);

        var act = () => LoginHandler().Handle(
            new LoginCommand("nobody@agenda.dev", "agenda123"),
            CancellationToken.None);

        (await act.Should().ThrowAsync<InvalidCredentialsException>())
            .Which.Message.Should().Be("E-mail or password is incorrect.");
    }

    [Fact]
    public async Task Login_fails_the_same_way_for_a_wrong_password()
    {
        var user = User.Register("Demo User", "demo@agenda.dev", "agenda123", _hasher.Hash, _clock.UtcNow);
        _users.GetByEmailAsync("demo@agenda.dev", Arg.Any<CancellationToken>()).Returns(user);
        _hasher.Verify(Arg.Any<string>(), Arg.Any<string>()).Returns(false);

        var act = () => LoginHandler().Handle(
            new LoginCommand("demo@agenda.dev", "wrong-password-1"),
            CancellationToken.None);

        (await act.Should().ThrowAsync<InvalidCredentialsException>())
            .Which.Message.Should().Be("E-mail or password is incorrect.");
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}
