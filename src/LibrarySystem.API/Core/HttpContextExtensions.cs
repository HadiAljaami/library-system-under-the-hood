using System.Text.Json;
using System.Text.Json.Serialization;
using LibrarySystem.Domain.Common;

namespace LibrarySystem.API.Core;

/// <summary>
/// Extensions على HttpContext لتسهيل قراءة الـ Request وكتابة الـ Response.
/// هذا ما تفعله أدوات مثل Minimal APIs لكن بشكل مخفي.
/// </summary>
public static class HttpContextExtensions
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy        = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition      = JsonIgnoreCondition.WhenWritingNull,
        WriteIndented               = false
    };

    // ─── Request Reading ─────────────────────────────────────────
    /// <summary>
    /// يقرأ الـ Request Body ويحوّله إلى كائن C#
    /// </summary>
    public static async Task<T?> ReadJsonAsync<T>(this HttpContext ctx)
    {
        try
        {
            using var reader = new StreamReader(ctx.Request.Body);
            var body = await reader.ReadToEndAsync();
            if (string.IsNullOrWhiteSpace(body)) return default;
            return JsonSerializer.Deserialize<T>(body, JsonOptions);
        }
        catch
        {
            return default;
        }
    }

    /// <summary>
    /// يقرأ Query Parameter من الـ URL
    /// /api/books?page=2&pageSize=10
    /// </summary>
    public static string? QueryParam(this HttpContext ctx, string key)
        => ctx.Request.Query.TryGetValue(key, out var val) ? val.ToString() : null;

    public static int QueryInt(this HttpContext ctx, string key, int defaultValue = 1)
        => int.TryParse(ctx.QueryParam(key), out var val) ? val : defaultValue;

    public static int? QueryIntNullable(this HttpContext ctx, string key)
        => int.TryParse(ctx.QueryParam(key), out var val) ? val : null;

    // ─── Response Writing ────────────────────────────────────────
    /// <summary>
    /// يرسل Response بصيغة JSON موحّدة:
    /// { "success": true, "data": {...} }
    /// </summary>
    public static async Task WriteJsonAsync<T>(this HttpContext ctx, T data, int statusCode = 200)
    {
        ctx.Response.StatusCode  = statusCode;
        ctx.Response.ContentType = "application/json; charset=utf-8";

        var response = new ApiResponse<T>(true, data, null);
        var json     = JsonSerializer.Serialize(response, JsonOptions);
        await ctx.Response.WriteAsync(json);
    }

    /// <summary>
    /// يرسل خطأ بصيغة JSON موحّدة:
    /// { "success": false, "error": { "code": "...", "message": "..." } }
    /// </summary>
    public static async Task WriteErrorAsync(this HttpContext ctx, AppError error, int statusCode = 400)
    {
        ctx.Response.StatusCode  = statusCode;
        ctx.Response.ContentType = "application/json; charset=utf-8";

        var response = new ApiResponse<object>(false, null, error);
        var json     = JsonSerializer.Serialize(response, JsonOptions);
        await ctx.Response.WriteAsync(json);
    }

    /// <summary>
    /// يحوّل Result إلى HTTP Response تلقائياً
    /// </summary>
    public static async Task WriteResultAsync<T>(
        this HttpContext ctx,
        Result<T> result,
        int successCode = 200)
    {
        if (result.IsSuccess)
            await ctx.WriteJsonAsync(result.Value, successCode);
        else
            await ctx.WriteErrorAsync(result.Error!, GetStatusCode(result.Error!.Code));
    }

    public static async Task WriteResultAsync(this HttpContext ctx, Result result)
    {
        if (result.IsSuccess)
        {
            ctx.Response.StatusCode = 204; // No Content
        }
        else
        {
            await ctx.WriteErrorAsync(result.Error!, GetStatusCode(result.Error!.Code));
        }
    }

    // ─── Auth Helpers ────────────────────────────────────────────
    public static int? GetUserId(this HttpContext ctx)
    {
        var claim = ctx.User.FindFirst("sub");
        return int.TryParse(claim?.Value, out var id) ? id : null;
    }

    public static string? GetUserRole(this HttpContext ctx)
        => ctx.User.FindFirst("role")?.Value;

    public static string GetClientIp(this HttpContext ctx)
        => ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown";

    public static string GetBaseUrl(this HttpContext ctx)
        => $"{ctx.Request.Scheme}://{ctx.Request.Host}";

    // ─── Status Code Mapping ────────────────────────────────────
    private static int GetStatusCode(string errorCode) => errorCode switch
    {
        Shared.Constants.ErrorCodes.Unauthorized      => 401,
        Shared.Constants.ErrorCodes.Forbidden         => 403,
        Shared.Constants.ErrorCodes.BookNotFound      => 404,
        Shared.Constants.ErrorCodes.AuthorNotFound    => 404,
        Shared.Constants.ErrorCodes.CategoryNotFound  => 404,
        Shared.Constants.ErrorCodes.UserNotFound      => 404,
        Shared.Constants.ErrorCodes.ReviewNotFound    => 404,
        Shared.Constants.ErrorCodes.NotFound          => 404,
        Shared.Constants.ErrorCodes.InternalError     => 500,
        _                                              => 400
    };
}

// ─── API Response Envelope ───────────────────────────────────
public record ApiResponse<T>(
    bool      Success,
    T?        Data,
    AppError? Error
);
