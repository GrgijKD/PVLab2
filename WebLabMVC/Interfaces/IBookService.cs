using WebLabMVC.Models;

namespace WebLabMVC.Interfaces
{
    public interface IBookService
    {
        // Для Index
        Task<IEnumerable<Book>> GetAllBooksAsync();
        Task<(string[] Labels, int[] Counts)> GetGenreAnalyticsAsync();

        // Для Details/Edit/Delete
        Task<Book?> GetBookByIdAsync(int? id);

        // Для Create/Edit
        Task<string> SaveCoverImageAsync(IFormFile coverFile);
        Task<bool> AddBookAsync(Book book, int[] authorIds, int[] genreIds);
        Task<bool> UpdateBookAsync(Book book, IFormFile? coverFile, int[] authorIds, int[] genreIds, int[] shopIds);
        Task DeleteBookAsync(int id);

        // Для ViewBags
        Task<IEnumerable<Publisher>> GetPublishersAsync();
        Task<IEnumerable<Author>> GetAuthorsAsync();
        Task<IEnumerable<Genre>> GetGenresAsync();
        Task<IEnumerable<Shop>> GetShopsAsync();

        // Для перевірки кількості викликів
        void LogOperation(string message);
    }
}