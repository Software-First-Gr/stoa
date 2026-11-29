using System.Security.Claims;
using StoaApp.Application.Abstractions;
using StoaApp.Common.Enums;

namespace StoaApp.Api.Http;

/// <summary>Reads the signed-in user from the request's claims.</summary>
internal sealed class HttpCurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    private ClaimsPrincipal? Principal => accessor.HttpContext?.User;

    public string? UserId => Principal?.Identity?.IsAuthenticated == true ? Principal.FindFirstValue(ClaimTypes.NameIdentifier) : null;

    public EnRole? Role => Enum.TryParse<EnRole>(Principal?.FindFirstValue(ClaimTypes.Role), out var role) ? role : null;
}
