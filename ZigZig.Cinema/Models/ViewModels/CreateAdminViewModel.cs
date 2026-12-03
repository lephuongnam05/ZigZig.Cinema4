using System.ComponentModel.DataAnnotations;

namespace ZigZig.Cinema.Models.ViewModels
{
    public class CreateAdminViewModel
    {
        [Required(ErrorMessage = "Vui lòng nhập họ và tên")]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng nhập Email")]
        [EmailAddress(ErrorMessage = "Email không hợp lệ")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng nhập mật khẩu")]
        [MinLength(6, ErrorMessage = "Mật khẩu ít nhất 6 ký tự")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng nhập số điện thoại")]
        [Phone(ErrorMessage = "Số điện thoại không hợp lệ")]
        public string PhoneNumber { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng chọn ngày sinh")]
        [DataType(DataType.Date)]
        public DateOnly? DateOfBirth { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập số CCCD")]
        [StringLength(12, MinimumLength = 12, ErrorMessage = "Số CCCD phải đủ 12 chữ số")]
        [RegularExpression(@"^[0-9]{12}$", ErrorMessage = "CCCD chỉ bao gồm chữ số")]
        public string IdentityCard { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng nhập địa chỉ liên hệ")]
        public string Address { get; set; } = string.Empty;
    }
}