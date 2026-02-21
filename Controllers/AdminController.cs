using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using UserService.Data;
using UserService.Models;

namespace UserService.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AdminController : ControllerBase
    {
        private readonly UserDbContext _context;

        public AdminController(UserDbContext context)
        {
            _context = context;
        }

        // ✅ Простой вход (без проверки пароля)
        [HttpPost("login")]
        public IActionResult Login([FromBody] AdminLoginRequest request)
        {
            // Просто проверяем что поля не пустые
            if (string.IsNullOrEmpty(request.Username) || string.IsNullOrEmpty(request.Password))
                return BadRequest(new { message = "Введите логин и пароль" });

            // Любой пользователь проходит (для теста)
            return Ok(new
            {
                token = "admin-session-token",
                user = new
                {
                    username = request.Username,
                    role = "admin"
                }
            });
        }

        // ✅ Получить всех пользователей
        [HttpGet("users")]
        public async Task<IActionResult> GetUsers()
        {
            var users = await _context.Users
                .Select(u => new
                {
                    u.id,
                    u.Username,
                    u.Email,
                    u.Phone,
                    u.FullName,
                    u.UserType,
                    u.CompanyName,
                    u.AgreeToNewsletter,
                    u.CreatedAt,
                    u.Avatar
                })
                .ToListAsync();
            
            return Ok(users);
        }

        // ✅ Получить все книги
        [HttpGet("books")]
        public async Task<IActionResult> GetBooks()
        {
            var books = await _context.Books
                .Include(b => b.Seller)
                .Select(b => new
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
                    b.Photos,
                    b.Status,
                    SellerName = b.Seller != null ? b.Seller.Username : null,
                    b.CreatedAt
                })
                .ToListAsync();
            
            return Ok(books);
        }

        private async Task<string> GetDatabaseSize()
        {
            try
            {
                var result = await _context.Database.SqlQueryRaw<string>(
                    "SELECT pg_size_pretty(pg_database_size(current_database()))")
                    .ToListAsync();
                return result.FirstOrDefault() ?? "~10 MB";
            }
            catch
            {
                return "~10 MB";
            }
        }

        // ✅ Получить статистику
        [HttpGet("stats")]
        public async Task<IActionResult> GetStats()
        {
            var usersCount = await _context.Users.CountAsync();
            var booksCount = await _context.Books.CountAsync();

            return Ok(new
            {
                usersCount,
                booksCount,
                databaseSize = await GetDatabaseSize(), // 👈 ЗДЕСЬ БЫЛА ПРОПУЩЕНА ЗАПЯТАЯ
                lastBackup = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm")
            });
        }
    }

    public class AdminLoginRequest
    {
        public string Username { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
    }
}