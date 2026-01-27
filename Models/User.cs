using System.ComponentModel.DataAnnotations;

namespace Reverie.Models
{
    public class User
    {
        public int Id { get; set; }
        
        [Required]
        public string Username { get; set; } = string.Empty;
        
        public string PasswordHash { get; set; } = string.Empty;
        public string PasswordSalt { get; set; } = string.Empty;
        
        public string? SecurityQuestion { get; set; }
        public string? SecurityAnswerHash { get; set; }
        public string? SecurityAnswerSalt { get; set; }
        
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
