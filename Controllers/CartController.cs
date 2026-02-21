using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.Text.Json;
using UserService.Data;
using UserService.Models;

namespace UserService.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class CartController : ControllerBase
    {
        private readonly UserDbContext _context;
        
        public CartController(UserDbContext context)
        {
            _context = context;
        }

        // Получить корзину пользователя
        [HttpGet]
        public async Task<IActionResult> GetCart()
        {
            var userId = GetUserId();
            if (!userId.HasValue) return Unauthorized();
            
            var cartItems = await _context.CartItems
                .Where(ci => ci.UserId == userId.Value)
                .Include(ci => ci.Book)
                .ThenInclude(b => b.Seller)
                .ToListAsync();
                
            var response = new
            {
                Items = cartItems.Select(ci => new
                {
                    ci.Id,
                    BookId = ci.Book.Id,
                    Title = ci.Book.Title,
                    Author = ci.Book.Author,
                    Price = ci.Book.Price,
                    Quantity = ci.Quantity,
                    Photos = string.IsNullOrEmpty(ci.Book.Photos) ? 
                        new string[] { } : 
                        JsonSerializer.Deserialize<string[]>(ci.Book.Photos),
                    BookType = ci.Book.BookType,
                    Pages = ci.Book.Pages,
                    Seller = new
                    {
                        Id = ci.Book.Seller?.id,  // Исправлено: id с маленькой буквы
                        ci.Book.Seller?.Username,
                        FullName = ci.Book.Seller?.FullName,
                        CompanyName = ci.Book.Seller?.CompanyName,
                        Avatar = ci.Book.Seller?.Avatar != null ? $"/avatars/{ci.Book.Seller.Avatar}" : null
                    }
                }),
                TotalItems = cartItems.Sum(ci => ci.Quantity),
                TotalAmount = cartItems.Sum(ci => ci.Quantity * ci.Book.Price)
            };
            
            return Ok(response);
        }

        // Добавить книгу в корзину
        [HttpPost]
        public async Task<IActionResult> AddToCart([FromBody] AddToCartRequest request)
        {
            var userId = GetUserId();
            if (!userId.HasValue) return Unauthorized();
            
            // Проверяем, существует ли книга
            var book = await _context.Books.FindAsync(request.BookId);
            if (book == null)
                return NotFound("Книга не найдена");
                
            // Проверяем, есть ли уже эта книга в корзине
            var existingItem = await _context.CartItems
                .FirstOrDefaultAsync(ci => 
                    ci.UserId == userId.Value && 
                    ci.BookId == request.BookId);
            
            if (existingItem != null)
            {
                // Если есть, увеличиваем количество
                existingItem.Quantity += request.Quantity;
            }
            else
            {
                // Если нет, создаём новый элемент
                var newItem = new CartItem
                {
                    UserId = userId.Value,
                    BookId = request.BookId,
                    Quantity = request.Quantity
                };
                _context.CartItems.Add(newItem);
            }
            
            await _context.SaveChangesAsync();
            return await GetCart();
        }

        // Удалить книгу из корзины
        [HttpDelete("{id}")]
        public async Task<IActionResult> RemoveFromCart(int id)
        {
            var userId = GetUserId();
            if (!userId.HasValue) return Unauthorized();
            
            var cartItem = await _context.CartItems
                .FirstOrDefaultAsync(ci => 
                    ci.Id == id && 
                    ci.UserId == userId.Value);
            
            if (cartItem == null)
                return NotFound("Элемент корзины не найден");
                
            _context.CartItems.Remove(cartItem);
            await _context.SaveChangesAsync();
            
            return Ok(new { message = "Книга удалена из корзины" });
        }

        // Обновить количество
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateQuantity(int id, [FromBody] UpdateQuantityRequest request)
        {
            var userId = GetUserId();
            if (!userId.HasValue) return Unauthorized();
            
            var cartItem = await _context.CartItems
                .FirstOrDefaultAsync(ci => 
                    ci.Id == id && 
                    ci.UserId == userId.Value);
            
            if (cartItem == null)
                return NotFound("Элемент корзины не найден");
                
            if (request.Quantity < 1)
                return BadRequest("Количество должно быть больше 0");
                
            cartItem.Quantity = request.Quantity;
            await _context.SaveChangesAsync();
            
            return Ok(new { message = "Количество обновлено" });
        }

        // Вспомогательный метод для получения ID пользователя
        private int? GetUserId()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim == null || !int.TryParse(userIdClaim.Value, out int userId))
                return null;
            return userId;
        }
    }

    // DTO для запросов
    public class AddToCartRequest
    {
        public int BookId { get; set; }
        public int Quantity { get; set; } = 1;
    }

    public class UpdateQuantityRequest
    {
        public int Quantity { get; set; }
    }
}