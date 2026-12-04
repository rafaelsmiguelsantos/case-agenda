namespace Agenda.Application.Users.Commands.Login;

/// <summary>BR-17 — authentication failed; deliberately says nothing more.</summary>
public sealed class InvalidCredentialsException : Common.Exceptions.ApplicationException
{
    public InvalidCredentialsException()
        : base("auth.invalid-credentials", "E-mail or password is incorrect.")
    {
    }
}
