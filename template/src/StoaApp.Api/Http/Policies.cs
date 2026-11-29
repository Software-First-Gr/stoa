using StoaApp.Common.Enums;

namespace StoaApp.Api.Http;

/// <summary>Authorization policies by name, so endpoints say who may call them in one word.</summary>
internal static class Policies
{
    public const string Customer = nameof(EnRole.Customer);
    public const string Staff = nameof(EnRole.Staff);
}
