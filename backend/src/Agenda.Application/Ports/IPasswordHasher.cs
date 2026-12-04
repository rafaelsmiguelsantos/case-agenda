namespace Agenda.Application.Ports;

/// <summary>Port for password hashing, implemented with PBKDF2 in the infrastructure.</summary>
public interface IPasswordHasher
{
    string Hash(string plainPassword);

    bool Verify(string plainPassword, string passwordHash);
}
