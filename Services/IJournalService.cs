using Reverie.Models;
using Reverie.ViewModels;

namespace Reverie.Services
{
    public interface IJournalService
    {
        Task<PagedResult<JournalEntry>> GetEntriesAsync(int userId, int page, int pageSize, string? search = null, DateOnly? from = null, DateOnly? to = null, int? moodId = null, int? tagId = null);
        Task<JournalEntry?> GetEntryAsync(int id, int userId);
        Task<JournalEntry> CreateEntryAsync(JournalEntry entry, int moodIdPrimary, int[] moodIdSecondary, int[] tagIds, int userId);
        Task<JournalEntry> UpdateEntryAsync(JournalEntry entry, int moodIdPrimary, int[] moodIdSecondary, int[] tagIds, int userId);
        Task DeleteEntryAsync(int id, int userId);
        Task<DashboardViewModel> GetDashboardStatsAsync(int userId);
        Task<List<Mood>> GetMoodsAsync();
        Task<List<Tag>> GetTagsAsync();
        Task<bool> HasEntryForTodayAsync(int userId);
        Task<JournalEntry?> GetEntryForTodayAsync(int userId);
        Task<Tag> AddTagAsync(string name);
        Task<List<JournalEntry>> GetEntriesForMonthAsync(int userId, int year, int month);
    }
}
