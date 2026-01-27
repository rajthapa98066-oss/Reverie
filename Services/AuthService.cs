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
        public bool IsEntriesLocked { get; private set; } = true;
        public User? CurrentUser { get; private set; }
        public event Action? OnAuthStateChanged;

        public AuthService(AppDbContext context)
        {
            _context = context;
        }
        
        public async Task InitializeAsync()
        {
            try 
            {
                var userIdStr = await SecureStorage.GetAsync("auth_user_id");
                if (!string.IsNullOrEmpty(userIdStr) && int.TryParse(userIdStr, out int userId))
                {
                    // Existing session found, load user but keep entries locked if restart?
                    // User wants "lock entries", implying app opens.
                    // Let's just load the user "Yogesh" directly.
                    // Wait, if we use SecureStorage, we persist "Logged In" state.
                    // If we want to ALWAYS lock entries on restart, 
                    // we should Authenticate the user (set CurrentUser) but set IsEntriesLocked = true.
                    
                    var user = await _context.Users.FindAsync(userId);
                    if (user != null)
                    {
                         // Renaming logic handled previously
                         if (user.Username == "Admin")
                         {
                            user.Username = "Yogesh";
                            _context.Users.Update(user);
                            await _context.SaveChangesAsync();
                         }
                         
                         CurrentUser = user;
                         NotifyStateChanged();
                    }
                }
                else 
                {
                    // No user stored? Try to find "Yogesh" or "Admin" and auto-login?
                    // Or require first-time setup?
                    // "If this is your first time..." logic in Login.razor.
                    // We can check if ANY user exists.
                    var user = await _context.Users.FirstOrDefaultAsync();
                    if (user != null)
                    {
                         CurrentUser = user;
                         NotifyStateChanged();
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Auth Init Failed: {ex.Message}");
            }
        }

        public async Task<bool> UnlockEntriesAsync(string pin)
        {
             if (CurrentUser == null)
             {
                 // Should create user if none?
                 // Fallback to Register?
                 var user = await _context.Users.FirstOrDefaultAsync();
                 if (user == null)
                 {
                     user = await RegisterAsync("Yogesh", pin);
                     CurrentUser = user;
                     await SecureStorage.SetAsync("auth_user_id", user.Id.ToString());
                 }
                 else
                 {
                     CurrentUser = user;
                 }
             }

             using var hmac = new HMACSHA512(Convert.FromBase64String(CurrentUser.PasswordSalt));
             var computedHash = Convert.ToBase64String(hmac.ComputeHash(Encoding.UTF8.GetBytes(pin)));
            
             if (computedHash == CurrentUser.PasswordHash)
             {
                 IsEntriesLocked = false;
                 NotifyStateChanged();
                 return true;
             }
             return false;
        }

        public void LockEntries()
        {
            IsEntriesLocked = true;
            NotifyStateChanged();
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

        public async Task<bool> SetSecurityQuestionAsync(string question, string answer)
        {
            if (CurrentUser == null) return false;

            using var hmac = new HMACSHA512();
            CurrentUser.SecurityQuestion = question;
            CurrentUser.SecurityAnswerHash = Convert.ToBase64String(hmac.ComputeHash(Encoding.UTF8.GetBytes(answer.ToLower().Trim())));
            CurrentUser.SecurityAnswerSalt = Convert.ToBase64String(hmac.Key);

            _context.Users.Update(CurrentUser);
            await _context.SaveChangesAsync();
            return true;
        }

        public Task<bool> ValidateSecurityAnswerAsync(string answer)
        {
            if (CurrentUser == null || string.IsNullOrEmpty(CurrentUser.SecurityAnswerHash) || string.IsNullOrEmpty(CurrentUser.SecurityAnswerSalt))
                return Task.FromResult(false);

            using var hmac = new HMACSHA512(Convert.FromBase64String(CurrentUser.SecurityAnswerSalt));
            var computedHash = Convert.ToBase64String(hmac.ComputeHash(Encoding.UTF8.GetBytes(answer.ToLower().Trim())));

            return Task.FromResult(computedHash == CurrentUser.SecurityAnswerHash);
        }

        public async Task<bool> ResetPinWithSecurityAnswerAsync(string answer, string newPin)
        {
            if (!await ValidateSecurityAnswerAsync(answer)) return false;

            using var hmacNew = new HMACSHA512();
            CurrentUser!.PasswordHash = Convert.ToBase64String(hmacNew.ComputeHash(Encoding.UTF8.GetBytes(newPin)));
            CurrentUser.PasswordSalt = Convert.ToBase64String(hmacNew.Key);

            _context.Users.Update(CurrentUser);
            await _context.SaveChangesAsync();
            return true;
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
