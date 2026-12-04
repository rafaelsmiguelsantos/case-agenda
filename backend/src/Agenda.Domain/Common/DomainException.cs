namespace Agenda.Domain.Common;

/// <summary>
/// Raised when an attempt is made to put an aggregate into a state that
/// violates one of the business rules documented in <c>docs/business-rules.md</c>.
/// Carries a stable machine readable <see cref="Code"/> so the HTTP adapter can
/// translate it into a predictable payload for the frontend.
/// </summary>
public class DomainException : Exception
{
    public DomainException(string code, string message) : base(message)
    {
        Code = code;
    }

    /// <summary>Stable rule identifier, e.g. <c>BR-02</c> or <c>contact.email.invalid</c>.</summary>
    public string Code { get; }
}

/// <summary>A value object could not be built from the supplied input.</summary>
public sealed class InvalidValueException : DomainException
{
    public InvalidValueException(string code, string message) : base(code, message) { }
}

/// <summary>An aggregate level business rule was broken.</summary>
public sealed class BusinessRuleViolationException : DomainException
{
    public BusinessRuleViolationException(string code, string message) : base(code, message) { }
}
