using System.ComponentModel.DataAnnotations;

namespace Reverie.Models
{
    public enum MoodCategory
    {
        Positive,
        Neutral,
        Negative
    }

    public class Mood
    {
        public int Id { get; set; }
        
        [Required]
        public string Name { get; set; } = string.Empty;
        
        public MoodCategory Category { get; set; }
        public bool IsActive { get; set; } = true;
    }

    public enum MoodType
    {
        Primary,
        Secondary
    }

    public class EntryMood
    {
        public int JournalEntryId { get; set; }
        public JournalEntry? JournalEntry { get; set; }
        
        public int MoodId { get; set; }
        public Mood? Mood { get; set; }
        
        public MoodType Type { get; set; }
    }
}
