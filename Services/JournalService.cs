using Microsoft.EntityFrameworkCore;
using Reverie.Data;
using Reverie.Models;
using Reverie.ViewModels;

namespace Reverie.Services
{
    public class JournalService : IJournalService
    {
        private readonly AppDbContext _context;

        public JournalService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<List<JournalEntry>> GetEntriesAsync(int userId)
        {
            return await _context.JournalEntries
                .Where(e => e.UserId == userId)
                .Include(e => e.Moods).ThenInclude(m => m.Mood)
                .Include(e => e.Tags).ThenInclude(t => t.Tag)
                .OrderByDescending(e => e.EntryDate)
                .ToListAsync();
        }

        public async Task<JournalEntry?> GetEntryAsync(int id, int userId)
        {
            return await _context.JournalEntries
                .Include(e => e.Moods)
                .Include(e => e.Tags)
                .FirstOrDefaultAsync(e => e.Id == id && e.UserId == userId);
        }

        public async Task<JournalEntry> CreateEntryAsync(JournalEntry entry, int moodIdPrimary, int[] moodIdSecondary, int[] tagIds, int userId)
        {
            entry.UserId = userId;
            entry.EntryDate = DateOnly.FromDateTime(DateTime.Now);
            entry.CreatedAt = DateTime.UtcNow;
            entry.UpdatedAt = DateTime.UtcNow;
            entry.WordCount = CountWords(entry.ContentMarkdown);

            _context.JournalEntries.Add(entry);
            await _context.SaveChangesAsync();

            // Moods
            _context.EntryMoods.Add(new EntryMood { JournalEntryId = entry.Id, MoodId = moodIdPrimary, Type = MoodType.Primary });
            foreach (var mId in moodIdSecondary)
            {
                _context.EntryMoods.Add(new EntryMood { JournalEntryId = entry.Id, MoodId = mId, Type = MoodType.Secondary });
            }

            // Tags
            foreach (var tId in tagIds)
            {
                _context.EntryTags.Add(new EntryTag { JournalEntryId = entry.Id, TagId = tId });
            }

            await _context.SaveChangesAsync();
            return entry;
        }

        public async Task<JournalEntry> UpdateEntryAsync(JournalEntry entry, int moodIdPrimary, int[] moodIdSecondary, int[] tagIds, int userId)
        {
            var dbEntry = await _context.JournalEntries
                .Include(e => e.Moods)
                .Include(e => e.Tags)
                .FirstOrDefaultAsync(e => e.Id == entry.Id && e.UserId == userId);
                
            if (dbEntry == null) throw new Exception("Entry not found");

            dbEntry.Title = entry.Title;
            dbEntry.ContentMarkdown = entry.ContentMarkdown;
            dbEntry.UpdatedAt = DateTime.UtcNow;
            dbEntry.WordCount = CountWords(entry.ContentMarkdown);

            // Clear existing to avoid composite key conflicts during update
            _context.EntryMoods.RemoveRange(dbEntry.Moods);
            _context.EntryTags.RemoveRange(dbEntry.Tags);
            await _context.SaveChangesAsync();

            // Re-add Moods
            dbEntry.Moods.Add(new EntryMood { JournalEntryId = dbEntry.Id, MoodId = moodIdPrimary, Type = MoodType.Primary });
            foreach (var mId in moodIdSecondary)
            {
                dbEntry.Moods.Add(new EntryMood { JournalEntryId = dbEntry.Id, MoodId = mId, Type = MoodType.Secondary });
            }

            // Re-add Tags
            foreach (var tId in tagIds)
            {
                dbEntry.Tags.Add(new EntryTag { JournalEntryId = dbEntry.Id, TagId = tId });
            }

            await _context.SaveChangesAsync();
            return dbEntry;
        }

        public async Task DeleteEntryAsync(int id, int userId)
        {
            var entry = await _context.JournalEntries.FirstOrDefaultAsync(e => e.Id == id && e.UserId == userId);
            if (entry != null)
            {
                _context.JournalEntries.Remove(entry);
                await _context.SaveChangesAsync();
            }
        }

        public async Task<List<Mood>> GetMoodsAsync() => await _context.Moods.ToListAsync();
        public async Task<List<Tag>> GetTagsAsync() => await _context.Tags.ToListAsync();
        
        public async Task<bool> HasEntryForTodayAsync(int userId)
        {
             var today = DateOnly.FromDateTime(DateTime.Now);
             return await _context.JournalEntries.AnyAsync(e => e.UserId == userId && e.EntryDate == today);
        }

        public async Task<JournalEntry?> GetEntryForTodayAsync(int userId)
        {
             var today = DateOnly.FromDateTime(DateTime.Now);
             return await _context.JournalEntries
                .Include(e => e.Moods)
                .Include(e => e.Tags)
                .FirstOrDefaultAsync(e => e.UserId == userId && e.EntryDate == today);
        }

        private int CountWords(string? content)
        {
             return string.IsNullOrWhiteSpace(content) 
                ? 0 
                : content.Split(new[] { ' ', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries).Length;
        }

        // Stats Logic from DashboardController
        public async Task<DashboardViewModel> GetDashboardStatsAsync(int userId)
        {
            var entries = await _context.JournalEntries
                .Where(e => e.UserId == userId)
                .Include(e => e.Moods).ThenInclude(m => m.Mood)
                .Include(e => e.Tags).ThenInclude(t => t.Tag)
                .ToListAsync();

            var vm = new DashboardViewModel
            {
                TotalEntries = entries.Count,
                TotalWords = entries.Sum(e => e.WordCount),
                ActiveDays = entries.Count,
                RecentEntries = entries.OrderByDescending(e => e.EntryDate).Take(3).ToList(),
                WordCounts = entries.OrderBy(e => e.EntryDate).Select(e => e.WordCount).ToList()
            };

            // Streak Logic (Simplified)
            int streak = 0;
            var orderedDates = entries.Select(e => e.EntryDate).OrderByDescending(d => d).Distinct().ToList();
            var checkDate = DateOnly.FromDateTime(DateTime.Now);
            
            if (orderedDates.Any() && (orderedDates[0] == checkDate || orderedDates[0] == checkDate.AddDays(-1)))
            {
               var current = orderedDates[0] == checkDate ? checkDate : checkDate.AddDays(-1);
               foreach (var date in orderedDates)
               {
                   if (date == current) { streak++; current = current.AddDays(-1); }
                   else break;
               }
            }
            vm.CurrentStreak = streak;

             // Mood Distribution
            var allMoods = entries.SelectMany(e => e.Moods).Select(em => em.Mood?.Name).Where(n => n != null).ToList();
            if (allMoods.Any())
            {
                vm.MoodDistribution = allMoods.GroupBy(m => m!).ToDictionary(g => g.Key, g => g.Count());
            }

            return vm;
        }
    }
}
