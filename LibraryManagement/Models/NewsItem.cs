namespace LibraryManagement.Models
{
    public class NewsItem
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public string Title { get; set; } = string.Empty;
        public string Summary { get; set; } = string.Empty;
        public string Content { get; set; } = string.Empty;
        public string? ImagePath { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public DateTime? UpdatedAt { get; set; }
        public string CreatedBy { get; set; } = "He thong";
        public string? UpdatedBy { get; set; }
        public bool IsPinned { get; set; }
        public List<string> Tags { get; set; } = new();
        public bool ShowInTicker { get; set; } = true;
    }
}
