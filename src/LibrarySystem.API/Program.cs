using LibrarySystem.API.Core;
using LibrarySystem.API.Endpoints;
using LibrarySystem.API.Middleware;
using LibrarySystem.Application.Services;
using LibrarySystem.Domain.Interfaces.Repositories;
using LibrarySystem.Domain.Interfaces.Services;
using LibrarySystem.Infrastructure.Auth;
using LibrarySystem.Infrastructure.Data;
using LibrarySystem.Infrastructure.Data.Repositories;
using LibrarySystem.Infrastructure.Storage;

var builder = WebApplication.CreateBuilder(args);

var connStr     = builder.Configuration.GetConnectionString("Default")
                  ?? throw new InvalidOperationException("Connection string 'Default' is missing");
var jwtSecret   = builder.Configuration["Jwt:SecretKey"]
                  ?? throw new InvalidOperationException("JWT SecretKey is missing");
var jwtExpiry   = int.TryParse(builder.Configuration["Jwt:ExpiryMinutes"], out var exp) ? exp : 60;
// تأكد أن المسار مطلق دائماً — PhysicalFileProvider يرفض المسارات النسبية
var configuredPath = builder.Configuration["Storage:UploadsPath"];
var uploadsPath = string.IsNullOrWhiteSpace(configuredPath)
    ? Path.Combine(builder.Environment.ContentRootPath, "uploads")
    : Path.IsPathRooted(configuredPath)
        ? configuredPath
        : Path.Combine(builder.Environment.ContentRootPath, configuredPath);

Directory.CreateDirectory(uploadsPath); // أنشئ المجلد إذا لم يكن موجوداً

// ── Manual IoC Container ──────────────────────────────────────
var container = new Container();

var dbFactory = new DbConnectionFactory(connStr);
var hasher    = new PasswordHasher();
var jwt       = new JwtProvider(jwtSecret, jwtExpiry);
var storage   = new FileStorageService(uploadsPath);

container
    .RegisterSingleton<DbConnectionFactory>(dbFactory)
    .RegisterSingleton<IPasswordHasher>(hasher)
    .RegisterSingleton<IJwtProvider>(jwt)
    .RegisterSingleton<IFileStorageService>(storage);

container
    .Register<IUserRepository,     UserRepository>()
    .Register<IBookRepository,     BookRepository>()
    .Register<IAuthorRepository,   AuthorRepository>()
    .Register<ICategoryRepository, CategoryRepository>()
    .Register<IReviewRepository,   ReviewRepository>()
    .Register<IDownloadRepository, DownloadRepository>();

container
    .Register<AuthService,     AuthService>()
    .Register<BookService,     BookService>()
    .Register<AuthorService,   AuthorService>()
    .Register<CategoryService, CategoryService>()
    .Register<ReviewService,   ReviewService>();

// ── Manual Router ─────────────────────────────────────────────
var router = new Router();

// Health Check — للتأكد أن السيرفر شغّال
router.Get("/health", async (ctx, _) =>
{
    ctx.Response.StatusCode  = 200;
    ctx.Response.ContentType = "application/json";
    await ctx.Response.WriteAsync("""{"status":"ok","message":"Library System is running!"}""");
});
AuthEndpoints    .Register(router, container);
BookEndpoints    .Register(router, container);
AuthorEndpoints  .Register(router, container);
CategoryEndpoints.Register(router, container);
ReviewEndpoints  .Register(router, container);

// ── ASP.NET Pipeline ──────────────────────────────────────────
builder.Logging.ClearProviders();
builder.Logging.AddConsole();

var app = builder.Build();

app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new Microsoft.Extensions.FileProviders.PhysicalFileProvider(uploadsPath),
    RequestPath  = "/uploads"
});

var loggerFactory = app.Services.GetRequiredService<ILoggerFactory>();

app.Use(async (ctx, next) =>
    await new ErrorMiddleware(next, loggerFactory.CreateLogger<ErrorMiddleware>()).InvokeAsync(ctx));

app.Use(async (ctx, next) =>
    await new LoggingMiddleware(next, loggerFactory.CreateLogger<LoggingMiddleware>()).InvokeAsync(ctx));

app.Use(async (ctx, next) =>
    await new AuthMiddleware(next, jwt).InvokeAsync(ctx));

app.Run(async ctx =>
{
    var handled = await router.RouteAsync(ctx);
    if (!handled)
    {
        ctx.Response.StatusCode  = 404;
        ctx.Response.ContentType = "application/json";
        await ctx.Response.WriteAsync(
            """{"success":false,"error":{"code":"NOT_FOUND","message":"المسار غير موجود"}}""");
    }
});

app.Run();
