using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace LibraryManagement.Models.ViewModels
{
    public class NewsFormViewModel
    {
        public Guid Id { get; set; }

        [Required(ErrorMessage = "Tieu de khong duoc de trong.")]
        [StringLength(150, ErrorMessage = "Tieu de toi da 150 ky tu.")]
        public string Title { get; set; } = string.Empty;

        [Required(ErrorMessage = "Noi dung tom tat khong duoc de trong.")]
        [StringLength(500, ErrorMessage = "Noi dung tom tat toi da 500 ky tu.")]
        public string Summary { get; set; } = string.Empty;

        [Required(ErrorMessage = "Noi dung chi tiet khong duoc de trong.")]
        public string Content { get; set; } = string.Empty;

        public string? TagInput { get; set; }

        public bool IsPinned { get; set; }

        public bool ShowInTicker { get; set; } = true;

        public IFormFile? ImageFile { get; set; }

        public string? ExistingImagePath { get; set; }
    }
}
