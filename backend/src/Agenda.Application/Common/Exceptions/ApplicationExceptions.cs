namespace Agenda.Application.Common.Exceptions;

/// <summary>Base type for the failures a use case reports back to its adapter.</summary>
public abstract class ApplicationException : Exception
{
    protected ApplicationException(string code, string message) : base(message) => Code = code;

    public string Code { get; }
}

/// <summary>The requested aggregate does not exist (HTTP 404).</summary>
public sealed class NotFoundException : ApplicationException
{
    public NotFoundException(string resource, object key)
        : base("resource.not-found", $"{resource} '{key}' was not found.")
    {
    }
}

/// <summary>
/// The caller is authenticated but the resource belongs to somebody else (BR-11).
/// Reported as 404 by the HTTP adapter so ids of other users cannot be probed.
/// </summary>
public sealed class ForbiddenException : ApplicationException
{
    public ForbiddenException(string message) : base("access.forbidden", message)
    {
    }
}

/// <summary>A business rule that spans several rows was broken (HTTP 409).</summary>
public sealed class ConflictException : ApplicationException
{
    public ConflictException(string code, string message) : base(code, message)
    {
    }
}

/// <summary>Input failed the FluentValidation rules of the request (HTTP 422).</summary>
public sealed class InputValidationException : ApplicationException
{
    public InputValidationException(IDictionary<string, string[]> errors)
        : base("request.invalid", "One or more validation errors occurred.") => Errors = errors;

    public IDictionary<string, string[]> Errors { get; }
}
