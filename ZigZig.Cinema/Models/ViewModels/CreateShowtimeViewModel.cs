using System.ComponentModel.DataAnnotations;

namespace ZigZig.Cinema.Models.ViewModels
{
    public class CreateShowtimeViewModel
    {
        [Required(ErrorMessage = "Vui lòng chọn phim")]
        public int MovieId { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn phòng chiếu")]
        public int RoomId { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn ngày")]
        public int Day { get; set; } = DateTime.Now.Day;

        [Required(ErrorMessage = "Vui lòng chọn tháng")]
        public int Month { get; set; } = DateTime.Now.Month;

        [Required(ErrorMessage = "Vui lòng chọn năm")]
        public int Year { get; set; } = DateTime.Now.Year;

        [Required(ErrorMessage = "Vui lòng chọn giờ")]
        public int Hour { get; set; } = 19;

        [Required(ErrorMessage = "Vui lòng chọn phút")]
        public int Minute { get; set; } = 0;

        [Required(ErrorMessage = "Vui lòng nhập giá vé")]
        [Range(1000, 1000000, ErrorMessage = "Giá vé từ 1,000 đến 1,000,000 VNĐ")]
        public decimal TicketPrice { get; set; } = 75000;

        // Thuộc tính ghép tự động các ô dropdown thành DateTime hoàn chỉnh
        public DateTime StartTime => new DateTime(Year, Month, Day, Hour, Minute, 0);
    }
}