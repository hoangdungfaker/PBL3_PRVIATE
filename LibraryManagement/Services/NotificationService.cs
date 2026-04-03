using LibraryManagement.Data;
using LibraryManagement.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagement.Services
{
    public class NotificationService
    {
        private readonly LibraryDbContext _context;

        public NotificationService(LibraryDbContext context)
        {
            _context = context;
        }

        public async Task<List<ThongBao>> GetAllAsync()
        {
            return await _context.ThongBaos
                .Include(x => x.TaiKhoan)
                .OrderByDescending(x => x.NgayGui)
                .ToListAsync();
        }

        public async Task<List<ThongBao>> GetByTaiKhoanAsync(int maTaiKhoan)
        {
            return await _context.ThongBaos
                .Include(x => x.TaiKhoan)
                .Where(x => x.MaTaiKhoan == maTaiKhoan)
                .OrderByDescending(x => x.NgayGui)
                .ToListAsync();
        }

        public async Task<List<ThongBao>> SearchAsync(int? maTaiKhoan, bool? daDoc, string? keyword)
        {
            var query = _context.ThongBaos
                .Include(x => x.TaiKhoan)
                .AsQueryable();

            if (maTaiKhoan.HasValue)
            {
                query = query.Where(x => x.MaTaiKhoan == maTaiKhoan.Value);
            }

            if (daDoc.HasValue)
            {
                query = query.Where(x => x.DaDoc == daDoc.Value);
            }

            if (!string.IsNullOrWhiteSpace(keyword))
            {
                var normalizedKeyword = keyword.Trim().ToLower();
                query = query.Where(x =>
                    x.NoiDung.ToLower().Contains(normalizedKeyword) ||
                    (x.TaiKhoan != null && x.TaiKhoan.HoTen.ToLower().Contains(normalizedKeyword)) ||
                    (x.TaiKhoan != null && x.TaiKhoan.Email.ToLower().Contains(normalizedKeyword)));
            }

            return await query
                .OrderByDescending(x => x.NgayGui)
                .ToListAsync();
        }

        public async Task<ThongBao?> GetByIdAsync(int id)
        {
            return await _context.ThongBaos
                .Include(x => x.TaiKhoan)
                .FirstOrDefaultAsync(x => x.MaThongBao == id);
        }

        public async Task<List<TaiKhoan>> GetAllTaiKhoanAsync()
        {
            return await _context.TaiKhoans
                .OrderBy(x => x.HoTen)
                .ToListAsync();
        }

        public async Task<List<string>> GetAllRolesAsync()
        {
            return await _context.VaiTros
                .Select(x => x.TenVaiTro)
                .OrderBy(x => x)
                .ToListAsync();
        }

        public async Task CreateAsync(int maTaiKhoan, string noiDung)
        {
            var thongBao = new ThongBao
            {
                MaTaiKhoan = maTaiKhoan,
                NoiDung = noiDung,
                NgayGui = DateTime.Now,
                DaDoc = false
            };

            _context.ThongBaos.Add(thongBao);
            await _context.SaveChangesAsync();
        }

        public async Task<int> CreateBulkAsync(string recipientType, int? maTaiKhoan, string? vaiTro, string noiDung)
        {
            var targetTaiKhoans = new List<int>();

            switch (recipientType)
            {
                case "single":
                    if (!maTaiKhoan.HasValue)
                        return 0;
                    targetTaiKhoans.Add(maTaiKhoan.Value);
                    break;

                case "role":
                    if (string.IsNullOrWhiteSpace(vaiTro))
                        return 0;

                    targetTaiKhoans = await _context.PhanQuyens
                        .Include(x => x.VaiTro)
                        .Where(x => x.VaiTro.TenVaiTro == vaiTro)
                        .Select(x => x.MaTaiKhoan)
                        .Distinct()
                        .ToListAsync();
                    break;

                case "all":
                    targetTaiKhoans = await _context.TaiKhoans
                        .Select(x => x.MaTaiKhoan)
                        .ToListAsync();
                    break;

                default:
                    return 0;
            }

            if (!targetTaiKhoans.Any())
                return 0;

            var now = DateTime.Now;
            var notifications = targetTaiKhoans
                .Distinct()
                .Select(id => new ThongBao
                {
                    MaTaiKhoan = id,
                    NoiDung = noiDung,
                    NgayGui = now,
                    DaDoc = false
                })
                .ToList();

            _context.ThongBaos.AddRange(notifications);
            await _context.SaveChangesAsync();

            return notifications.Count;
        }

        public async Task MarkAsReadAsync(int id)
        {
            var thongBao = await _context.ThongBaos.FirstOrDefaultAsync(x => x.MaThongBao == id);
            if (thongBao == null) return;

            thongBao.DaDoc = true;
            await _context.SaveChangesAsync();
        }

        public async Task<int> SendOverdueNotificationsAsync()
        {
            var today = DateTime.Today;

            var dsQuaHan = await _context.PhieuMuons
                .Include(x => x.TheThuVien)
                    .ThenInclude(x => x.DocGia)
                        .ThenInclude(x => x.TaiKhoan)
                .Where(x => (x.TrangThai == "DangMuon" || x.TrangThai == "QuaHan") && x.HanTra.Date < today)
                .ToListAsync();

            int count = 0;

            foreach (var phieu in dsQuaHan)
            {
                var maTaiKhoan = phieu.TheThuVien.DocGia.MaTaiKhoan;
                var noiDung = $"Phiếu mượn #{phieu.MaPhieu} của bạn đã quá hạn từ ngày {phieu.HanTra:dd/MM/yyyy}. Vui lòng trả sách sớm.";

                var daTonTai = await _context.ThongBaos.AnyAsync(x =>
                    x.MaTaiKhoan == maTaiKhoan &&
                    x.NoiDung == noiDung &&
                    x.NgayGui.Date == today);

                if (daTonTai)
                    continue;

                var thongBao = new ThongBao
                {
                    MaTaiKhoan = maTaiKhoan,
                    NoiDung = noiDung,
                    NgayGui = DateTime.Now,
                    DaDoc = false
                };

                _context.ThongBaos.Add(thongBao);
                count++;
            }

            await _context.SaveChangesAsync();
            return count;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            var thongBao = await _context.ThongBaos.FirstOrDefaultAsync(x => x.MaThongBao == id);
            if (thongBao == null)
                return false;

            _context.ThongBaos.Remove(thongBao);
            await _context.SaveChangesAsync();
            return true;
        }
    }
}
