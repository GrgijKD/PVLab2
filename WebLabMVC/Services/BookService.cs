using Microsoft.EntityFrameworkCore;
using WebLabMVC.Models;
using WebLabMVC.Interfaces;

namespace WebLabMVC.Services
{
    public class BookService(ApplicationDbContext context, IWebHostEnvironment env) : IBookService
    {
        private readonly ApplicationDbContext _context = context;
        private readonly IWebHostEnvironment _env = env;

        public async Task<IEnumerable<Book>> GetAllBooksAsync()
        {
            return await _context.Books
                .Include(b => b.Publisher)
                .Include(b => b.Authors)
                .Include(b => b.Genres)
                .Include(b => b.Shops)
                .ToListAsync();
        }

        public async Task<(string[] Labels, int[] Counts)> GetGenreAnalyticsAsync()
        {
            var data = await _context.Genres
                .Include(g => g.Books)
                .Select(g => new
                {
                    GenreName = g.Name,
                    BookCount = g.Books.Count
                })
                .ToListAsync();

            return (
                data.Select(d => d.GenreName).ToArray(),
                data.Select(d => d.BookCount).ToArray()
            );
        }

        public async Task<Book?> GetBookByIdAsync(int? id)
        {
            return await _context.Books
                .Include(b => b.Publisher)
                .Include(b => b.Authors)
                .Include(b => b.Genres)
                .Include(b => b.Shops)
                .FirstOrDefaultAsync(m => m.Id == id);
        }

        public async Task<string> SaveCoverImageAsync(IFormFile coverFile)
        {
            var uploads = Path.Combine(_env.WebRootPath ?? string.Empty, "images", "covers");
            Directory.CreateDirectory(uploads);

            var fileName = $"{Guid.NewGuid()}_{Path.GetFileName(coverFile.FileName)}";
            var filePath = Path.Combine(uploads, fileName);

            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await coverFile.CopyToAsync(stream);
            }

            return $"/images/covers/{fileName}";
        }

        public async Task<bool> AddBookAsync(Book book, int[] authorIds, int[] genreIds)
        {
            try
            {
                // Прив'язка авторів
                if (authorIds?.Length > 0)
                {
                    book.Authors = await _context.Authors
                        .Where(a => authorIds.Contains(a.Id))
                        .ToListAsync();
                }

                // Прив'язка жанрів
                if (genreIds?.Length > 0)
                {
                    book.Genres = await _context.Genres
                        .Where(g => genreIds.Contains(g.Id))
                        .ToListAsync();
                }

                _context.Add(book);
                await _context.SaveChangesAsync();
                await SyncAuthorGenres(); // Синхронізація авторів і жанрів
                return true;
            }
            catch
            {
                return false;
            }
        }

        public async Task<bool> UpdateBookAsync(Book book, IFormFile? coverFile, int[] authorIds, int[] genreIds, int[] shopIds)
        {
            var existingBook = await _context.Books
                .Include(b => b.Authors)
                .Include(b => b.Genres)
                .Include(b => b.Shops)
                .FirstOrDefaultAsync(b => b.Id == book.Id);

            if (existingBook == null) return false;

            // Оновлення базових полів
            existingBook.Title = book.Title;
            existingBook.Price = book.Price;
            existingBook.PublisherId = book.PublisherId;

            // Обробка фото
            if (coverFile != null)
            {
                existingBook.CoverUrl = await SaveCoverImageAsync(coverFile);
            }

            // Оновлення зв'язків
            existingBook.Authors = await _context.Authors.Where(a => authorIds.Contains(a.Id)).ToListAsync();
            existingBook.Genres = await _context.Genres.Where(g => genreIds.Contains(g.Id)).ToListAsync();
            existingBook.Shops = await _context.Shops.Where(s => shopIds.Contains(s.Id)).ToListAsync();

            await _context.SaveChangesAsync();
            await SyncAuthorGenres();
            return true;
        }

        public async Task DeleteBookAsync(int id)
        {
            var book = await _context.Books.FindAsync(id);
            if (book != null)
            {
                _context.Books.Remove(book);
                await _context.SaveChangesAsync();
                await SyncAuthorGenres();
            }
        }

        // Методи для випадаючих списків
        public async Task<IEnumerable<Publisher>> GetPublishersAsync() => await _context.Publishers.ToListAsync();
        public async Task<IEnumerable<Author>> GetAuthorsAsync() => await _context.Authors.ToListAsync();
        public async Task<IEnumerable<Genre>> GetGenresAsync() => await _context.Genres.ToListAsync();
        public async Task<IEnumerable<Shop>> GetShopsAsync() => await _context.Shops.ToListAsync();

        public void LogOperation(string message)
        {
            // Логування-перевірка
            System.Diagnostics.Debug.WriteLine($"[LOG]: {message}");
        }

        // Синхронізація
        private async Task SyncAuthorGenres()
        {
            var authors = await _context.Authors
                .Include(a => a.Books).ThenInclude(b => b.Genres)
                .Include(a => a.Genres)
                .ToListAsync();

            foreach (var author in authors)
            {
                var currentGenres = author.Books.SelectMany(b => b.Genres).Select(g => g.Id).Distinct();
                var genresToRemove = author.Genres.Where(g => !currentGenres.Contains(g.Id)).ToList();

                foreach (var genre in genresToRemove)
                {
                    author.Genres.Remove(genre);
                }
            }
            await _context.SaveChangesAsync();
        }
    }
}