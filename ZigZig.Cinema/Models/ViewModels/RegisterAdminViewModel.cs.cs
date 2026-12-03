using System.ComponentModel.DataAnnotations;

namespace ZigZig.Cinema.Models.ViewModels
{
    public class RegisterAdminViewModel
    {
        [Required(ErrorMessage = "Vui lòng nhập họ và tên")]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng nhập Email")]
        [EmailAddress(ErrorMessage = "Email không hợp lệ")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng nhập mật khẩu")]
        [MinLength(6, ErrorMessage = "Mật khẩu tối thiểu 6 ký tự")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng xác nhận mật khẩu")]
        [DataType(DataType.Password)]
        [Compare("Password", ErrorMessage = "Mật khẩu xác nhận không khớp")]
        public string ConfirmPassword { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng nhập số điện thoại")]
        [Phone(ErrorMessage = "Số điện thoại không hợp lệ")]
        public string PhoneNumber { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng nhập số CCCD")]
        [StringLength(12, MinimumLength = 12, ErrorMessage = "Số CCCD phải đủ 12 chữ số")]
        [RegularExpression(@"^[0-9]{12}$", ErrorMessage = "CCCD chỉ bao gồm các chữ số")]
        public string IdentityCard { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng chọn ngày")]
        public int Day { get; set; } = 1;

        [Required(ErrorMessage = "Vui lòng chọn tháng")]
        public int Month { get; set; } = 1;

        [Required(ErrorMessage = "Vui lòng chọn năm")]
        public int Year { get; set; } = 2005;

        [Required(ErrorMessage = "Vui lòng chọn giới tính")]
        public string Gender { get; set; } = "Nam";

        [Required(ErrorMessage = "Vui lòng nhập địa chỉ")]
        public string Address { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng nhập mã xác thực đăng ký Admin")]
        public string AdminSecretKey { get; set; } = string.Empty;
        public DateOnly DateOfBirth => new DateOnly(Year, Month, Day);
    }
}