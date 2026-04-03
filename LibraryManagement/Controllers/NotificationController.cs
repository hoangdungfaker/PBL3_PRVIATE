using LibraryManagement.Models.ViewModels;
using LibraryManagement.Services;
using Microsoft.AspNetCore.Mvc;

namespace LibraryManagement.Controllers
{
    public class NotificationController : Controller
    {
        private readonly NotificationService _notificationService;

        public NotificationController(NotificationService notificationService)
        {
            _notificationService = notificationService;
        }

        private bool DaDangNhap()
        {
            return HttpContext.Session.GetInt32("MaTaiKhoan") != null;
        }

        private bool LaAdminHoacThuThu()
        {
            var role = HttpContext.Session.GetString("VaiTro");
            return role == "Admin" || role == "ThuThu";
        }

        public async Task<IActionResult> Index(int? maTaiKhoan, string? status, string? keyword)
        {
            if (!DaDangNhap())
                return RedirectToAction("Login", "Account");

            var role = HttpContext.Session.GetString("VaiTro");
            var currentMaTaiKhoan = HttpContext.Session.GetInt32("MaTaiKhoan") ?? 0;

            if (role == "DocGia")
            {
                var myNotifications = await _notificationService.GetByTaiKhoanAsync(currentMaTaiKhoan);
                return View(myNotifications);
            }

            bool? daDoc = status switch
            {
                "read" => true,
                "unread" => false,
                _ => null
            };

            ViewBag.Keyword = keyword;
            ViewBag.MaTaiKhoan = maTaiKhoan;
            ViewBag.Status = status;
            ViewBag.DanhSachTaiKhoan = await _notificationService.GetAllTaiKhoanAsync();

            var allNotifications = await _notificationService.SearchAsync(maTaiKhoan, daDoc, keyword);
            return View(allNotifications);
        }

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            if (!LaAdminHoacThuThu())
                return RedirectToAction("AccessDenied", "Account");

            var vm = new NotificationCreateViewModel
            {
                DanhSachTaiKhoan = await _notificationService.GetAllTaiKhoanAsync(),
                DanhSachVaiTro = await _notificationService.GetAllRolesAsync()
            };

            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(NotificationCreateViewModel model)
        {
            if (!LaAdminHoacThuThu())
                return RedirectToAction("AccessDenied", "Account");

            if (model.RecipientType == "single" && !model.MaTaiKhoan.HasValue)
            {
                ModelState.AddModelError(nameof(model.MaTaiKhoan), "Vui lòng chọn tài khoản nhận thông báo.");
            }

            if (model.RecipientType == "role" && string.IsNullOrWhiteSpace(model.VaiTro))
            {
                ModelState.AddModelError(nameof(model.VaiTro), "Vui lòng chọn vai trò nhận thông báo.");
            }

            if (!ModelState.IsValid)
            {
                model.DanhSachTaiKhoan = await _notificationService.GetAllTaiKhoanAsync();
                model.DanhSachVaiTro = await _notificationService.GetAllRolesAsync();
                return View(model);
            }

            var count = await _notificationService.CreateBulkAsync(
                model.RecipientType,
                model.MaTaiKhoan,
                model.VaiTro,
                model.NoiDung);

            TempData["Success"] = count switch
            {
                0 => "Không có người nhận phù hợp.",
                1 => "Gửi thông báo thành công.",
                _ => $"Đã gửi {count} thông báo."
            };

            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Details(int id)
        {
            if (!DaDangNhap())
                return RedirectToAction("Login", "Account");

            var thongBao = await _notificationService.GetByIdAsync(id);
            if (thongBao == null) return NotFound();

            var role = HttpContext.Session.GetString("VaiTro");
            var maTaiKhoan = HttpContext.Session.GetInt32("MaTaiKhoan") ?? 0;

            if (role == "DocGia" && thongBao.MaTaiKhoan != maTaiKhoan)
                return RedirectToAction("AccessDenied", "Account");

            if (role == "DocGia" && !thongBao.DaDoc)
            {
                await _notificationService.MarkAsReadAsync(id);
                thongBao = await _notificationService.GetByIdAsync(id);
            }

            return View(thongBao);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SendOverdue()
        {
            if (!LaAdminHoacThuThu())
                return RedirectToAction("AccessDenied", "Account");

            var count = await _notificationService.SendOverdueNotificationsAsync();
            TempData["Success"] = $"Đã gửi {count} thông báo quá hạn.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkAsRead(int id)
        {
            if (!DaDangNhap())
                return RedirectToAction("Login", "Account");

            var thongBao = await _notificationService.GetByIdAsync(id);
            if (thongBao == null) return NotFound();

            var role = HttpContext.Session.GetString("VaiTro");
            var maTaiKhoan = HttpContext.Session.GetInt32("MaTaiKhoan") ?? 0;

            if (role == "DocGia" && thongBao.MaTaiKhoan != maTaiKhoan)
                return RedirectToAction("AccessDenied", "Account");

            await _notificationService.MarkAsReadAsync(id);
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            if (!LaAdminHoacThuThu())
                return RedirectToAction("AccessDenied", "Account");

            var result = await _notificationService.DeleteAsync(id);
            TempData[result ? "Success" : "Error"] = result
                ? "Xoá thông báo thành công."
                : "Không tìm thấy thông báo để xoá.";

            return RedirectToAction(nameof(Index));
        }
    }
}
