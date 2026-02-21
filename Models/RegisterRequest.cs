namespace UserService.Models
{
    public class RegisterRequest
    {
        public string Username { get; set; } = null!;
        public string Email { get; set; } = null!;
        public string? Phone { get; set; }
        public string? FullName { get; set; }
        public string? UserType { get; set; }
        public string? CompanyName { get; set; }
        public string Password { get; set; } = null!;
        public bool AgreeToNewsletter { get; set; }
    }
}