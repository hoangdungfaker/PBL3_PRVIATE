using System.Text.Json;
using System.Text.RegularExpressions;
using LibraryManagement.Models;

namespace LibraryManagement.Services
{
    public class NewsService
    {
        private readonly string _filePath;
        private readonly string _imageDirectory;
        private readonly JsonSerializerOptions _jsonOptions = new() { WriteIndented = true };

        public NewsService(IWebHostEnvironment environment)
        {
            var dataDirectory = Path.Combine(environment.ContentRootPath, "App_Data");
            Directory.CreateDirectory(dataDirectory);
            _filePath = Path.Combine(dataDirectory, "news.json");

            _imageDirectory = Path.Combine(environment.WebRootPath, "images", "news");
            Directory.CreateDirectory(_imageDirectory);

            if (!File.Exists(_filePath))
            {
                var seed = new List<NewsItem>
                {
                    new()
                    {
                        Title = "DUT cap nhat hoat dong hoc thuat moi",
                        Summary = "Truong Dai hoc Bach khoa - Dai hoc Da Nang tiep tuc day manh cac hoat dong hoc thuat va ket noi nghien cuu danh cho sinh vien.",
                        Content = "Thu vien gioi thieu chuoi hoat dong hoc thuat va ket noi nghien cuu moi cua nha truong. Day la kenh thong tin huu ich de sinh vien theo doi cac xu huong hoc tap va doi moi sang tao.",
                        ShowInTicker = true,
                        CreatedAt = DateTime.Now.AddDays(-3),
                        CreatedBy = "Thu vien DUT",
                        IsPinned = true,
                        Tags = new List<string> { "Hoc thuat", "DUT", "Sinh vien" }
                    },
                    new()
                    {
                        Title = "Thong tin hoc bong va ho tro sinh vien",
                        Summary = "Nha truong thuong xuyen cong bo hoc bong va chuong trinh ho tro hoc tap, la nguon tham khao huu ich cho ban doc tai thu vien.",
                        Content = "Cac chuong trinh hoc bong, ho tro hoc tap va thong tin hop tac doanh nghiep se duoc thu vien tong hop thanh cac ban tin ngan de ban doc theo doi de dang hon.",
                        ShowInTicker = true,
                        CreatedAt = DateTime.Now.AddDays(-2),
                        CreatedBy = "Thu vien DUT",
                        Tags = new List<string> { "Hoc bong", "Ho tro", "Sinh vien" }
                    },
                    new()
                    {
                        Title = "Tra cuu tai nguyen qua UD-ALNET",
                        Summary = "Ban doc co the dung he thong UD-ALNET de tim sach, luan van, luan an va nhieu nguon hoc lieu dien tu trong toan Dai hoc Da Nang.",
                        Content = "Thong qua he thong tra cuu lien thu vien, nguoi dung co the tim thay tai lieu in va tai lieu so phu hop cho hoc tap, nghien cuu va tham khao hoc thuat.",
                        ShowInTicker = true,
                        CreatedAt = DateTime.Now.AddDays(-1),
                        CreatedBy = "Thu vien DUT",
                        Tags = new List<string> { "UD-ALNET", "Tra cuu", "Tai lieu so" }
                    }
                };

                File.WriteAllText(_filePath, JsonSerializer.Serialize(seed, _jsonOptions));
            }
        }

        public async Task<List<NewsItem>> GetAllAsync()
        {
            await using var stream = File.OpenRead(_filePath);
            var news = await JsonSerializer.DeserializeAsync<List<NewsItem>>(stream) ?? new List<NewsItem>();

            foreach (var item in news)
            {
                if (string.IsNullOrWhiteSpace(item.CreatedBy))
                {
                    item.CreatedBy = "Thu vien DUT";
                }

                item.Tags = item.Tags
                    .Where(x => !string.IsNullOrWhiteSpace(x))
                    .Select(x => x.Trim())
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList();
            }

            return news
                .OrderByDescending(x => x.IsPinned)
                .ThenByDescending(x => x.CreatedAt)
                .ToList();
        }

        public async Task<NewsItem?> GetByIdAsync(Guid id)
        {
            var news = await GetAllAsync();
            return news.FirstOrDefault(x => x.Id == id);
        }

        public async Task<List<NewsItem>> GetLatestAsync(int count = 6)
        {
            var news = await GetAllAsync();
            return news.Take(count).ToList();
        }

        public async Task<List<string>> GetAllTagsAsync()
        {
            var news = await GetAllAsync();
            return news
                .SelectMany(x => x.Tags)
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(x => x)
                .ToList();
        }

