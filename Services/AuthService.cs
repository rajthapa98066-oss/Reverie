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

        public async Task<bool> LoginAsync(string pin)
        {
            var user = await _context.Users.FirstOrDefaultAsync();
            
            // Auto Register if no user exists
            if (user == null)
            {
                 user = await RegisterAsync("Admin", pin);
            }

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

        public async Task<bool> ChangePinAsync(string oldPin, string newPin)
        {
            if (CurrentUser == null) return false;

            using var hmacOld = new HMACSHA512(Convert.FromBase64String(CurrentUser.PasswordSalt));
            var oldHash = Convert.ToBase64String(hmacOld.ComputeHash(Encoding.UTF8.GetBytes(oldPin)));

            if (oldHash != CurrentUser.PasswordHash) return false;

            using var hmacNew = new HMACSHA512();
            CurrentUser.PasswordHash = Convert.ToBase64String(hmacNew.ComputeHash(Encoding.UTF8.GetBytes(newPin)));
            CurrentUser.PasswordSalt = Convert.ToBase64String(hmacNew.Key);

            _context.Users.Update(CurrentUser);
            await _context.SaveChangesAsync();
            return true;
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
