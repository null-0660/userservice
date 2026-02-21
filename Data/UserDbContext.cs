using Microsoft.EntityFrameworkCore;
using UserService.Models;

namespace UserService.Data
{
    public class UserDbContext : DbContext
    {
        public UserDbContext(DbContextOptions<UserDbContext> options) : base(options) { }
        
        public DbSet<User> Users { get; set; }
        public DbSet<Book> Books { get; set; }  
        public DbSet<CartItem> CartItems { get; set; }
    }
}