using LibrarySystem.API.Core;
using LibrarySystem.API.Middleware;
using LibrarySystem.Application.DTOs.Auth;
using LibrarySystem.Application.DTOs.Books;
using LibrarySystem.Application.DTOs.Authors;
using LibrarySystem.Application.DTOs.Categories;
using LibrarySystem.Application.DTOs.Reviews;
using LibrarySystem.Application.Services;

namespace LibrarySystem.API.Endpoints;

// ════════════════════════════════════════════════
// AUTH ENDPOINTS
// ════════════════════════════════════════════════
public static class AuthEndpoints
{
    public static void Register(Router router, Container container)
    {
        // POST /api/auth/register
        router.Post("/api/auth/register", async (ctx, _) =>
        {
            var req = await ctx.ReadJsonAsync<RegisterRequest>();
            if (req is null) { await ctx.WriteErrorAsync(Domain.Common.AppError.Internal("طلب غير صحيح")); return; }

            var svc    = container.Resolve<AuthService>();
            var result = await svc.RegisterAsync(req);
            await ctx.WriteResultAsync(result, successCode: 201);
        });

        // POST /api/auth/login
        router.Post("/api/auth/login", async (ctx, _) =>
        {
            var req = await ctx.ReadJsonAsync<LoginRequest>();
            if (req is null) { await ctx.WriteErrorAsync(Domain.Common.AppError.Internal("طلب غير صحيح")); return; }

            var svc    = container.Resolve<AuthService>();
            var result = await svc.LoginAsync(req);
            await ctx.WriteResultAsync(result);
        });

        // POST /api/auth/refresh
        router.Post("/api/auth/refresh", async (ctx, _) =>
        {
            var req = await ctx.ReadJsonAsync<RefreshTokenRequest>();
            if (req is null) { await ctx.WriteErrorAsync(Domain.Common.AppError.Internal("طلب غير صحيح")); return; }

            var svc    = container.Resolve<AuthService>();
            var result = await svc.RefreshAsync(req);
            await ctx.WriteResultAsync(result);
        });

        // POST /api/auth/logout
        router.Post("/api/auth/logout", async (ctx, _) =>
        {
            if (!AuthGuard.RequireAuth(ctx, out var userId))
            { await ctx.WriteErrorAsync(AuthGuard.UnauthorizedError(), 401); return; }

            var svc    = container.Resolve<AuthService>();
            var result = await svc.LogoutAsync(userId);
            await ctx.WriteResultAsync(result);
        });

        // GET /api/auth/me
        router.Get("/api/auth/me", async (ctx, _) =>
        {
            if (!AuthGuard.RequireAuth(ctx, out var userId))
            { await ctx.WriteErrorAsync(AuthGuard.UnauthorizedError(), 401); return; }

            var svc    = container.Resolve<AuthService>();
            var result = await svc.GetProfileAsync(userId);
            await ctx.WriteResultAsync(result);
        });
    }
}

