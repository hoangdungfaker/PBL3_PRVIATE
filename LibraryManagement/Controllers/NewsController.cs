using LibraryManagement.Models;
using LibraryManagement.Models.ViewModels;
using LibraryManagement.Services;
using Microsoft.AspNetCore.Mvc;

namespace LibraryManagement.Controllers
{
    public class NewsController : Controller
    {
        private readonly NewsService _newsService;

        public NewsController(NewsService newsService)
        {
            _newsService = newsService;
        }

        private bool DaDangNhap()
        {
            return HttpContext.Session.GetInt32("MaTaiKhoan") != null;
        }

        private bool CoQuyenQuanLy()
        {
            var role = HttpContext.Session.GetString("VaiTro");
            return role == "Admin" || role == "ThuThu";
        }

        public async Task<IActionResult> Index(string? keyword, string? tag)
        {
            if (!DaDangNhap())
                return RedirectToAction("Login", "Account");

            var news = await _newsService.SearchAsync(keyword, tag);
            ViewBag.CanManage = CoQuyenQuanLy();
            ViewBag.Keyword = keyword;
            ViewBag.SelectedTag = tag;
            ViewBag.AllTags = await _newsService.GetAllTagsAsync();
            return View(news);
        }

        public async Task<IActionResult> Details(Guid id)
        {
            if (!DaDangNhap())
                return RedirectToAction("Login", "Account");

            var item = await _newsService.GetByIdAsync(id);
            if (item == null)
                return NotFound();

            var model = new NewsDetailsViewModel
            {
                Item = item,
                RelatedNews = await _newsService.GetRelatedAsync(id),
                AvailableTags = await _newsService.GetAllTagsAsync()
            };

            return View(model);
        }

        [HttpGet]
        public IActionResult Create()
        {
            if (!CoQuyenQuanLy())
                return RedirectToAction("AccessDenied", "Account");

            return View(new NewsFormViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(NewsFormViewModel model)
        {
            if (!CoQuyenQuanLy())
                return RedirectToAction("AccessDenied", "Account");

            if (!ModelState.IsValid)
                return View(model);

            var imagePath = await _newsService.SaveImageAsync(model.ImageFile);

            var item = new NewsItem
            {
                Title = model.Title,
                Summary = model.Summary,
                Content = model.Content,
                ImagePath = imagePath,
                IsPinned = model.IsPinned,
                Tags = ParseTags(model.TagInput),
                ShowInTicker = model.ShowInTicker,
                CreatedAt = DateTime.Now,
                CreatedBy = HttpContext.Session.GetString("HoTen") ?? "He thong"
            };

            await _newsService.AddAsync(item);
            TempData["Success"] = "Da them tin tuc moi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(Guid id)
        {
            if (!CoQuyenQuanLy())
                return RedirectToAction("AccessDenied", "Account");

            var item = await _newsService.GetByIdAsync(id);
            if (item == null)
                return NotFound();

            var model = new NewsFormViewModel
            {
                Id = item.Id,
                Title = item.Title,
                Summary = item.Summary,
                Content = item.Content,
                TagInput = string.Join(", ", item.Tags),
                IsPinned = item.IsPinned,
                ShowInTicker = item.ShowInTicker,
                ExistingImagePath = item.ImagePath
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(NewsFormViewModel model)
        {
            if (!CoQuyenQuanLy())
                return RedirectToAction("AccessDenied", "Account");

            if (!ModelState.IsValid)
                return View(model);

            var item = await _newsService.GetByIdAsync(model.Id);
            if (item == null)
                return NotFound();

            var imagePath = item.ImagePath;
            if (model.ImageFile != null)
            {
                imagePath = await _newsService.SaveImageAsync(model.ImageFile) ?? imagePath;
            }

            item.Title = model.Title;
            item.Summary = model.Summary;
            item.Content = model.Content;
            item.ImagePath = imagePath;
            item.IsPinned = model.IsPinned;
            item.Tags = ParseTags(model.TagInput);
            item.ShowInTicker = model.ShowInTicker;
            item.UpdatedAt = DateTime.Now;
            item.UpdatedBy = HttpContext.Session.GetString("HoTen") ?? "He thong";

            await _newsService.UpdateAsync(item);
            TempData["Success"] = "Da cap nhat tin tuc.";
            return RedirectToAction(nameof(Details), new { id = item.Id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(Guid id)
        {
            if (!CoQuyenQuanLy())
                return RedirectToAction("AccessDenied", "Account");

            var result = await _newsService.DeleteAsync(id);
            TempData[result ? "Success" : "Error"] = result
                ? "Da xoa tin tuc."
                : "Khong tim thay tin tuc de xoa.";

            return RedirectToAction(nameof(Index));
        }

        private static List<string> ParseTags(string? tagInput)
        {
            if (string.IsNullOrWhiteSpace(tagInput))
                return new List<string>();

            return tagInput
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Take(8)
                .ToList();
        }
    }
}
