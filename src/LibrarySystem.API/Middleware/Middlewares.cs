using System.Diagnostics;
using System.Security.Claims;
using LibrarySystem.API.Core;
using LibrarySystem.Domain.Common;
using LibrarySystem.Domain.Interfaces.Services;
using LibrarySystem.Shared.Constants;

namespace LibrarySystem.API.Middleware;

// ════════════════════════════════════════════════
// ERROR HANDLING MIDDLEWARE
// ════════════════════════════════════════════════
/// <summary>
/// يلتقط أي Exception غير معالج ويُرجع Response موحّد.
///
/// بدلاً من أن يرى المستخدم:
///   500 Internal Server Error مع Stack Trace مكشوف
///
/// يرى:
///   { "success": false, "error": { "code": "INTERNAL_ERROR", "message": "..." } }
///
/// في كل Pipeline يجب أن يكون هذا الـ Middleware أول شيء
/// حتى يلتقط أخطاء كل الـ Middlewares التي تأتي بعده.
/// </summary>
public class ErrorMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ErrorMiddleware> _logger;

    public ErrorMiddleware(RequestDelegate next, ILogger<ErrorMiddleware> logger)
    {
        _next   = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext ctx)
    {
        try
        {
            await _next(ctx); // أكمل إلى الـ Middleware التالي
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unhandled exception for {Method} {Path}",
                ctx.Request.Method, ctx.Request.Path);

            // لا تكشف تفاصيل الخطأ للمستخدم
            var error = AppError.Internal("حدث خطأ غير متوقع، يرجى المحاولة لاحقاً");
            await ctx.WriteErrorAsync(error, 500);
        }
    }
}

// ════════════════════════════════════════════════
// AUTH MIDDLEWARE
// ════════════════════════════════════════════════
/// <summary>
/// يتحقق من الـ JWT في كل Request.
///
/// كيف يعمل؟
///   1. يقرأ Authorization Header: "Bearer eyJhbG..."
///   2. يستخرج الـ Token
///   3. يتحقق من الـ Signature والـ Expiry
///   4. إذا صحيح: يُعبّئ ctx.User بالـ Claims (userId, role)
///   5. إذا غير صحيح: يكمل بدون ctx.User (الـ Endpoints المحمية ستردّه)
///
/// لاحظ: الـ Middleware لا يرفض الـ Request هنا —
/// فقط يُعبّئ ctx.User إذا كان الـ Token صحيحاً.
/// الرفض يحدث في requireAuth() داخل كل Endpoint.
/// </summary>
public class AuthMiddleware
{
    private readonly RequestDelegate _next;
    private readonly IJwtProvider    _jwt;

    public AuthMiddleware(RequestDelegate next, IJwtProvider jwt)
    {
        _next = next;
        _jwt  = jwt;
    }

    public async Task InvokeAsync(HttpContext ctx)
    {
        var authHeader = ctx.Request.Headers.Authorization.ToString();

        if (authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            var token = authHeader["Bearer ".Length..].Trim();
            var (isValid, userId, role) = _jwt.ValidateAccessToken(token);

            if (isValid)
            {
                // نُعبّئ ctx.User بالـ Claims — هذا ما يفعله ASP.NET Identity تلقائياً
                var claims = new[]
                {
                    new Claim("sub",  userId.ToString()),
                    new Claim("role", role)
                };
                ctx.User = new ClaimsPrincipal(
                    new ClaimsIdentity(claims, "Bearer"));
            }
        }

        await _next(ctx);
    }
}

// ════════════════════════════════════════════════
// LOGGING MIDDLEWARE
// ════════════════════════════════════════════════
/// <summary>
/// يُسجّل كل Request مع وقت الاستجابة.
/// مفيد لمراقبة الأداء وتشخيص المشاكل.
/// </summary>
public class LoggingMiddleware
{
    private readonly RequestDelegate         _next;
    private readonly ILogger<LoggingMiddleware> _logger;

    public LoggingMiddleware(RequestDelegate next, ILogger<LoggingMiddleware> logger)
    {
        _next   = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext ctx)
    {
        var sw = Stopwatch.StartNew();

        await _next(ctx);

        sw.Stop();
        _logger.LogInformation(
            "{Method} {Path} → {StatusCode} ({Elapsed}ms)",
            ctx.Request.Method,
            ctx.Request.Path,
            ctx.Response.StatusCode,
            sw.ElapsedMilliseconds);
    }
}

// ════════════════════════════════════════════════
// AUTH GUARD HELPERS
// ════════════════════════════════════════════════
/// <summary>
/// دوال مساعدة للتحقق من الصلاحيات داخل الـ Endpoints.
/// </summary>
public static class AuthGuard
{
    /// <summary>
    /// يتحقق أن المستخدم مسجّل دخول — إذا لا يُرجع 401
    /// </summary>
    public static bool RequireAuth(HttpContext ctx, out int userId)
    {
        var id = ctx.GetUserId();
        userId = id ?? 0;
        return id.HasValue;
    }

    /// <summary>
    /// يتحقق أن المستخدم Admin — إذا لا يُرجع 403
    /// </summary>
    public static bool RequireAdmin(HttpContext ctx)
        => ctx.GetUserRole() == Roles.Admin;

    public static AppError UnauthorizedError()
        => AppError.Unauthorized("يجب تسجيل الدخول أولاً");

    public static AppError ForbiddenError()
        => AppError.Forbidden("هذه العملية تتطلب صلاحيات المشرف");
}