// ════════════════════════════════════════════════
// BOOK ENDPOINTS
// ════════════════════════════════════════════════
public static class BookEndpoints
{
    public static void Register(Router router, Container container)
    {
        // GET /api/books
        router.Get("/api/books", async (ctx, _) =>
        {
            var q = new BooksQueryParams(
                Page:       ctx.QueryInt("page", 1),
                PageSize:   ctx.QueryInt("pageSize", 10),
                Search:     ctx.QueryParam("search"),
                CategoryId: ctx.QueryIntNullable("categoryId"),
                AuthorId:   ctx.QueryIntNullable("authorId"),
                Language:   ctx.QueryParam("language")
            );

            var svc    = container.Resolve<BookService>();
            var result = await svc.GetAllAsync(q, ctx.GetBaseUrl());
            await ctx.WriteResultAsync(result);
        });

        // GET /api/books/{id}
        router.Get("/api/books/{id}", async (ctx, route) =>
        {
            var id     = route.GetInt("id");
            var svc    = container.Resolve<BookService>();
            var result = await svc.GetByIdAsync(id, ctx.GetBaseUrl());
            await ctx.WriteResultAsync(result);
        });

        // GET /api/books/{id}/download
        router.Get("/api/books/{id}/download", async (ctx, route) =>
        {
            if (!AuthGuard.RequireAuth(ctx, out var userId))
            { await ctx.WriteErrorAsync(AuthGuard.UnauthorizedError(), 401); return; }

            var bookId = route.GetInt("id");
            var svc    = container.Resolve<BookService>();
            var result = await svc.DownloadAsync(bookId, userId, ctx.GetClientIp());

            if (result.IsFailure)
            { await ctx.WriteErrorAsync(result.Error!, 404); return; }

            // Stream the file
            ctx.Response.ContentType = "application/pdf";
            ctx.Response.Headers.Append("Content-Disposition", $"attachment; filename=\"book_{bookId}.pdf\"");
            await result.Value!.CopyToAsync(ctx.Response.Body);
        });

        // POST /api/books  [Admin]
        router.Post("/api/books", async (ctx, _) =>
        {
            if (!AuthGuard.RequireAuth(ctx, out int _userId))
            { await ctx.WriteErrorAsync(AuthGuard.UnauthorizedError(), 401); return; }
            if (!AuthGuard.RequireAdmin(ctx))
            { await ctx.WriteErrorAsync(AuthGuard.ForbiddenError(), 403); return; }

            // Parse multipart form (book metadata + files)
            if (!ctx.Request.HasFormContentType)
            { await ctx.WriteErrorAsync(Domain.Common.AppError.Internal("يجب إرسال البيانات كـ multipart/form-data")); return; }

            var form = await ctx.Request.ReadFormAsync();

            var req = new CreateBookRequest(
                Title:        form["title"].ToString(),
                AuthorId:     int.TryParse(form["authorId"], out var aid) ? aid : 0,
                CategoryId:   int.TryParse(form["categoryId"], out var cid) ? cid : 0,
                ISBN:         form["isbn"].ToString().NullIfEmpty(),
                Description:  form["description"].ToString().NullIfEmpty(),
                Language:     form["language"].ToString().DefaultIfEmpty("Arabic"),
                PublishedYear:int.TryParse(form["publishedYear"], out var yr) ? yr : null
            );

            var bookFile   = form.Files.GetFile("bookFile");
            var coverFile  = form.Files.GetFile("coverImage");

            var svc    = container.Resolve<BookService>();
            var result = await svc.CreateAsync(
                req,
                bookFile?.OpenReadStream(),
                bookFile?.FileName,
                coverFile?.OpenReadStream(),
                coverFile?.FileName,
                ctx.GetBaseUrl());

            await ctx.WriteResultAsync(result, successCode: 201);
        });

        // PUT /api/books/{id}  [Admin]
        router.Put("/api/books/{id}", async (ctx, route) =>
        {
            if (!AuthGuard.RequireAuth(ctx, out int _userId))
            { await ctx.WriteErrorAsync(AuthGuard.UnauthorizedError(), 401); return; }
            if (!AuthGuard.RequireAdmin(ctx))
            { await ctx.WriteErrorAsync(AuthGuard.ForbiddenError(), 403); return; }

            var id  = route.GetInt("id");
            var req = await ctx.ReadJsonAsync<UpdateBookRequest>();
            if (req is null) { await ctx.WriteErrorAsync(Domain.Common.AppError.Internal("طلب غير صحيح")); return; }

            var svc    = container.Resolve<BookService>();
            var result = await svc.UpdateAsync(id, req, ctx.GetBaseUrl());
            await ctx.WriteResultAsync(result);
        });

        // DELETE /api/books/{id}  [Admin]
        router.Delete("/api/books/{id}", async (ctx, route) =>
        {
            if (!AuthGuard.RequireAuth(ctx, out int _userId))
            { await ctx.WriteErrorAsync(AuthGuard.UnauthorizedError(), 401); return; }
            if (!AuthGuard.RequireAdmin(ctx))
            { await ctx.WriteErrorAsync(AuthGuard.ForbiddenError(), 403); return; }

            var id     = route.GetInt("id");
            var svc    = container.Resolve<BookService>();
            var result = await svc.DeleteAsync(id);
            await ctx.WriteResultAsync(result);
        });
    }
}

// ════════════════════════════════════════════════
// AUTHOR ENDPOINTS
// ════════════════════════════════════════════════
public static class AuthorEndpoints
{
    public static void Register(Router router, Container container)
    {
        router.Get("/api/authors", async (ctx, _) =>
        {
            var svc    = container.Resolve<AuthorService>();
            var result = await svc.GetAllAsync();
            await ctx.WriteResultAsync(result);
        });

        router.Get("/api/authors/{id}", async (ctx, route) =>
        {
            var svc    = container.Resolve<AuthorService>();
            var result = await svc.GetByIdAsync(route.GetInt("id"));
            await ctx.WriteResultAsync(result);
        });

        router.Post("/api/authors", async (ctx, _) =>
        {
            if (!AuthGuard.RequireAuth(ctx, out int _userId))
            { await ctx.WriteErrorAsync(AuthGuard.UnauthorizedError(), 401); return; }
            if (!AuthGuard.RequireAdmin(ctx))
            { await ctx.WriteErrorAsync(AuthGuard.ForbiddenError(), 403); return; }

            var req = await ctx.ReadJsonAsync<CreateAuthorRequest>();
            if (req is null) { await ctx.WriteErrorAsync(Domain.Common.AppError.Internal("طلب غير صحيح")); return; }

            var svc    = container.Resolve<AuthorService>();
            var result = await svc.CreateAsync(req);
            await ctx.WriteResultAsync(result, 201);
        });

        router.Put("/api/authors/{id}", async (ctx, route) =>
        {
            if (!AuthGuard.RequireAuth(ctx, out int _userId))
            { await ctx.WriteErrorAsync(AuthGuard.UnauthorizedError(), 401); return; }
            if (!AuthGuard.RequireAdmin(ctx))
            { await ctx.WriteErrorAsync(AuthGuard.ForbiddenError(), 403); return; }

            var req = await ctx.ReadJsonAsync<UpdateAuthorRequest>();
            if (req is null) { await ctx.WriteErrorAsync(Domain.Common.AppError.Internal("طلب غير صحيح")); return; }

            var svc    = container.Resolve<AuthorService>();
            var result = await svc.UpdateAsync(route.GetInt("id"), req);
            await ctx.WriteResultAsync(result);
        });

        router.Delete("/api/authors/{id}", async (ctx, route) =>
        {
            if (!AuthGuard.RequireAuth(ctx, out int _userId))
            { await ctx.WriteErrorAsync(AuthGuard.UnauthorizedError(), 401); return; }
            if (!AuthGuard.RequireAdmin(ctx))
            { await ctx.WriteErrorAsync(AuthGuard.ForbiddenError(), 403); return; }

            var svc    = container.Resolve<AuthorService>();
            var result = await svc.DeleteAsync(route.GetInt("id"));
            await ctx.WriteResultAsync(result);
        });
    }
}

