using System.ComponentModel.DataAnnotations;

namespace Reverie.Models
{
    public class Tag
    {
        public int Id { get; set; }
        
        [Required]
        public string Name { get; set; } = string.Empty;
        
        public bool IsBuiltIn { get; set; }
    }

    public class EntryTag
    {
        public int JournalEntryId { get; set; }
        public JournalEntry? JournalEntry { get; set; }
        
        public int TagId { get; set; }
        public Tag? Tag { get; set; }
    }
}
