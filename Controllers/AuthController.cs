using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using UserService.Data;
using UserService.Models;

namespace UserService.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly UserDbContext _context;
        private readonly IConfiguration _config;

        public AuthController(UserDbContext context, IConfiguration config)
        {
            _context = context;
            _config = config;
        }

        // ✅ Регистрация
        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RegisterRequest request)
        {
            // Проверяем, существует ли пользователь с таким username или email
            if (await _context.Users.AnyAsync(u => u.Username == request.Username))
                return BadRequest("Пользователь с таким именем уже существует");
            
            if (await _context.Users.AnyAsync(u => u.Email == request.Email))
                return BadRequest("Пользователь с таким email уже существует");

            if (!string.IsNullOrEmpty(request.Phone) && 
                await _context.Users.AnyAsync(u => u.Phone == request.Phone))
                return BadRequest("Пользователь с таким телефоном уже существует");

            var passwordHash = BCrypt.Net.BCrypt.HashPassword(request.Password);

            var user = new User
            {
                Username = request.Username,
                Email = request.Email,
                Phone = request.Phone,
                FullName = request.FullName,
                UserType = request.UserType ?? "buyer",
                CompanyName = request.CompanyName,
                PasswordHash = passwordHash,
                AgreeToNewsletter = request.AgreeToNewsletter
            };

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Регистрация прошла успешно" });
        }

        // ✅ Вход и получение токена
        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginRequest request)
        {
            // Ищем пользователя по username, email или телефону
            var user = await _context.Users.FirstOrDefaultAsync(u => 
                u.Username == request.Identifier || 
                u.Email == request.Identifier || 
                u.Phone == request.Identifier);

            if (user == null)
                return Unauthorized("Неверный логин или пароль");

            if (!BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
                return Unauthorized("Неверный логин или пароль");

            var token = GenerateJwtToken(user);

            return Ok(new
            {
                token,
                user = new { 
                    user.id, 
                    user.Username, 
                    user.Email,
                    user.Phone,
                    user.FullName,
                    user.UserType,
                    user.CompanyName
                }
            });
        }

        [Authorize]
[HttpPost("avatar")]
public async Task<IActionResult> UploadAvatar(IFormFile avatar)
{
    // Получаем ID пользователя из токена
    var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
    if (userIdClaim == null || !int.TryParse(userIdClaim.Value, out int userId))
        return Unauthorized();

    var user = await _context.Users.FindAsync(userId);
    if (user == null)
        return NotFound("Пользователь не найден");

    if (avatar == null || avatar.Length == 0)
        return BadRequest("Файл не выбран");

    // Проверяем размер (макс 5MB)
    if (avatar.Length > 5 * 1024 * 1024)
        return BadRequest("Файл слишком большой (макс. 5MB)");

    // Проверяем тип файла
    var allowedTypes = new[] { "image/jpeg", "image/png", "image/gif", "image/webp" };
    if (!allowedTypes.Contains(avatar.ContentType))
        return BadRequest("Можно загружать только изображения (JPEG, PNG, GIF, WEBP)");

    // Создаем папку для аватарок, если её нет
    var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "avatars");
    if (!Directory.Exists(uploadsFolder))
        Directory.CreateDirectory(uploadsFolder);

    // Генерируем уникальное имя файла
    var fileName = $"{userId}_{DateTime.Now.Ticks}{Path.GetExtension(avatar.FileName)}";
    var filePath = Path.Combine(uploadsFolder, fileName);

    // Сохраняем файл
    using (var stream = new FileStream(filePath, FileMode.Create))
    {
        await avatar.CopyToAsync(stream);
    }

    // Формируем URL аватара
    var avatarUrl = $"/avatars/{fileName}";
    
    // Сохраняем URL в базу данных
    user.Avatar = avatarUrl;
    await _context.SaveChangesAsync();

    return Ok(new { avatarUrl });
}

        // ✅ Получение профиля пользователя (нужен токен)
        [Authorize]
        [HttpGet("profile")]
        public async Task<IActionResult> GetProfile()
        {
            // Получаем ID пользователя из токена
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim == null)
                return Unauthorized("Пользователь не авторизован");

            if (!int.TryParse(userIdClaim.Value, out int userId))
                return Unauthorized("Некорректный идентификатор пользователя");

            // Ищем пользователя в базе
            var user = await _context.Users.FindAsync(userId);
            if (user == null)
                return NotFound("Пользователь не найден");

            // Возвращаем данные пользователя
            return Ok(new
            {
                user.id,
                user.Username,
                user.Email,
                user.Phone,
                user.FullName,
                user.UserType,
                user.CompanyName,
                user.AgreeToNewsletter,
                user.CreatedAt,
                user.Avatar
            });
        }

        // ✅ Обновление профиля пользователя
        [Authorize]
        [HttpPut("profile")]
        public async Task<IActionResult> UpdateProfile([FromBody] UpdateProfileRequest request)
        {
            // Получаем ID пользователя из токена
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim == null)
                return Unauthorized("Пользователь не авторизован");

            if (!int.TryParse(userIdClaim.Value, out int userId))
                return Unauthorized("Некорректный идентификатор пользователя");

            // Ищем пользователя в базе
            var user = await _context.Users.FindAsync(userId);
            if (user == null)
                return NotFound("Пользователь не найден");

            // Обновляем поля (только те, что пришли)
            if (!string.IsNullOrEmpty(request.FullName))
                user.FullName = request.FullName;
            
            if (!string.IsNullOrEmpty(request.Phone))
                user.Phone = request.Phone;
            
            if (!string.IsNullOrEmpty(request.Email))
                user.Email = request.Email;
            
            if (!string.IsNullOrEmpty(request.CompanyName))
                user.CompanyName = request.CompanyName;

            await _context.SaveChangesAsync();

            return Ok(new
            {
                user.id,
                user.Username,
                user.Email,
                user.Phone,
                user.FullName,
                user.UserType,
                user.CompanyName,
                user.AgreeToNewsletter,
                user.CreatedAt
            });
        }

        // ✅ Генерация JWT-токена
        private string GenerateJwtToken(User user)
        {
            var jwtSettings = _config.GetSection("Jwt");

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.id.ToString()),
                new Claim(ClaimTypes.Name, user.Username),
                new Claim(ClaimTypes.Email, user.Email)
            };

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings["Key"]!));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
                issuer: jwtSettings["Issuer"],
                audience: jwtSettings["Audience"],
                claims: claims,
                expires: DateTime.UtcNow.AddHours(2),
                signingCredentials: creds
            );

            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }
}