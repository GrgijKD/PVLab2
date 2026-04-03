using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using System.Text;
using System.Timers;
using WebLabMVC.Controllers;
using WebLabMVC.Interfaces;
using WebLabMVC.Models;
using Xunit;

namespace PVLab2
{
    namespace WebLabMVC.Tests
    {
        public class BooksControllerTests
        {
            private readonly Mock<IBookService> _mockService;
            private readonly BooksController _controller;

            public BooksControllerTests()
            {
                _mockService = new Mock<IBookService>();
                _controller = new BooksController(_mockService.Object);
            }

            [Fact]
            public async Task Create_Post_CompleteScenario_MeetsAllRequirements()
            {
                var book = new Book { Id = 1, Title = "Тестова книга", Price = "100.00" };
                var authorIds = new[] { 1 };
                var genreIds = new[] { 1 };

                // Різні відповіді для кожного наступного виклику
                // Нехай викликаємо метод отримання видавництв двічі
                _mockService.SetupSequence(s => s.GetPublishersAsync())
                    .ReturnsAsync([new() { Id = 1, Name = "Перше" }])
                    .ReturnsAsync([new() { Id = 2, Name = "Друге" }]);

                // Співставлення параметрів
                // Якщо ціна книги рівна "100.00" => true
                _mockService.Setup(s => s.AddBookAsync(
                    It.Is<Book>(b => b.Price == "100.00"),
                    It.IsAny<int[]>(),
                    It.IsAny<int[]>()))
                    .ReturnsAsync(true);

                // Налаштування послідовності викликів
                var sequence = new MockSequence();
                _mockService.InSequence(sequence).Setup(s => s.AddBookAsync(It.IsAny<Book>(), It.IsAny<int[]>(), It.IsAny<int[]>())).ReturnsAsync(true);
                _mockService.InSequence(sequence).Setup(s => s.LogOperation(It.IsAny<string>()));

                var result = await _controller.Create(book, null, authorIds, genreIds);

                // Викликаємо метод два рази
                await _mockService.Object.GetPublishersAsync();
                await _mockService.Object.GetPublishersAsync();

                // Перевірка, що метод LogOperation викликано рівно 1 раз
                _mockService.Verify(s => s.LogOperation(It.Is<string>(m => m.Contains("Тестова книга"))), Times.Once);

                Assert.IsType<RedirectToActionResult>(result);
            }

            [Fact]
            public async Task Create_Post_ThrowsException_Scenario()
            {
                var book = new Book { Title = "Книга-помилка", Price = "50.00" };

                // Сценарій, за якого мок генерує виключення
                _mockService.Setup(s => s.AddBookAsync(It.IsAny<Book>(), It.IsAny<int[]>(), It.IsAny<int[]>()))
                    .ThrowsAsync(new System.Exception("Критична помилка бази даних"));

                // Перевіряємо, як контролер обробляє виключення
                await Assert.ThrowsAsync<System.Exception>(() => _controller.Create(book, null, null, null));
            }

            [Fact]
            public async Task Create_Post_HandlesFileException_Scenario()
            {
                var fileMock = new Mock<IFormFile>();

                fileMock.Setup(f => f.FileName).Returns("test.jpg");
                fileMock.Setup(f => f.Length).Returns(1024);

                // Налаштування сервісу на викидання помилки
                _mockService.Setup(s => s.SaveCoverImageAsync(It.IsAny<IFormFile>()))
                    .ThrowsAsync(new System.IO.IOException("Диск заповнений"));

                // Заповнення моделі для проходження валідації
                var book = new Book
                {
                    Title = "Книга з файлом",
                    Price = "20.00",
                    PublisherId = 1
                };

                var task = _controller.Create(book, fileMock.Object, [1], [1]);

                await Assert.ThrowsAsync<System.IO.IOException>(() => task);
            }
        }
    }
}
