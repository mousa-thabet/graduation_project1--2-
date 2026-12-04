using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace graduation_project_backend.Controllers;

internal static class ControllerHelpers
{
    public static bool TryParseGuid(string? value, out Guid id)
    {
        return Guid.TryParse(value, out id) && id != Guid.Empty;
    }

    public static bool TryGetUserId(ClaimsPrincipal principal, out Guid userId)
    {
        var userIdValue = principal.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? principal.FindFirstValue(JwtRegisteredClaimNames.Sub);

        return Guid.TryParse(userIdValue, out userId) && userId != Guid.Empty;
    }
}
