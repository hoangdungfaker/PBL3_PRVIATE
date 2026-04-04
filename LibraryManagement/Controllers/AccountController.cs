using LibraryManagement.Models.ViewModels;
using LibraryManagement.Services;
using Microsoft.AspNetCore.Mvc;

namespace LibraryManagement.Controllers
{
    public class AccountController : Controller
    {
        private readonly AccountService _accountService;

        public AccountController(AccountService accountService)
        {
            _accountService = accountService;
        }

        [HttpGet]
        public IActionResult Login()
        {
            if (HttpContext.Session.GetInt32("MaTaiKhoan") != null)
            {
                return RedirectToAction("Index", "Home");
            }

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var taiKhoan = await _accountService.LoginAsync(model.Email, model.MatKhau);

            if (taiKhoan == null)
            {
                ViewBag.Error = "Email hoặc mật khẩu không đúng.";
                return View(model);
            }

            var vaiTro = taiKhoan.PhanQuyens
                .Select(pq => pq.VaiTro.TenVaiTro)
                .FirstOrDefault() ?? "DocGia";

            SessionHelper.SignIn(HttpContext, taiKhoan, vaiTro);

            if (model.RememberMe)
            {
                Response.Cookies.Append(
                    SessionHelper.RememberLoginCookieName,
                    taiKhoan.MaTaiKhoan.ToString(),
                    new CookieOptions
                    {
                        HttpOnly = true,
                        IsEssential = true,
                        Expires = DateTimeOffset.UtcNow.AddDays(30),
                        SameSite = SameSiteMode.Lax
                    });
            }
            else
            {
                Response.Cookies.Delete(SessionHelper.RememberLoginCookieName);
            }

            return RedirectToAction("Index", "Home");
        }

        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            Response.Cookies.Delete(SessionHelper.RememberLoginCookieName);
            return RedirectToAction("Login", "Account");
        }

        public IActionResult AccessDenied()
        {
            return View();
        }

        [HttpGet]
        public IActionResult ChangePassword()
        {
            if (HttpContext.Session.GetInt32("MaTaiKhoan") == null)
            {
                return RedirectToAction("Login");
            }

            return View(new ChangePasswordViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
        {
            if (HttpContext.Session.GetInt32("MaTaiKhoan") == null)
            {
                return RedirectToAction("Login");
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var maTaiKhoan = HttpContext.Session.GetInt32("MaTaiKhoan") ?? 0;
            var result = await _accountService.ChangePasswordAsync(maTaiKhoan, model.CurrentPassword, model.NewPassword);

            if (!result.Success)
            {
                ModelState.AddModelError(string.Empty, result.Message);
                return View(model);
            }

            TempData["Success"] = result.Message;
            return RedirectToAction(nameof(ChangePassword));
        }
    }
}
