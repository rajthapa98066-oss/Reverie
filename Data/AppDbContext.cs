using Microsoft.EntityFrameworkCore;
using Reverie.Models;

namespace Reverie.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<User> Users { get; set; }
        public DbSet<JournalEntry> JournalEntries { get; set; }
        public DbSet<Mood> Moods { get; set; }
        public DbSet<EntryMood> EntryMoods { get; set; }
        public DbSet<Tag> Tags { get; set; }
        public DbSet<EntryTag> EntryTags { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Composite Keys
            modelBuilder.Entity<EntryMood>()
                .HasKey(em => new { em.JournalEntryId, em.MoodId, em.Type });
            
            modelBuilder.Entity<EntryTag>()
                .HasKey(et => new { et.JournalEntryId, et.TagId });

            // Unique Constraints
            modelBuilder.Entity<User>()
                .HasIndex(u => u.Username)
                .IsUnique();
            
            modelBuilder.Entity<Tag>()
                .HasIndex(t => t.Name)
                .IsUnique();

            // One Entry Per Day Per User
            modelBuilder.Entity<JournalEntry>()
                .HasIndex(e => new { e.UserId, e.EntryDate })
                .IsUnique();

            // Seed Data
            modelBuilder.Entity<Mood>().HasData(
                new Mood { Id = 1, Name = "Happy", Category = MoodCategory.Positive, IsActive = true },
                new Mood { Id = 2, Name = "Excited", Category = MoodCategory.Positive, IsActive = true },
                new Mood { Id = 3, Name = "Relaxed", Category = MoodCategory.Positive, IsActive = true },
                new Mood { Id = 4, Name = "Calm", Category = MoodCategory.Neutral, IsActive = true },
                new Mood { Id = 5, Name = "Thoughtful", Category = MoodCategory.Neutral, IsActive = true },
                new Mood { Id = 6, Name = "Sad", Category = MoodCategory.Negative, IsActive = true },
                new Mood { Id = 7, Name = "Angry", Category = MoodCategory.Negative, IsActive = true },
                new Mood { Id = 8, Name = "Stressed", Category = MoodCategory.Negative, IsActive = true },
                new Mood { Id = 9, Name = "Energetic", Category = MoodCategory.Positive, IsActive = true }
            );

            modelBuilder.Entity<Tag>().HasData(
                new Tag { Id = 1, Name = "Work", IsBuiltIn = true },
                new Tag { Id = 2, Name = "Family", IsBuiltIn = true },
                new Tag { Id = 3, Name = "Health", IsBuiltIn = true },
                new Tag { Id = 4, Name = "Travel", IsBuiltIn = true },
                new Tag { Id = 5, Name = "Learning", IsBuiltIn = true },
                new Tag { Id = 6, Name = "Hobbies", IsBuiltIn = true }
            );
        }
    }
}