        public async Task<List<NewsItem>> SearchAsync(string? keyword = null, string? tag = null, int count = 0)
        {
            var news = await GetAllAsync();

            if (!string.IsNullOrWhiteSpace(keyword))
            {
                var normalizedKeyword = keyword.Trim();
                news = news
                    .Where(x =>
                        x.Title.Contains(normalizedKeyword, StringComparison.OrdinalIgnoreCase) ||
                        x.Summary.Contains(normalizedKeyword, StringComparison.OrdinalIgnoreCase) ||
                        x.Tags.Any(t => t.Contains(normalizedKeyword, StringComparison.OrdinalIgnoreCase)))
                    .ToList();
            }

            if (!string.IsNullOrWhiteSpace(tag))
            {
                var normalizedTag = tag.Trim();
                news = news
                    .Where(x => x.Tags.Any(t => string.Equals(t, normalizedTag, StringComparison.OrdinalIgnoreCase)))
                    .ToList();
            }

            return count > 0 ? news.Take(count).ToList() : news;
        }

        public async Task<List<NewsItem>> GetRelatedAsync(Guid currentId, int count = 5)
        {
            var news = await GetAllAsync();
            var current = news.FirstOrDefault(x => x.Id == currentId);
            if (current == null)
            {
                return news.Where(x => x.Id != currentId).Take(count).ToList();
            }

            var currentKeywords = ExtractKeywords($"{current.Title} {current.Summary}");

            return news
                .Where(x => x.Id != currentId)
                .Select(x => new
                {
                    Item = x,
                    Score = CalculateSimilarityScore(currentKeywords, ExtractKeywords($"{x.Title} {x.Summary}")) +
                            current.Tags.Intersect(x.Tags, StringComparer.OrdinalIgnoreCase).Count() * 2
                })
                .OrderByDescending(x => x.Score)
                .ThenByDescending(x => x.Item.IsPinned)
                .ThenByDescending(x => x.Item.CreatedAt)
                .Select(x => x.Item)
                .Take(count)
                .ToList();
        }

        public async Task<List<string>> GetTickerItemsAsync(int count = 6)
        {
            var news = await GetAllAsync();
            return news
                .Where(x => x.ShowInTicker)
                .Take(count)
                .Select(x => x.Title)
                .ToList();
        }

        public async Task AddAsync(NewsItem item)
        {
            var news = await GetAllAsync();
            news.Insert(0, item);
            await SaveAllAsync(news);
        }

        public async Task<bool> UpdateAsync(NewsItem item)
        {
            var news = await GetAllAsync();
            var index = news.FindIndex(x => x.Id == item.Id);
            if (index < 0)
                return false;

            news[index] = item;
            await SaveAllAsync(news);
            return true;
        }

        public async Task<bool> DeleteAsync(Guid id)
        {
            var news = await GetAllAsync();
            var item = news.FirstOrDefault(x => x.Id == id);
            if (item == null)
                return false;

            news.Remove(item);
            await SaveAllAsync(news);

            if (!string.IsNullOrWhiteSpace(item.ImagePath))
            {
                var fileName = Path.GetFileName(item.ImagePath);
                var fullImagePath = Path.Combine(_imageDirectory, fileName);
                if (File.Exists(fullImagePath))
                {
                    File.Delete(fullImagePath);
                }
            }

            return true;
        }

        public async Task<string?> SaveImageAsync(IFormFile? file)
        {
            if (file == null || file.Length == 0)
                return null;

            var extension = Path.GetExtension(file.FileName);
            var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".webp" };
            if (!allowedExtensions.Contains(extension, StringComparer.OrdinalIgnoreCase))
                return null;

            var fileName = $"{Guid.NewGuid()}{extension}";
            var fullPath = Path.Combine(_imageDirectory, fileName);

            await using var stream = File.Create(fullPath);
            await file.CopyToAsync(stream);

            return $"/images/news/{fileName}";
        }

        private async Task SaveAllAsync(List<NewsItem> news)
        {
            await using var stream = File.Create(_filePath);
            await JsonSerializer.SerializeAsync(stream, news, _jsonOptions);
        }

        private static int CalculateSimilarityScore(HashSet<string> sourceKeywords, HashSet<string> targetKeywords)
        {
            if (sourceKeywords.Count == 0 || targetKeywords.Count == 0)
                return 0;

            var score = sourceKeywords.Intersect(targetKeywords).Count();

            if (score == 0)
            {
                score = sourceKeywords.Any(k => targetKeywords.Any(t => t.Contains(k) || k.Contains(t))) ? 1 : 0;
            }

            return score;
        }

        private static HashSet<string> ExtractKeywords(string text)
        {
            var stopWords = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "va", "voi", "cho", "cua", "tai", "tren", "trong", "mot", "nhung", "cac",
                "thu", "vien", "truong", "dai", "hoc", "bach", "khoa", "da", "nang", "dut",
                "he", "thong", "ban", "doc", "tin", "tuc", "moi", "cap", "nhat"
            };

            return Regex.Split(text.ToLowerInvariant(), @"[^a-z0-9]+")
                .Where(x => x.Length >= 3 && !stopWords.Contains(x))
                .ToHashSet();
        }
    }
}
