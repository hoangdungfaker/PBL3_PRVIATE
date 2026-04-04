using LibraryManagement.Models.Entities;
using LibraryManagement.Models;

namespace LibraryManagement.Models.ViewModels
{
    public class HomeViewModel
    {
        public List<Sach> SachMoiCapNhat { get; set; } = new();
        public List<Sach> SachDeXuat { get; set; } = new();
        public List<HomeCategoryViewModel> TheLoaiNoiBat { get; set; } = new();
        public List<string> BanTinThuVien { get; set; } = new();
        public List<NewsItem> TinNoiBat { get; set; } = new();
    }

    public class HomeCategoryViewModel
    {
        public string TenTheLoai { get; set; } = string.Empty;
        public int SoLuong { get; set; }
    }
}
