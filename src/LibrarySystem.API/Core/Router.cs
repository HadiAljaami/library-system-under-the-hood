using System.Text.RegularExpressions;

namespace LibrarySystem.API.Core;

/// <summary>
/// Router يدوي من الصفر — بديل ASP.NET Routing.
///
/// كيف يعمل الـ Routing في ASP.NET؟
///   1. عند بدء التطبيق: تُسجَّل كل الـ Routes (Method + Pattern + Handler)
///   2. عند كل Request: يُقارن الـ URL بالـ Patterns المسجّلة
///   3. إذا وجد تطابق: يستخرج Route Parameters ويستدعي الـ Handler
///
/// Route Parameters: /api/books/{id} → id = 5 إذا كان الـ URL /api/books/5
/// </summary>
public class Router
{
    private readonly List<RouteEntry> _routes = new();

    // ─── Registration ────────────────────────────────────────────
    public Router Get(string pattern, Func<HttpContext, RouteValues, Task> handler)
        => Add("GET", pattern, handler);

    public Router Post(string pattern, Func<HttpContext, RouteValues, Task> handler)
        => Add("POST", pattern, handler);

    public Router Put(string pattern, Func<HttpContext, RouteValues, Task> handler)
        => Add("PUT", pattern, handler);

    public Router Delete(string pattern, Func<HttpContext, RouteValues, Task> handler)
        => Add("DELETE", pattern, handler);

    private Router Add(string method, string pattern, Func<HttpContext, RouteValues, Task> handler)
    {
        _routes.Add(new RouteEntry(method, pattern, handler));
        return this;
    }

    // ─── Routing ─────────────────────────────────────────────────
    /// <summary>
    /// يبحث عن Route مطابق ويُنفّذ الـ Handler.
    /// إذا لم يجد: يُرجع 404.
    /// </summary>
    public async Task<bool> RouteAsync(HttpContext context)
    {
        var method = context.Request.Method.ToUpper();

        // نحذف Query String من الـ Path قبل المقارنة
        var path   = context.Request.Path.Value?.TrimEnd('/') ?? "/";

        foreach (var route in _routes)
        {
            if (route.Method != method) continue;

            var match = MatchRoute(route.Pattern, path);
            if (match is null) continue;

            // وجدنا تطابقاً — نُنفّذ الـ Handler
            await route.Handler(context, match);
            return true;
        }

        return false; // لا يوجد Route مطابق
    }

    /// <summary>
    /// يقارن URL بـ Pattern ويستخرج Route Parameters.
    ///
    /// مثال:
    ///   Pattern: /api/books/{id}
    ///   URL:     /api/books/42
    ///   Result:  { "id" → "42" }
    /// </summary>
    private static RouteValues? MatchRoute(string pattern, string path)
    {
        // حوّل Pattern إلى Regex
        // {id} → (?<id>[^/]+)
        var regexPattern = "^" +
            Regex.Replace(
                Regex.Escape(pattern),
                @"\\\{(\w+)\\\}",
                "(?<$1>[^/]+)"
            ) + "$";

        var match = Regex.Match(path, regexPattern, RegexOptions.IgnoreCase);
        if (!match.Success) return null;

        var values = new RouteValues();
        foreach (Group group in match.Groups)
        {
            if (!int.TryParse(group.Name, out _)) // تجاهل Groups الرقمية
                values[group.Name] = group.Value;
        }

        return values;
    }
}

/// <summary>
/// Route Parameters المستخرجة من الـ URL
/// </summary>
public class RouteValues : Dictionary<string, string>
{
    public int GetInt(string key)
    {
        if (!TryGetValue(key, out var val) || !int.TryParse(val, out var result))
            throw new ArgumentException($"Route parameter '{key}' is missing or not an integer");
        return result;
    }

    public string GetString(string key)
    {
        if (!TryGetValue(key, out var val))
            throw new ArgumentException($"Route parameter '{key}' is missing");
        return val;
    }
}

public record RouteEntry(
    string Method,
    string Pattern,
    Func<HttpContext, RouteValues, Task> Handler
);
