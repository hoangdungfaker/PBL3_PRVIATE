using LibraryManagement.Models;

namespace LibraryManagement.Models.ViewModels
{
    public class NewsDetailsViewModel
    {
        public NewsItem Item { get; set; } = new();
        public List<NewsItem> RelatedNews { get; set; } = new();
        public List<string> AvailableTags { get; set; } = new();
    }
}
