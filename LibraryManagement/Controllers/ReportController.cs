using System.Text;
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

        public async Task<IActionResult> Index(DateTime? tuNgay, DateTime? denNgay, string? preset)
        {
            if (!KiemTraTruyCap())
                return RedirectToAction("AccessDenied", "Account");

            (tuNgay, denNgay, preset) = ApplyPreset(tuNgay, denNgay, preset);

            if (tuNgay.HasValue && denNgay.HasValue && tuNgay > denNgay)
            {
                TempData["Error"] = "Khoảng thời gian không hợp lệ.";
                return RedirectToAction(nameof(Index));
            }

            var model = await _reportService.GetTongQuanAsync(tuNgay, denNgay);
            model.Preset = preset;
            model.MoTaBoLoc = BuildFilterDescription(tuNgay, denNgay, preset);
            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> ExportCsv(DateTime? tuNgay, DateTime? denNgay, string? preset)
        {
            if (!KiemTraTruyCap())
                return RedirectToAction("AccessDenied", "Account");

            (tuNgay, denNgay, preset) = ApplyPreset(tuNgay, denNgay, preset);

            if (tuNgay.HasValue && denNgay.HasValue && tuNgay > denNgay)
            {
                TempData["Error"] = "Khoảng thời gian không hợp lệ.";
                return RedirectToAction(nameof(Index));
            }

            var model = await _reportService.GetTongQuanAsync(tuNgay, denNgay);
            model.MoTaBoLoc = BuildFilterDescription(tuNgay, denNgay, preset);
            var builder = new StringBuilder();

            builder.AppendLine("Bao cao thong ke thu vien");
            builder.AppendLine($"Bo loc,{model.MoTaBoLoc}");
            builder.AppendLine($"Tu ngay,{tuNgay:yyyy-MM-dd}");
            builder.AppendLine($"Den ngay,{denNgay:yyyy-MM-dd}");
            builder.AppendLine();
            builder.AppendLine("Chi so,Gia tri");
            builder.AppendLine($"Tong dau sach,{model.TongSoSach}");
            builder.AppendLine($"Tong cuon sach,{model.TongSoCuonSach}");
            builder.AppendLine($"Tong doc gia,{model.TongSoDocGia}");
            builder.AppendLine($"Tong nhan vien,{model.TongSoNhanVien}");
            builder.AppendLine($"Tong phieu dang muon,{model.TongPhieuDangMuon}");
            builder.AppendLine($"Tong phieu da tra,{model.TongPhieuDaTra}");
            builder.AppendLine($"Tong phieu qua han,{model.TongPhieuQuaHan}");
            builder.AppendLine($"Tong tien phat chua thanh toan,{model.TongTienPhatChuaThanhToan}");
            builder.AppendLine();
            builder.AppendLine("Top sach muon nhieu");
            builder.AppendLine("Ma sach,Ten sach,Tac gia,So luot muon");

            foreach (var item in model.TopSachMuonNhieu)
            {
                builder.AppendLine($"{item.MaSach},\"{item.TenSach.Replace("\"", "\"\"")}\",\"{item.TacGia.Replace("\"", "\"\"")}\",{item.SoLuotMuon}");
            }

            var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(builder.ToString())).ToArray();
            var fileName = $"bao-cao-thu-vien-{DateTime.Now:yyyyMMdd-HHmmss}.csv";
            return File(bytes, "text/csv; charset=utf-8", fileName);
        }

        private static (DateTime? tuNgay, DateTime? denNgay, string? preset) ApplyPreset(DateTime? tuNgay, DateTime? denNgay, string? preset)
        {
            var today = DateTime.Today;

            return preset switch
            {
                "7days" => (today.AddDays(-6), today, preset),
                "30days" => (today.AddDays(-29), today, preset),
                "month" => (new DateTime(today.Year, today.Month, 1), today, preset),
                "year" => (new DateTime(today.Year, 1, 1), today, preset),
                _ => (tuNgay, denNgay, string.IsNullOrWhiteSpace(preset) ? null : preset)
            };
        }

        private static string BuildFilterDescription(DateTime? tuNgay, DateTime? denNgay, string? preset)
        {
            return preset switch
            {
                "7days" => "7 ngày gần nhất",
                "30days" => "30 ngày gần nhất",
                "month" => "Từ đầu tháng đến nay",
                "year" => "Từ đầu năm đến nay",
                _ when tuNgay.HasValue || denNgay.HasValue => $"Từ {tuNgay:dd/MM/yyyy} đến {denNgay:dd/MM/yyyy}",
                _ => "Toàn bộ thời gian"
            };
        }
    }
}
