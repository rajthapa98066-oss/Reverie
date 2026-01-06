using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Reverie.Data;
using Reverie.Models;

namespace Reverie.Services
{
    public class AuthService
    {
        private readonly AppDbContext _context;
        public User? CurrentUser { get; private set; }

        public event Action? OnAuthStateChanged;

        public AuthService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<bool> LoginAsync(string username, string pin)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Username == username);
            
            // Auto Register
            if (user == null && !await _context.Users.AnyAsync())
            {
                 user = await RegisterAsync(username, pin);
            }

            if (user == null) return false;

             using var hmac = new HMACSHA512(Convert.FromBase64String(user.PasswordSalt));
             var computedHash = Convert.ToBase64String(hmac.ComputeHash(Encoding.UTF8.GetBytes(pin)));
             
             if (computedHash == user.PasswordHash)
             {
                 CurrentUser = user;
                 NotifyStateChanged();
                 return true;
             }
             return false;
        }

        public void Logout()
        {
            CurrentUser = null;
            NotifyStateChanged();
        }

        private async Task<User> RegisterAsync(string username, string pin)
        {
            using var hmac = new HMACSHA512();
            var user = new User
            {
                Username = username,
                PasswordHash = Convert.ToBase64String(hmac.ComputeHash(Encoding.UTF8.GetBytes(pin))),
                PasswordSalt = Convert.ToBase64String(hmac.Key),
                CreatedAt = DateTime.UtcNow
            };
            _context.Users.Add(user);
            await _context.SaveChangesAsync();
            return user;
        }

        private void NotifyStateChanged() => OnAuthStateChanged?.Invoke();
    }
}
