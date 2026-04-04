using System.Diagnostics;
using LibraryManagement.Models;
using LibraryManagement.Models.ViewModels;
using LibraryManagement.Services;
using Microsoft.AspNetCore.Mvc;

namespace LibraryManagement.Controllers
{
    public class HomeController : Controller
    {
        private readonly BookService _bookService;
        private readonly NewsService _newsService;

        public HomeController(BookService bookService, NewsService newsService)
        {
            _bookService = bookService;
            _newsService = newsService;
        }

        public async Task<IActionResult> Index()
        {
            if (!SessionHelper.IsLoggedIn(HttpContext))
            {
                return RedirectToAction("Login", "Account");
            }

            ViewBag.HoTen = SessionHelper.GetHoTen(HttpContext);
            ViewBag.VaiTro = SessionHelper.GetRole(HttpContext);

            var model = new HomeViewModel
            {
                SachMoiCapNhat = await _bookService.GetLatestBooksAsync(),
                SachDeXuat = await _bookService.GetFeaturedBooksAsync(),
                TheLoaiNoiBat = await _bookService.GetTopCategoriesAsync(),
                BanTinThuVien = await _newsService.GetTickerItemsAsync(),
                TinNoiBat = await _newsService.GetLatestAsync()
            };

            return View(model);
        }

        public IActionResult Privacy()
        {
            if (!SessionHelper.IsLoggedIn(HttpContext))
            {
                return RedirectToAction("Login", "Account");
            }

            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
