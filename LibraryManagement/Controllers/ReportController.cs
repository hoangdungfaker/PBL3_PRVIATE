using LibraryManagement.Services;
using Microsoft.AspNetCore.Mvc;

namespace LibraryManagement.Controllers
{
    public class ReportController : Controller
    {
        private readonly ReportService _reportService;

        public ReportController(ReportService reportService)
        {
            _reportService = reportService;
        }

        private bool KiemTraTruyCap()
        {
            var maTaiKhoan = HttpContext.Session.GetInt32("MaTaiKhoan");
            var vaiTro = HttpContext.Session.GetString("VaiTro");

            return maTaiKhoan != null && vaiTro == "Admin";
        }

        public async Task<IActionResult> Index(DateTime? tuNgay, DateTime? denNgay)
        {
            if (!KiemTraTruyCap())
                return RedirectToAction("AccessDenied", "Account");

            if (tuNgay.HasValue && denNgay.HasValue && tuNgay > denNgay)
            {
                TempData["Error"] = "Khoảng thời gian không hợp lệ.";
                return RedirectToAction(nameof(Index));
            }

            var model = await _reportService.GetTongQuanAsync(tuNgay, denNgay);
            return View(model);
        }
    }
}
