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

        public async Task<PagedResult<JournalEntry>> GetEntriesAsync(int userId, int page, int pageSize, string? search = null, DateOnly? from = null, DateOnly? to = null, int? moodId = null, int? tagId = null)
        {
            var query = _context.JournalEntries
                .Where(e => e.UserId == userId)
                .Include(e => e.Moods).ThenInclude(m => m.Mood)
                .Include(e => e.Tags).ThenInclude(t => t.Tag)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = search.ToLower();
                query = query.Where(e => e.Title.ToLower().Contains(s) || e.ContentMarkdown.ToLower().Contains(s));
            }

            if (from.HasValue) query = query.Where(e => e.EntryDate >= from.Value);
            if (to.HasValue) query = query.Where(e => e.EntryDate <= to.Value);

            if (moodId.HasValue)
            {
                query = query.Where(e => e.Moods.Any(m => m.MoodId == moodId.Value));
            }

            if (tagId.HasValue)
            {
                query = query.Where(e => e.Tags.Any(t => t.TagId == tagId.Value));
            }

            var total = await query.CountAsync();
            var items = await query
                .OrderByDescending(e => e.EntryDate)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return new PagedResult<JournalEntry>
            {
                Items = items,
                TotalCount = total,
                PageNumber = page,
                PageSize = pageSize
            };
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

        public async Task<Tag> AddTagAsync(string name)
        {
            var tag = new Tag { Name = name, IsBuiltIn = false };
            _context.Tags.Add(tag);
            await _context.SaveChangesAsync();
            return tag;
        }
        
        public async Task<List<JournalEntry>> GetEntriesForMonthAsync(int userId, int year, int month)
        {
            return await _context.JournalEntries
                .Where(e => e.UserId == userId && e.EntryDate.Year == year && e.EntryDate.Month == month)
                .Select(e => new JournalEntry { Id = e.Id, EntryDate = e.EntryDate }) // Minimal select for calendar
                .ToListAsync();
        }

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
             if (string.IsNullOrWhiteSpace(content)) return 0;
             // Simple strip tags
             var plainText = System.Text.RegularExpressions.Regex.Replace(content, "<.*?>", string.Empty);
             return plainText.Split(new[] { ' ', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries).Length;
        }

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

            // Streaks
            var orderedDates = entries.Select(e => e.EntryDate).OrderByDescending(d => d).Distinct().ToList();
            var checkDate = DateOnly.FromDateTime(DateTime.Now);
            
            // Current Streak
            int currentStreak = 0;
            if (orderedDates.Any() && (orderedDates[0] == checkDate || orderedDates[0] == checkDate.AddDays(-1)))
            {
               var current = orderedDates[0] == checkDate ? checkDate : checkDate.AddDays(-1);
               foreach (var date in orderedDates)
               {
                   if (date == current) { currentStreak++; current = current.AddDays(-1); }
                   else break;
               }
            }
            vm.CurrentStreak = currentStreak;

            // Longest Streak
            int longestStreak = 0;
            int tempStreak = 0;
            if (orderedDates.Any())
            {
                // orderedDates is Descending. 
                // Let's iterate ascending for easier mental model, or just track gaps.
                var DatesAsc = orderedDates.OrderBy(d => d).ToList();
                for (int i = 0; i < DatesAsc.Count; i++)
                {
                    if (i == 0) { tempStreak = 1; }
                    else
                    {
                        if (DatesAsc[i] == DatesAsc[i-1].AddDays(1)) { tempStreak++; }
                        else { tempStreak = 1; }
                    }
                    if (tempStreak > longestStreak) longestStreak = tempStreak;
                }
            }
            vm.LongestStreak = longestStreak;

            // Missed Days
            if (orderedDates.Any())
            {
                var firstDate = orderedDates.Last(); // oldest
                var totalDays = (int)(checkDate.ToDateTime(TimeOnly.MinValue) - firstDate.ToDateTime(TimeOnly.MinValue)).TotalDays + 1;
                // If today has no entry, it counts as missed? "Missed days (within date range)".
                // Usually missed days = (Total potential days) - (Active days).
                // Let's assume range start from First Entry.
                vm.MissedDaysCount = totalDays - entries.Count; 
                // Note: entries.Count assumes 1 per day. If multiple per day allowed (not in this app), used Distinct count.
                if (vm.MissedDaysCount < 0) vm.MissedDaysCount = 0; 
            }

             // Mood Distribution
            var allMoods = entries.SelectMany(e => e.Moods).Select(em => em.Mood?.Name).Where(n => n != null).ToList();
            if (allMoods.Any())
            {
                vm.MoodDistribution = allMoods.GroupBy(m => m!).ToDictionary(g => g.Key, g => g.Count());
                vm.MostFrequentMood = vm.MoodDistribution.OrderByDescending(x => x.Value).First().Key;
            }

            // Top Tags
            var allTags = entries.SelectMany(e => e.Tags).Select(t => t.Tag?.Name).Where(n => n != null).ToList();
            if (allTags.Any())
            {
                 vm.TopTags = allTags.GroupBy(t => t!)
                    .Select(g => new KeyValuePair<string, int>(g.Key, g.Count()))
                    .OrderByDescending(x => x.Value)
                    .Take(10)
                    .ToList();
            }

            return vm;
        }
    }
}
