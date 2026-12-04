using System.ComponentModel.DataAnnotations;

namespace Agenda.Infrastructure.Security;

/// <summary>Bound from the <c>Jwt</c> configuration section and validated at startup.</summary>
public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    [Required]
    public string Issuer { get; set; } = "agenda-api";

    [Required]
    public string Audience { get; set; } = "agenda-spa";

    /// <summary>
    /// HMAC signing key. Must be at least 32 bytes. Supply it through an
    /// environment variable or user secret, never through source control.
    /// </summary>
    [Required]
    [MinLength(32)]
    public string SigningKey { get; set; } = string.Empty;

    [Range(5, 1440)]
    public int AccessTokenMinutes { get; set; } = 120;
}
