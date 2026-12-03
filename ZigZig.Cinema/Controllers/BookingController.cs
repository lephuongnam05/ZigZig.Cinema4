using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ZigZig.Cinema.Models;

namespace ZigZig.Cinema.Controllers
{
    public class BookingController : Controller
    {
        private readonly ApplicationDbContext _context;

        public BookingController(ApplicationDbContext context)
        {
            _context = context;
        }

        // Ràng buộc kiểm tra đăng nhập
        private bool IsLoggedIn()
        {
            return HttpContext.Session.GetInt32("UserId") != null
                || !string.IsNullOrEmpty(HttpContext.Session.GetString("UserName"));
        }

        // Hàm phụ trợ: Tính tổng tiền có áp dụng giảm 10% cho mỗi cặp 2 ghế kế nhau trên cùng 1 hàng (VD: A1-A2)
        private decimal CalculateTotalWithCoupleDiscount(List<string> seatCodes, decimal ticketPrice)
        {
            decimal subTotal = seatCodes.Count * ticketPrice;

            var rowGroups = seatCodes
                .Where(s => !string.IsNullOrWhiteSpace(s) && s.Length >= 2)
                .GroupBy(s => s[0])
                .ToDictionary(
                    g => g.Key,
                    g => g.Select(s => int.Parse(s.Substring(1))).OrderBy(n => n).ToList()
                );

            int adjacentPairs = 0;
            foreach (var nums in rowGroups.Values)
            {
                int i = 0;
                while (i < nums.Count - 1)
                {
                    if (nums[i + 1] == nums[i] + 1)
                    {
                        adjacentPairs++;
                        i += 2; // Mỗi cặp 2 ghế liền kề được giảm 10%
                    }
                    else
                    {
                        i++;
                    }
                }
            }

            decimal discount = Math.Round(adjacentPairs * (2 * ticketPrice) * 0.10m, 0);
            return subTotal - discount;
        }

        // Hàm phụ trợ: Lấy danh sách ghế đã thanh toán thành công của một suất chiếu
        private async Task<List<string>> GetBookedSeatsAsync(int showtimeId)
        {
            var bookedSeatStrings = await _context.Bookings
                .Where(b => b.ShowtimeId == showtimeId && b.Status == "SUCCESS")
                .Select(b => b.Seats)
                .ToListAsync();

            return bookedSeatStrings
                .Where(s => !string.IsNullOrWhiteSpace(s))
                .SelectMany(s => s.Split(',', StringSplitOptions.RemoveEmptyEntries))
                .Select(s => s.Trim())
                .Distinct()
                .ToList();
        }

        // GET: /Booking/SelectShowtime?movieId=5
        [HttpGet]
        public async Task<IActionResult> SelectShowtime(int movieId)
        {
            if (!IsLoggedIn())
            {
                TempData["Error"] = "Vui lòng đăng nhập tài khoản để đặt vé!";
                return RedirectToAction("Login", "Account");
            }

            var movie = await _context.Movies.FirstOrDefaultAsync(m => m.MovieId == movieId);
            if (movie == null)
            {
                return NotFound();
            }

            var showtimes = await _context.Showtimes
                .Include(s => s.Movie)
                .Include(s => s.Room)
                .Where(s => s.MovieId == movieId && s.StartTime >= DateTime.Now)
                .OrderBy(s => s.StartTime)
                .ToListAsync();

            ViewBag.Movie = movie;

            return View(showtimes);
        }

        // GET: /Booking/SelectSeats?showtimeId=1
        [HttpGet]
        public async Task<IActionResult> SelectSeats(int showtimeId)
        {
            if (!IsLoggedIn())
            {
                TempData["Error"] = "Vui lòng đăng nhập tài khoản để chọn ghế!";
                return RedirectToAction("Login", "Account");
            }

            var showtime = await _context.Showtimes
                .Include(s => s.Movie)
                .Include(s => s.Room)
                .FirstOrDefaultAsync(s => s.ShowtimeId == showtimeId);

            if (showtime == null)
            {
                return NotFound();
            }

            // Truyền danh sách ghế đã đặt (Status == "SUCCESS") để tô màu đỏ và khóa chọn
            ViewBag.BookedSeats = await GetBookedSeatsAsync(showtimeId);

            return View(showtime);
        }

