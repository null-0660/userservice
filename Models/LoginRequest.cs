namespace UserService.Models
{
    public class LoginRequest
    {
        public string Identifier { get; set; } = null!; // может быть username, email или телефон
        public string Password { get; set; } = null!;
    }
}