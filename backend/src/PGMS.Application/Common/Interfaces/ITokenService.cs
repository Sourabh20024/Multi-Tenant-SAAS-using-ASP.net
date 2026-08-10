using PGMS.Domain.Entities;
using System.Security.Claims;

namespace PGMS.Application.Common.Interfaces;

/// <summary>
/// JWT token generation and validation service.
/// Lives in Application layer as an interface — implemented in Infrastructure.
/// </summary>
public interface ITokenService
{
    /// <summary>Generates a signed JWT access token for the given user and roles.</summary>
    string GenerateAccessToken(ApplicationUser user, IList<string> roles);

    /// <summary>Generates a cryptographically random refresh token (plaintext, to be hashed before storage).</summary>
    string GenerateRefreshToken();

    /// <summary>Extracts the ClaimsPrincipal from an expired (but otherwise valid) JWT token.</summary>
    ClaimsPrincipal GetPrincipalFromExpiredToken(string token);

    /// <summary>Hashes a plaintext refresh token for safe storage.</summary>
    string HashToken(string token);
}
