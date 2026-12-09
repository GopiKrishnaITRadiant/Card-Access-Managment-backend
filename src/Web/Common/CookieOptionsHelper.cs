namespace CardAccessManagement.Web.Common;

public static class CookieOptionsHelper
{
    private const string CookiePath = "/api/auth";

    public static CookieOptions RefreshToken(
        DateTimeOffset expiresAt,
        bool isProduction,
        SameSiteMode sameSite = SameSiteMode.Lax)
    {
        var now = DateTimeOffset.UtcNow;
        var remaining = expiresAt - now;

        return new CookieOptions
        {
            HttpOnly = true,
            Secure = isProduction || sameSite == SameSiteMode.None,
            SameSite = sameSite,
            Path = CookiePath,
            IsEssential = true,
            Expires = expiresAt,
            MaxAge = remaining > TimeSpan.Zero ? remaining : TimeSpan.Zero
        };
    }

    public static CookieOptions ClearRefreshToken(
        bool isProduction,
        SameSiteMode sameSite = SameSiteMode.Lax) =>
        new()
        {
            HttpOnly = true,
            Secure = isProduction || sameSite == SameSiteMode.None,
            SameSite = sameSite,
            Path = CookiePath
        };
}