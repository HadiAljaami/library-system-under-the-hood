using LibrarySystem.Domain.Common;
using LibrarySystem.Domain.Entities;

namespace LibrarySystem.Domain.Interfaces.Repositories;

public interface IUserRepository
{
    Task<User?>  GetByIdAsync(int id);
    Task<User?>  GetByEmailAsync(string email);
    Task<User?>  GetByUsernameAsync(string username);
    Task<User?>  GetByRefreshTokenAsync(string refreshToken);
    Task<int>    CreateAsync(User user);
    Task         UpdateRefreshTokenAsync(int userId, string? token, DateTime? expiry);
    Task<bool>   EmailExistsAsync(string email);
    Task<bool>   UsernameExistsAsync(string username);
}

public interface IBookRepository
{
    Task<Book?>              GetByIdAsync(int id);
    Task<PagedResult<Book>>  GetAllAsync(int page, int pageSize, string? search,
                                         int? categoryId, int? authorId, string? language);
    Task<int>                CreateAsync(Book book);
    Task                     UpdateAsync(Book book);
    Task                     DeleteAsync(int id);
    Task                     IncrementDownloadCountAsync(int bookId);
    Task<bool>               IsbnExistsAsync(string isbn, int? excludeId = null);
}

public interface IAuthorRepository
{
    Task<Author?>             GetByIdAsync(int id);
    Task<IEnumerable<Author>> GetAllAsync();
    Task<int>                 CreateAsync(Author author);
    Task                      UpdateAsync(Author author);
    Task                      DeleteAsync(int id);
    Task<bool>                HasBooksAsync(int authorId);
}

public interface ICategoryRepository
{
    Task<Category?>             GetByIdAsync(int id);
    Task<IEnumerable<Category>> GetAllAsync();
    Task<int>                   CreateAsync(Category category);
    Task                        UpdateAsync(Category category);
    Task<bool>                  NameExistsAsync(string name, int? excludeId = null);
}

public interface IReviewRepository
{
    Task<Review?>              GetByIdAsync(int id);
    Task<IEnumerable<Review>>  GetByBookIdAsync(int bookId, bool approvedOnly = true);
    Task<int>                  CreateAsync(Review review);
    Task                       ApproveAsync(int id);
    Task                       DeleteAsync(int id);
    Task<bool>                 UserAlreadyReviewedAsync(int userId, int bookId);
}

public interface IDownloadRepository
{
    Task                       LogAsync(Download download);
    Task<IEnumerable<Download>> GetByUserIdAsync(int userId);
    Task<bool>                 UserDownloadedBookAsync(int userId, int bookId);
}
