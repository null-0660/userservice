using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace UserService.Models
{
    public class Book
    {
        [Key]
        public int Id { get; set; }
        
        [Required]
        public string Title { get; set; } = string.Empty;
        
        [Required]
        public string Author { get; set; } = string.Empty;
        
        public int? Year { get; set; }
        public string? Publisher { get; set; }
        
        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal Price { get; set; }
        
        [Required]
        public int Quantity { get; set; }
        
        [Required]
        public string BookType { get; set; } = "regular";
        
        [Required]
        public string Category { get; set; } = string.Empty;
        
        public string? Language { get; set; }
        public string? CoverType { get; set; }
        public int? Pages { get; set; }
        public string? Isbn { get; set; }
        
        [Required]
        public string Condition { get; set; } = "new";
        
        public string? Description { get; set; }
        
        // Храним фото как JSON строку
        public string? Photos { get; set; } // JSON array
        
        // Храним опции доставки как JSON
        public string DeliveryOptions { get; set; } = "{}";
        
        [Required]
        public string Status { get; set; } = "available";
        
        [Required]
        public int SellerId { get; set; }
        
        [ForeignKey("SellerId")]
        public User? Seller { get; set; }
        
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedAt { get; set; }
    }

    // Для создания книги
    public class CreateBookRequest
    {
        [Required]
        public string Title { get; set; } = null!;
        
        [Required]
        public string Author { get; set; } = null!;
        
        public int? Year { get; set; }
        public string? Publisher { get; set; }
        
        [Required]
        public decimal Price { get; set; }
        
        [Required]
        public int Quantity { get; set; }
        
        [Required]
        public string BookType { get; set; } = "regular";
        
        [Required]
        public string Category { get; set; } = null!;
        
        public string? Language { get; set; }
        public string? CoverType { get; set; }
        public int? Pages { get; set; }
        public string? Isbn { get; set; }
        
        [Required]
        public string Condition { get; set; } = "new";
        
        public string? Description { get; set; }
        public DeliveryOptionsDto? DeliveryOptions { get; set; }
    }

    // Для обновления книги
    public class UpdateBookRequest
    {
        public string? Title { get; set; }
        public string? Author { get; set; }
        public int? Year { get; set; }
        public string? Publisher { get; set; }
        public decimal? Price { get; set; }
        public int? Quantity { get; set; }
        public string? BookType { get; set; }
        public string? Category { get; set; }
        public string? Language { get; set; }
        public string? CoverType { get; set; }
        public int? Pages { get; set; }
        public string? Isbn { get; set; }
        public string? Condition { get; set; }
        public string? Description { get; set; }
        public string? Status { get; set; }
        public DeliveryOptionsDto? DeliveryOptions { get; set; }
    }

    public class DeliveryOptionsDto
    {
        public bool Pickup { get; set; }
        public bool Courier { get; set; }
        public bool Mail { get; set; }
    }

    // Для возврата книги клиенту
    public class BookResponse
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Author { get; set; } = string.Empty;
        public int? Year { get; set; }
        public string? Publisher { get; set; }
        public decimal Price { get; set; }
        public int Quantity { get; set; }
        public string BookType { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public string? Language { get; set; }
        public string? CoverType { get; set; }
        public int? Pages { get; set; }
        public string? Isbn { get; set; }
        public string Condition { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string[]? Photos { get; set; }
        public DeliveryOptionsDto? DeliveryOptions { get; set; }
        public string Status { get; set; } = string.Empty;
        public SellerInfoDto? Seller { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class SellerInfoDto
    {
        public int Id { get; set; }
        public string Username { get; set; } = string.Empty;
        public string? FullName { get; set; }
        public string? CompanyName { get; set; }
        public string? Avatar { get; set; }
    }
}