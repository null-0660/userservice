namespace UserService.Models
{
    public class User
    {
        public int id { get; set; }
        public string Username { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string? Phone { get; set; }
        public string? FullName { get; set; }
        public string? UserType { get; set; }
        public string? CompanyName { get; set; }
        public string PasswordHash { get; set; } = string.Empty;
        public bool AgreeToNewsletter { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public string? Avatar { get; set; }  
        public bool IsAdmin { get; set; } = false;
    }
}