using LibraryManagement.Data;
using LibraryManagement.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagement.Services
{
    public class AccountService
    {
        private readonly LibraryDbContext _context;

        public AccountService(LibraryDbContext context)
        {
            _context = context;
        }

        public async Task<TaiKhoan?> LoginAsync(string email, string matKhau)
        {
            var taiKhoan = await _context.TaiKhoans
                .Include(t => t.PhanQuyens)
                    .ThenInclude(pq => pq.VaiTro)
                .FirstOrDefaultAsync(t =>
                    t.Email == email &&
                    t.TrangThai == "HoatDong");

            if (taiKhoan == null)
                return null;

            var isHashed = taiKhoan.MatKhau.StartsWith("$2");
            var isValid = isHashed
                ? BCrypt.Net.BCrypt.Verify(matKhau, taiKhoan.MatKhau)
                : taiKhoan.MatKhau == matKhau;

            if (!isValid)
                return null;

            if (!isHashed)
            {
                taiKhoan.MatKhau = BCrypt.Net.BCrypt.HashPassword(matKhau);
                await _context.SaveChangesAsync();
            }

            return taiKhoan;
        }

        public async Task<string?> GetRoleAsync(int maTaiKhoan)
        {
            var role = await _context.PhanQuyens
                .Where(pq => pq.MaTaiKhoan == maTaiKhoan)
                .Include(pq => pq.VaiTro)
                .Select(pq => pq.VaiTro.TenVaiTro)
                .FirstOrDefaultAsync();

            return role;
        }

        public async Task<TaiKhoan?> GetByIdAsync(int maTaiKhoan)
        {
            return await _context.TaiKhoans
                .Include(t => t.PhanQuyens)
                    .ThenInclude(pq => pq.VaiTro)
                .FirstOrDefaultAsync(t => t.MaTaiKhoan == maTaiKhoan);
        }

        public async Task<(bool Success, string Message)> ChangePasswordAsync(int maTaiKhoan, string currentPassword, string newPassword)
        {
            var taiKhoan = await _context.TaiKhoans.FirstOrDefaultAsync(x => x.MaTaiKhoan == maTaiKhoan);
            if (taiKhoan == null)
                return (false, "Không tìm thấy tài khoản.");

            var isHashed = taiKhoan.MatKhau.StartsWith("$2");
            var isValid = isHashed
                ? BCrypt.Net.BCrypt.Verify(currentPassword, taiKhoan.MatKhau)
                : taiKhoan.MatKhau == currentPassword;

            if (!isValid)
                return (false, "Mật khẩu hiện tại không đúng.");

            taiKhoan.MatKhau = BCrypt.Net.BCrypt.HashPassword(newPassword);
            await _context.SaveChangesAsync();

            return (true, "Đổi mật khẩu thành công.");
        }
    }
}