// ════════════════════════════════════════════════
// CATEGORY ENDPOINTS
// ════════════════════════════════════════════════
public static class CategoryEndpoints
{
    public static void Register(Router router, Container container)
    {
        router.Get("/api/categories", async (ctx, _) =>
        {
            var svc    = container.Resolve<CategoryService>();
            var result = await svc.GetAllAsync();
            await ctx.WriteResultAsync(result);
        });

        router.Get("/api/categories/{id}", async (ctx, route) =>
        {
            var svc    = container.Resolve<CategoryService>();
            var result = await svc.GetByIdAsync(route.GetInt("id"));
            await ctx.WriteResultAsync(result);
        });

        router.Post("/api/categories", async (ctx, _) =>
        {
            if (!AuthGuard.RequireAuth(ctx, out int _userId))
            { await ctx.WriteErrorAsync(AuthGuard.UnauthorizedError(), 401); return; }
            if (!AuthGuard.RequireAdmin(ctx))
            { await ctx.WriteErrorAsync(AuthGuard.ForbiddenError(), 403); return; }

            var req = await ctx.ReadJsonAsync<CreateCategoryRequest>();
            if (req is null) { await ctx.WriteErrorAsync(Domain.Common.AppError.Internal("طلب غير صحيح")); return; }

            var svc    = container.Resolve<CategoryService>();
            var result = await svc.CreateAsync(req);
            await ctx.WriteResultAsync(result, 201);
        });
    }
}

// ════════════════════════════════════════════════
// REVIEW ENDPOINTS
// ════════════════════════════════════════════════
public static class ReviewEndpoints
{
    public static void Register(Router router, Container container)
    {
        router.Get("/api/books/{id}/reviews", async (ctx, route) =>
        {
            var isAdmin = AuthGuard.RequireAdmin(ctx);
            var svc     = container.Resolve<ReviewService>();
            var result  = await svc.GetByBookAsync(route.GetInt("id"), isAdmin);
            await ctx.WriteResultAsync(result);
        });

        router.Post("/api/books/{id}/reviews", async (ctx, route) =>
        {
            if (!AuthGuard.RequireAuth(ctx, out var userId))
            { await ctx.WriteErrorAsync(AuthGuard.UnauthorizedError(), 401); return; }

            var req = await ctx.ReadJsonAsync<CreateReviewRequest>();
            if (req is null) { await ctx.WriteErrorAsync(Domain.Common.AppError.Internal("طلب غير صحيح")); return; }

            var svc    = container.Resolve<ReviewService>();
            var result = await svc.CreateAsync(route.GetInt("id"), userId, req);
            await ctx.WriteResultAsync(result, 201);
        });

        router.Put("/api/reviews/{id}/approve", async (ctx, route) =>
        {
            if (!AuthGuard.RequireAuth(ctx, out int _userId))
            { await ctx.WriteErrorAsync(AuthGuard.UnauthorizedError(), 401); return; }
            if (!AuthGuard.RequireAdmin(ctx))
            { await ctx.WriteErrorAsync(AuthGuard.ForbiddenError(), 403); return; }

            var svc    = container.Resolve<ReviewService>();
            var result = await svc.ApproveAsync(route.GetInt("id"));
            await ctx.WriteResultAsync(result);
        });

        router.Delete("/api/reviews/{id}", async (ctx, route) =>
        {
            if (!AuthGuard.RequireAuth(ctx, out int _userId))
            { await ctx.WriteErrorAsync(AuthGuard.UnauthorizedError(), 401); return; }
            if (!AuthGuard.RequireAdmin(ctx))
            { await ctx.WriteErrorAsync(AuthGuard.ForbiddenError(), 403); return; }

            var svc    = container.Resolve<ReviewService>();
            var result = await svc.DeleteAsync(route.GetInt("id"));
            await ctx.WriteResultAsync(result);
        });
    }
}

// ─── String Extension Helpers ────────────────────────────────
file static class StringExt
{
    public static string? NullIfEmpty(this string? s) =>
        string.IsNullOrWhiteSpace(s) ? null : s;

    public static string DefaultIfEmpty(this string? s, string def) =>
        string.IsNullOrWhiteSpace(s) ? def : s;
}
