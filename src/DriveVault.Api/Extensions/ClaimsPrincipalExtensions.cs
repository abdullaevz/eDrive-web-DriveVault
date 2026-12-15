using System.Security.Claims;
using DriveVault.Business.Exceptions;

namespace DriveVault.Api.Extensions;

public static class ClaimsPrincipalExtensions
{
    public static Guid GetUserId(this ClaimsPrincipal principal)
    {
        var raw = principal.FindFirstValue(ClaimTypes.NameIdentifier);
        if (Guid.TryParse(raw, out var userId))
            return userId;

        throw new UnauthorizedVaultException("Missing or invalid user session.");
    }
}
