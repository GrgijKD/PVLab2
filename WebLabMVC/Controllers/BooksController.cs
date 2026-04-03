using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using WebLabMVC.Models;
using WebLabMVC.Interfaces;

namespace WebLabMVC.Controllers
{
    public class BooksController(IBookService bookService) : Controller
    {
        private readonly IBookService _bookService = bookService;

        // GET: Books
        public async Task<IActionResult> Index()
        {
            var books = await _bookService.GetAllBooksAsync();
            var (labels, counts) = await _bookService.GetGenreAnalyticsAsync();

            ViewData["GenreLabels"] = labels;
            ViewData["GenreCounts"] = counts;

            return View(books);
        }

        // GET: Books/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var book = await _bookService.GetBookByIdAsync(id);

            if (book == null) return NotFound();
            return View(book);
        }

        // GET: Books/Create
        public async Task<IActionResult> Create()
        {
            await PopulateSelectLists();
            return View();
        }

        // POST: Books/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Book book, IFormFile? coverFile, int[] Authors, int[] Genres)
        {
            // Валідація ціни
            if (!decimal.TryParse(book.Price?.Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out var price)
                || price < 0.01M || price > 999999.99M)
            {
                ModelState.AddModelError("Price", "Ціна має бути від 0.01 до 999999.99");
            }

            if (ModelState.IsValid)
            {
                // Виносимо роботу з файлами в сервіс
                if (coverFile != null && coverFile.Length > 0)
                {
                    book.CoverUrl = await _bookService.SaveCoverImageAsync(coverFile);
                }
                else if (string.IsNullOrEmpty(book.CoverUrl))
                {
                    book.CoverUrl = "/images/covers/default.jpg";
                }

                book.Price = price.ToString(CultureInfo.InvariantCulture);

                // Виклик сервісу для збереження в БД
                var result = await _bookService.AddBookAsync(book, Authors, Genres);

                if (result)
                {
                    // Перевірка, що метод було викликано
                    _bookService.LogOperation($"Створено нову книгу: {book.Title}");
                    return RedirectToAction(nameof(Index));
                }
            }

            await PopulateSelectLists(book);
            return View(book);
        }

        // GET: Books/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var book = await _bookService.GetBookByIdAsync(id);
            if (book == null) return NotFound();

            await PopulateSelectLists(book);
            return View(book);
        }

        // POST: Books/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Book book, IFormFile? coverFile, int[] Authors, int[] Genres, int[] Shops)
        {
            if (id != book.Id) return NotFound();

            if (!decimal.TryParse(book.Price?.Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out var price)
                || price < 0.01M || price > 999999.99M)
            {
                ModelState.AddModelError("Price", "Ціна має бути від 0.01 до 999999.99");
            }

            if (ModelState.IsValid)
            {
                book.Price = price.ToString(CultureInfo.InvariantCulture);

                // Виклик сервісу для оновлення
                var success = await _bookService.UpdateBookAsync(book, coverFile, Authors, Genres, Shops);

                if (success)
                {
                    _bookService.LogOperation($"Оновлено книгу ID: {id}");
                    return RedirectToAction(nameof(Index));
                }

                return NotFound();
            }

            await PopulateSelectLists(book);
            return View(book);
        }

        // GET: Books/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();

            var book = await _bookService.GetBookByIdAsync(id);
            if (book == null) return NotFound();

            return View(book);
        }

        // POST: Books/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            await _bookService.DeleteBookAsync(id);
            _bookService.LogOperation($"Видалено книгу ID: {id}");
            return RedirectToAction(nameof(Index));
        }

        // Допоміжний метод для заповнення списків через сервіс
        private async Task PopulateSelectLists(Book? book = null)
        {
            book ??= new Book();

            var publishers = await _bookService.GetPublishersAsync();
            var authors = await _bookService.GetAuthorsAsync();
            var genres = await _bookService.GetGenresAsync();
            var shops = await _bookService.GetShopsAsync();

            ViewBag.Publishers = new SelectList(publishers.OrderBy(p => p.Name), "Id", "Name", book.PublisherId);
            ViewBag.Authors = new MultiSelectList(authors.OrderBy(a => a.FullName), "Id", "FullName", book.Authors?.Select(a => a.Id));
            ViewBag.Genres = new MultiSelectList(genres.OrderBy(g => g.Name), "Id", "Name", book.Genres?.Select(g => g.Id));
            ViewBag.Shops = new MultiSelectList(shops.OrderBy(s => s.Name), "Id", "Name", book.Shops?.Select(s => s.Id));
        }
    }
}