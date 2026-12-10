namespace SharedBills.Api.Services.Auth;

/// <summary>דורש אסימון כניסה תקף לכל בקשה ל-API, מלבד מסלולי הכניסה עצמם.</summary>
public class AuthMiddleware
{
    // מסלולים פתוחים: בדיקת מצב, הגדרה/כניסה ראשונה, ואיפוס סיסמה
    private static readonly string[] OpenPaths =
    [
        "/api/auth/status",
        "/api/auth/setup",
        "/api/auth/login",
        "/api/auth/reset-options",
        "/api/auth/reset-request",
        "/api/auth/reset-confirm"
    ];

    private readonly RequestDelegate _next;

    public AuthMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context, AuthState state)
    {
        var path = context.Request.Path.Value ?? string.Empty;

        var needsAuth =
            path.StartsWith("/api", StringComparison.OrdinalIgnoreCase) &&
            !HttpMethods.IsOptions(context.Request.Method) &&
            !OpenPaths.Contains(path.TrimEnd('/'), StringComparer.OrdinalIgnoreCase);

        if (needsAuth && !state.IsValid(GetToken(context.Request)))
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await context.Response.WriteAsJsonAsync(new { message = "נדרשת כניסה למערכת." });
            return;
        }

        await _next(context);
    }

    public static string? GetToken(HttpRequest request)
    {
        var header = request.Headers.Authorization.ToString();
        const string prefix = "Bearer ";
        return header.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
            ? header[prefix.Length..].Trim()
            : null;
    }
}