        // POST: /Booking/Checkout
        [HttpPost]
        public async Task<IActionResult> Checkout(int showtimeId, string selectedSeats)
        {
            if (!IsLoggedIn())
            {
                TempData["Error"] = "Vui lòng đăng nhập tài khoản để thanh toán!";
                return RedirectToAction("Login", "Account");
            }

            if (string.IsNullOrEmpty(selectedSeats))
            {
                return RedirectToAction("SelectSeats", new { showtimeId = showtimeId });
            }

            var showtime = await _context.Showtimes
                .Include(s => s.Movie)
                .Include(s => s.Room)
                .FirstOrDefaultAsync(s => s.ShowtimeId == showtimeId);

            if (showtime == null) return NotFound();

            var seatList = selectedSeats
                .Split(',', StringSplitOptions.RemoveEmptyEntries)
                .Select(s => s.Trim())
                .ToList();

            ViewBag.Showtime = showtime;
            ViewBag.SelectedSeats = seatList;
            ViewBag.TotalPrice = CalculateTotalWithCoupleDiscount(seatList, showtime.TicketPrice);

            return View();
        }

        // POST: /Booking/ConfirmPayment
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ConfirmPayment(int showtimeId, string selectedSeats, string paymentMethod)
        {
            if (!IsLoggedIn())
            {
                TempData["Error"] = "Phiên đăng nhập đã hết hạn, vui lòng đăng nhập lại!";
                return RedirectToAction("Login", "Account");
            }

            if (string.IsNullOrEmpty(selectedSeats))
            {
                return RedirectToAction("SelectSeats", new { showtimeId = showtimeId });
            }

            var showtime = await _context.Showtimes
                .Include(s => s.Movie)
                .Include(s => s.Room)
                .FirstOrDefaultAsync(s => s.ShowtimeId == showtimeId);

            if (showtime == null) return NotFound();

            var seatList = selectedSeats
                .Split(',', StringSplitOptions.RemoveEmptyEntries)
                .Select(s => s.Trim())
                .ToList();

            // Kiểm tra chặn trường hợp có người khác vừa thanh toán trùng ghế
            var alreadyBooked = await GetBookedSeatsAsync(showtimeId);
            if (seatList.Any(seat => alreadyBooked.Contains(seat)))
            {
                TempData["Error"] = "Một hoặc nhiều ghế bạn chọn đã có người đặt trước. Vui lòng chọn lại!";
                return RedirectToAction("SelectSeats", new { showtimeId = showtimeId });
            }

            int? userId = HttpContext.Session.GetInt32("UserId");

            var booking = new Booking
            {
                ShowtimeId = showtimeId,
                UserId = userId,
                Seats = string.Join(", ", seatList),
                TotalAmount = CalculateTotalWithCoupleDiscount(seatList, showtime.TicketPrice),
                PaymentMethod = string.IsNullOrEmpty(paymentMethod) ? "BANK" : paymentMethod,
                BookingTime = DateTime.Now,
                Status = "SUCCESS"
            };

            _context.Bookings.Add(booking);
            await _context.SaveChangesAsync();

            return RedirectToAction("BookingSuccess", new { bookingId = booking.BookingId });
        }

        // GET: /Booking/BookingSuccess?bookingId=1
        [HttpGet]
        public async Task<IActionResult> BookingSuccess(int bookingId)
        {
            if (!IsLoggedIn())
            {
                return RedirectToAction("Login", "Account");
            }

            var booking = await _context.Bookings
                .Include(b => b.Showtime)
                    .ThenInclude(s => s.Movie)
                .Include(b => b.Showtime)
                    .ThenInclude(s => s.Room)
                .FirstOrDefaultAsync(b => b.BookingId == bookingId);

            if (booking == null) return NotFound();

            return View(booking);
        }// GET: /Booking/MyBookings (Danh sách vé đã đặt của tài khoản đang đăng nhập)
        [HttpGet]
        public async Task<IActionResult> MyBookings()
        {
            if (!IsLoggedIn())
            {
                TempData["Error"] = "Vui lòng đăng nhập tài khoản để xem vé đã đặt!";
                string returnUrl = HttpContext.Request.Path + HttpContext.Request.QueryString;
                return RedirectToAction("Login", "Account", new { returnUrl = returnUrl });
            }

            int? userId = HttpContext.Session.GetInt32("UserId") ?? HttpContext.Session.GetInt32("UserID");
            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var myBookings = await _context.Bookings
                .Include(b => b.Showtime)
                    .ThenInclude(s => s.Movie)
                .Include(b => b.Showtime)
                    .ThenInclude(s => s.Room)
                .Where(b => b.UserId == userId)
                .OrderByDescending(b => b.BookingTime)
                .ToListAsync();

            return View(myBookings);
        }
    }
}