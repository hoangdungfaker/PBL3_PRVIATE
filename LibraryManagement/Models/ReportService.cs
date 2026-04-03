using LibraryManagement.Data;
using LibraryManagement.Models.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagement.Services
{
    public class ReportService
    {
        private readonly LibraryDbContext _context;

        public ReportService(LibraryDbContext context)
        {
            _context = context;
        }

        public async Task<ReportViewModel> GetTongQuanAsync(DateTime? tuNgay = null, DateTime? denNgay = null)
        {
            var phieuMuonQuery = _context.PhieuMuons.AsQueryable();
            var chiTietPhieuMuonQuery = _context.ChiTietPhieuMuons
                .Include(x => x.CuonSach)
                    .ThenInclude(x => x.Sach)
                .AsQueryable();
            var tienPhatQuery = _context.TienPhats
                .Include(x => x.PhieuMuon)
                .AsQueryable();

            if (tuNgay.HasValue)
            {
                var fromDate = tuNgay.Value.Date;
                phieuMuonQuery = phieuMuonQuery.Where(x => x.NgayMuon.Date >= fromDate);
                chiTietPhieuMuonQuery = chiTietPhieuMuonQuery.Where(x => x.PhieuMuon.NgayMuon.Date >= fromDate);
                tienPhatQuery = tienPhatQuery.Where(x => x.PhieuMuon.NgayMuon.Date >= fromDate);
            }

            if (denNgay.HasValue)
            {
                var toDate = denNgay.Value.Date;
                phieuMuonQuery = phieuMuonQuery.Where(x => x.NgayMuon.Date <= toDate);
                chiTietPhieuMuonQuery = chiTietPhieuMuonQuery.Where(x => x.PhieuMuon.NgayMuon.Date <= toDate);
                tienPhatQuery = tienPhatQuery.Where(x => x.PhieuMuon.NgayMuon.Date <= toDate);
            }

            var model = new ReportViewModel
            {
                TuNgay = tuNgay,
                DenNgay = denNgay,
                TongSoSach = await _context.Sachs.CountAsync(),
                TongSoCuonSach = await _context.CuonSachs.CountAsync(),
                TongSoDocGia = await _context.DocGias.CountAsync(),
                TongSoNhanVien = await _context.NhanViens.CountAsync(),

                TongPhieuDangMuon = await phieuMuonQuery
                    .CountAsync(x => x.TrangThai == "DangMuon"),

                TongPhieuDaTra = await phieuMuonQuery
                    .CountAsync(x => x.TrangThai == "DaTra"),

                TongPhieuQuaHan = await phieuMuonQuery
                    .CountAsync(x => x.TrangThai == "QuaHan"),

                TongTienPhatChuaThanhToan = await tienPhatQuery
                    .Where(x => !x.DaThanhToan)
                    .SumAsync(x => (decimal?)x.SoTien) ?? 0
            };

            model.TopSachMuonNhieu = await chiTietPhieuMuonQuery
                .GroupBy(x => new
                {
                    x.CuonSach.MaSach,
                    x.CuonSach.Sach.TenSach,
                    x.CuonSach.Sach.TacGia
                })
                .Select(g => new TopSachMuonNhieuViewModel
                {
                    MaSach = g.Key.MaSach,
                    TenSach = g.Key.TenSach,
                    TacGia = g.Key.TacGia,
                    SoLuotMuon = g.Count()
                })
                .OrderByDescending(x => x.SoLuotMuon)
                .Take(10)
                .ToListAsync();

            return model;
        }
    }
}
