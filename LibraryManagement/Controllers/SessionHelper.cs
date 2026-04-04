using LibraryManagement.Models.Entities;

namespace LibraryManagement.Services
{
    public static class SessionHelper
    {
        public const string RememberLoginCookieName = "remember_login";

        public static bool IsLoggedIn(HttpContext context)
        {
            return context.Session.GetInt32("MaTaiKhoan") != null;
        }

        public static string GetRole(HttpContext context)
        {
            return context.Session.GetString("VaiTro") ?? string.Empty;
        }

        public static string GetHoTen(HttpContext context)
        {
            return context.Session.GetString("HoTen") ?? string.Empty;
        }

        public static int GetMaTaiKhoan(HttpContext context)
        {
            return context.Session.GetInt32("MaTaiKhoan") ?? 0;
        }

        public static bool IsAdmin(HttpContext context)
        {
            return GetRole(context) == "Admin";
        }

        public static bool IsThuThu(HttpContext context)
        {
            return GetRole(context) == "ThuThu";
        }

        public static bool IsDocGia(HttpContext context)
        {
            return GetRole(context) == "DocGia";
        }

        public static void SignIn(HttpContext context, TaiKhoan taiKhoan, string vaiTro)
        {
            context.Session.SetInt32("MaTaiKhoan", taiKhoan.MaTaiKhoan);
            context.Session.SetString("Email", taiKhoan.Email);
            context.Session.SetString("HoTen", taiKhoan.HoTen);
            context.Session.SetString("VaiTro", vaiTro);
        }
    }
}
