using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.Text.Json;
using UserService.Data;
using UserService.Models;

namespace UserService.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class BooksController : ControllerBase
    {
        private readonly UserDbContext _context;
        private readonly IWebHostEnvironment _env;

        public BooksController(UserDbContext context, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }

        // ✅ Получить все книги продавца
        [Authorize]
        [HttpGet("seller")]
        public async Task<IActionResult> GetSellerBooks()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim == null || !int.TryParse(userIdClaim.Value, out int userId))
                return Unauthorized();

            var books = await _context.Books
                .Where(b => b.SellerId == userId)
                .OrderByDescending(b => b.CreatedAt)
                .ToListAsync();

            var response = books.Select(b => new
            {
                b.Id,
                b.Title,
                b.Author,
                b.Year,
                b.Publisher,
                b.Price,
                b.Quantity,
                b.BookType,
                b.Category,
                b.Language,
                b.CoverType,
                b.Pages,
                b.Isbn,
                b.Condition,
                b.Description,
                Photos = string.IsNullOrEmpty(b.Photos) ? new string[] { } : JsonSerializer.Deserialize<string[]>(b.Photos),
                DeliveryOptions = string.IsNullOrEmpty(b.DeliveryOptions) ? null : JsonSerializer.Deserialize<DeliveryOptionsDto>(b.DeliveryOptions),
                b.Status,
                b.CreatedAt
            });

            return Ok(response);
        }

        // ✅ Получить все книги для каталога
        [HttpGet]
        public async Task<IActionResult> GetAllBooks()
        {
            var books = await _context.Books
                .Include(b => b.Seller)
                .Where(b => b.Status == "available")
                .OrderByDescending(b => b.CreatedAt)
                .ToListAsync();

            var response = books.Select(b => new
            {
                b.Id,
                b.Title,
                b.Author,
                b.Year,
                b.Publisher,
                b.Price,
                b.Quantity,
                b.BookType,
                b.Category,
                b.Language,
                b.CoverType,
                b.Pages,
                b.Isbn,
                b.Condition,
                b.Description,
                Photos = string.IsNullOrEmpty(b.Photos) ? new string[] { } : JsonSerializer.Deserialize<string[]>(b.Photos),
                b.Status,
                Seller = new
                {
                    id = b.Seller?.id,  // 👈 ИСПРАВЛЕНО: id с маленькой буквы
                    b.Seller?.Username,
                    b.Seller?.FullName,
                    b.Seller?.CompanyName,
                    Avatar = b.Seller?.Avatar != null ? $"/avatars/{b.Seller.Avatar}" : null
                }
            });

            return Ok(response);
        }

        // ✅ Получить книгу по ID
        [HttpGet("{id}")]
        public async Task<IActionResult> GetBookById(int id)
        {
            var book = await _context.Books
                .Include(b => b.Seller)
                .FirstOrDefaultAsync(b => b.Id == id);

            if (book == null)
                return NotFound("Книга не найдена");

            var response = new
            {
                book.Id,
                book.Title,
                book.Author,
                book.Year,
                book.Publisher,
                book.Price,
                book.Quantity,
                book.BookType,
                book.Category,
                book.Language,
                book.CoverType,
                book.Pages,
                book.Isbn,
                book.Condition,
                book.Description,
                Photos = string.IsNullOrEmpty(book.Photos) ? new string[] { } : JsonSerializer.Deserialize<string[]>(book.Photos),
                DeliveryOptions = string.IsNullOrEmpty(book.DeliveryOptions) ? null : JsonSerializer.Deserialize<DeliveryOptionsDto>(book.DeliveryOptions),
                book.Status,
                Seller = new
                {
                    id = book.Seller?.id,  // 👈 ИСПРАВЛЕНО: id с маленькой буквы
                    book.Seller?.Username,
                    book.Seller?.FullName,
                    book.Seller?.CompanyName,
                    Avatar = book.Seller?.Avatar != null ? $"/avatars/{book.Seller.Avatar}" : null
                }
            };

            return Ok(response);
        }

        // ✅ Создать книгу
        [Authorize]
        [HttpPost]
        public async Task<IActionResult> CreateBook([FromBody] CreateBookRequest request)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim == null || !int.TryParse(userIdClaim.Value, out int userId))
                return Unauthorized();

            // Проверяем, что пользователь - продавец
            var user = await _context.Users.FindAsync(userId);
            if (user?.UserType != "seller")
                return BadRequest("Только продавцы могут добавлять книги");

            var book = new Book
            {
                Title = request.Title,
                Author = request.Author,
                Year = request.Year,
                Publisher = request.Publisher,
                Price = request.Price,
                Quantity = request.Quantity,
                BookType = request.BookType,
                Category = request.Category,
                Language = request.Language,
                CoverType = request.CoverType,
                Pages = request.Pages,
                Isbn = request.Isbn,
                Condition = request.Condition,
                Description = request.Description,
                DeliveryOptions = request.DeliveryOptions != null ? JsonSerializer.Serialize(request.DeliveryOptions) : "{}",
                SellerId = userId
            };

            _context.Books.Add(book);
            await _context.SaveChangesAsync();

            return Ok(new { 
                message = "Книга успешно добавлена",
                bookId = book.Id 
            });
        }

        // ✅ Загрузить фото книги
        [Authorize]
        [HttpPost("{id}/photos")]
        public async Task<IActionResult> UploadBookPhotos(int id, List<IFormFile> photos)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim == null || !int.TryParse(userIdClaim.Value, out int userId))
                return Unauthorized();

            var book = await _context.Books.FindAsync(id);
            if (book == null)
                return NotFound("Книга не найдена");

            if (book.SellerId != userId)
                return Forbid("Вы не можете редактировать эту книгу");

            if (photos == null || photos.Count == 0)
                return BadRequest("Файлы не выбраны");

            if (photos.Count > 5)
                return BadRequest("Можно загрузить не более 5 фото");

            var uploadedPhotos = new List<string>();
            
            // Создаем папку для фото книг
            var bookPhotosFolder = Path.Combine(_env.WebRootPath, "book-photos", id.ToString());
            if (!Directory.Exists(bookPhotosFolder))
                Directory.CreateDirectory(bookPhotosFolder);

            foreach (var photo in photos)
            {
                // Проверка размера (макс 5MB)
                if (photo.Length > 5 * 1024 * 1024)
                    return BadRequest("Файл слишком большой (макс. 5MB)");

                // Проверка типа
                var allowedTypes = new[] { "image/jpeg", "image/png", "image/webp" };
                if (!allowedTypes.Contains(photo.ContentType))
                    return BadRequest("Можно загружать только JPEG, PNG, WEBP");

                // Генерируем имя файла
                var fileName = $"{Guid.NewGuid()}{Path.GetExtension(photo.FileName)}";
                var filePath = Path.Combine(bookPhotosFolder, fileName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await photo.CopyToAsync(stream);
                }

                uploadedPhotos.Add($"/book-photos/{id}/{fileName}");
            }

            // Сохраняем пути к фото в JSON
            var existingPhotos = string.IsNullOrEmpty(book.Photos) 
                ? new List<string>() 
                : JsonSerializer.Deserialize<List<string>>(book.Photos) ?? new List<string>();
            
            existingPhotos.AddRange(uploadedPhotos);
            book.Photos = JsonSerializer.Serialize(existingPhotos);
            book.UpdatedAt = DateTime.UtcNow;
            
            await _context.SaveChangesAsync();

            return Ok(new { photos = uploadedPhotos });
        }

        // ✅ Обновить книгу
        [Authorize]
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateBook(int id, [FromBody] UpdateBookRequest request)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim == null || !int.TryParse(userIdClaim.Value, out int userId))
                return Unauthorized();

            var book = await _context.Books.FindAsync(id);
            if (book == null)
                return NotFound("Книга не найдена");

            if (book.SellerId != userId)
                return Forbid("Вы не можете редактировать эту книгу");

            // Обновляем поля
            if (!string.IsNullOrEmpty(request.Title)) book.Title = request.Title;
            if (!string.IsNullOrEmpty(request.Author)) book.Author = request.Author;
            if (request.Year.HasValue) book.Year = request.Year;
            if (!string.IsNullOrEmpty(request.Publisher)) book.Publisher = request.Publisher;
            if (request.Price.HasValue) book.Price = request.Price.Value;
            if (request.Quantity.HasValue) book.Quantity = request.Quantity.Value;
            if (!string.IsNullOrEmpty(request.BookType)) book.BookType = request.BookType;
            if (!string.IsNullOrEmpty(request.Category)) book.Category = request.Category;
            if (!string.IsNullOrEmpty(request.Language)) book.Language = request.Language;
            if (!string.IsNullOrEmpty(request.CoverType)) book.CoverType = request.CoverType;
            if (request.Pages.HasValue) book.Pages = request.Pages;
            if (!string.IsNullOrEmpty(request.Isbn)) book.Isbn = request.Isbn;
            if (!string.IsNullOrEmpty(request.Condition)) book.Condition = request.Condition;
            if (!string.IsNullOrEmpty(request.Description)) book.Description = request.Description;
            if (!string.IsNullOrEmpty(request.Status)) book.Status = request.Status;
            
            if (request.DeliveryOptions != null)
                book.DeliveryOptions = JsonSerializer.Serialize(request.DeliveryOptions);

            book.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            return Ok(new { message = "Книга обновлена" });
        }

        // ✅ Удалить книгу
        [Authorize]
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteBook(int id)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim == null || !int.TryParse(userIdClaim.Value, out int userId))
                return Unauthorized();

            var book = await _context.Books.FindAsync(id);
            if (book == null)
                return NotFound("Книга не найдена");

            if (book.SellerId != userId)
                return Forbid("Вы не можете удалить эту книгу");

            // Удаляем фото книги
            var bookPhotosFolder = Path.Combine(_env.WebRootPath, "book-photos", id.ToString());
            if (Directory.Exists(bookPhotosFolder))
                Directory.Delete(bookPhotosFolder, true);

            _context.Books.Remove(book);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Книга удалена" });
        }

        // ✅ Удалить конкретное фото книги
        [Authorize]
        [HttpDelete("{id}/photos")]
        public async Task<IActionResult> DeleteBookPhoto(int id, [FromBody] string photoUrl)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim == null || !int.TryParse(userIdClaim.Value, out int userId))
                return Unauthorized();

            var book = await _context.Books.FindAsync(id);
            if (book == null)
                return NotFound("Книга не найдена");

            if (book.SellerId != userId)
                return Forbid("Вы не можете редактировать эту книгу");

            var photos = string.IsNullOrEmpty(book.Photos) 
                ? new List<string>() 
                : JsonSerializer.Deserialize<List<string>>(book.Photos) ?? new List<string>();

            if (!photos.Contains(photoUrl))
                return NotFound("Фото не найдено");

            // Удаляем файл
            var fileName = Path.GetFileName(photoUrl);
            var filePath = Path.Combine(_env.WebRootPath, "book-photos", id.ToString(), fileName);
            if (System.IO.File.Exists(filePath))
                System.IO.File.Delete(filePath);

            photos.Remove(photoUrl);
            book.Photos = JsonSerializer.Serialize(photos);
            book.UpdatedAt = DateTime.UtcNow;
            
            await _context.SaveChangesAsync();

            return Ok(new { message = "Фото удалено" });
        }
    }
}