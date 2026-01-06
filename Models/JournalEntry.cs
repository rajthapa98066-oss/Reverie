using System.ComponentModel.DataAnnotations;

namespace Reverie.Models
{
    public class JournalEntry
    {
        public int Id { get; set; }
        
        public int UserId { get; set; }
        public User? User { get; set; }
        
        public DateOnly EntryDate { get; set; }
        
        public string Title { get; set; } = string.Empty;
        
        public string ContentMarkdown { get; set; } = string.Empty;
        
        public int WordCount { get; set; }
        
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
        
        public ICollection<EntryMood> Moods { get; set; } = new List<EntryMood>();
        public ICollection<EntryTag> Tags { get; set; } = new List<EntryTag>();
        
        public string Category { get; set; } = string.Empty;
    }
}
