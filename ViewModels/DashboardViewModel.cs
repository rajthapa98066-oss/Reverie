using Reverie.Models;

namespace Reverie.ViewModels
{
    public class DashboardViewModel
    {
        public int TotalEntries { get; set; }
        public int TotalWords { get; set; }
        public int ActiveDays { get; set; }
        public int CurrentStreak { get; set; }
        public int LongestStreak { get; set; }
        public int MissedDaysCount { get; set; }
        
        public string MostFrequentMood { get; set; } = "N/A";     
        public Dictionary<string, int> MoodDistribution { get; set; } = new();
        public List<KeyValuePair<string, int>> TopTags { get; set; } = new();
        public List<int> WordCounts { get; set; } = new();
        public List<Models.JournalEntry> RecentEntries { get; set; } = new();
        
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
    }
}
