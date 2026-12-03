using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using ZigZig.Cinema.Models;
using ZigZig.Cinema.Models.ViewModels;

namespace ZigZig.Cinema.Controllers
{
    public class AdminController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AdminController(ApplicationDbContext context)
        {
            _context = context;
        }

        // Hàm kiểm tra quyền Admin
        private bool IsAdmin()
        {
            var role = HttpContext.Session.GetString("UserRole");
            return role == "Admin";
        }

        // ================= 1. QUẢN LÝ DANH SÁCH PHIM =================
        [HttpGet]
        public async Task<IActionResult> Movies()
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            var movies = await _context.Movies.OrderByDescending(m => m.MovieId).ToListAsync();
            return View(movies);
        }

        // ================= 2. THÊM PHIM MỚI =================
        [HttpGet]
        public IActionResult CreateMovie()
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateMovie(Movie movie)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            if (ModelState.IsValid)
            {
                _context.Movies.Add(movie);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Thêm phim mới thành công!";
                return RedirectToAction(nameof(Movies));
            }
            return View(movie);
        }

        // ================= 3. CHỈNH SỬA PHIM =================
        [HttpGet]
        public async Task<IActionResult> EditMovie(int id)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            var movie = await _context.Movies.FindAsync(id);
            if (movie == null) return NotFound();

            return View(movie);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditMovie(int id, Movie movie)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");
            if (id != movie.MovieId) return NotFound();

            if (ModelState.IsValid)
            {
                _context.Update(movie);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Cập nhật thông tin phim thành công!";
                return RedirectToAction(nameof(Movies));
            }
            return View(movie);
        }

        // ================= 4. XÓA PHIM =================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteMovie(int id)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            var movie = await _context.Movies.FindAsync(id);
            if (movie != null)
            {
                _context.Movies.Remove(movie);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Đã xóa phim thành công!";
            }
            return RedirectToAction(nameof(Movies));
        }

        // ================= 5. THÊM SUẤT CHIẾU MỚI (CREATE SHOWTIME) =================
        [HttpGet]
        public async Task<IActionResult> CreateShowtime(int? movieId)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            ViewBag.Movies = new SelectList(await _context.Movies.ToListAsync(), "MovieId", "Title", movieId);
            ViewBag.Rooms = new SelectList(await _context.Rooms.ToListAsync(), "RoomId", "RoomName");

            var now = DateTime.Now.AddHours(1);
            var model = new CreateShowtimeViewModel
            {
                Day = now.Day,
                Month = now.Month,
                Year = now.Year,
                Hour = now.Hour,
                Minute = (now.Minute / 5) * 5, // Làm tròn 5 phút
                TicketPrice = 75000
            };

            if (movieId.HasValue)
            {
                model.MovieId = movieId.Value;
            }

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateShowtime(CreateShowtimeViewModel model)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            // Đảm bảo dữ liệu ngày giờ luôn có giá trị hợp lệ
            int year = model.Year > 0 ? model.Year : DateTime.Now.Year;
            int month = (model.Month >= 1 && model.Month <= 12) ? model.Month : DateTime.Now.Month;
            int day = (model.Day >= 1 && model.Day <= 31) ? model.Day : DateTime.Now.Day;
            int hour = (model.Hour >= 0 && model.Hour <= 23) ? model.Hour : 19;
            int minute = (model.Minute >= 0 && model.Minute <= 59) ? model.Minute : 0;

            DateTime startTime;
            if (!DateTime.TryParse($"{year}-{month:D2}-{day:D2} {hour:D2}:{minute:D2}:00", out startTime))
            {
                startTime = DateTime.Now.AddHours(2); // Giá trị an toàn mặc định
            }

            if (ModelState.IsValid)
            {
                // Kiểm tra trùng lịch chiếu tại cùng phòng
                bool isConflict = await _context.Showtimes.AnyAsync(s =>
                    s.RoomId == model.RoomId &&
                    s.StartTime == startTime);

                if (isConflict)
                {
                    ModelState.AddModelError("", "Phòng chiếu này đã có suất chiếu vào khung giờ trên!");
                    ViewBag.Movies = new SelectList(await _context.Movies.ToListAsync(), "MovieId", "Title", model.MovieId);
                    ViewBag.Rooms = new SelectList(await _context.Rooms.ToListAsync(), "RoomId", "RoomName", model.RoomId);
                    return View(model);
                }

                // Lấy thông tin phim để tính thời gian kết thúc (EndTime)
                var movie = await _context.Movies.FindAsync(model.MovieId);
                int duration = movie?.Duration ?? 120; // Nếu không lấy được thì tính mặc định 120 phút

                var showtime = new Showtime
                {
                    MovieId = model.MovieId,
                    RoomId = model.RoomId,
                    StartTime = startTime,
                    EndTime = startTime.AddMinutes(duration), // Gán luôn EndTime để tránh SqlDateTime overflow
                    TicketPrice = model.TicketPrice
                };

                _context.Showtimes.Add(showtime);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "Thêm suất chiếu mới thành công!";
                return RedirectToAction(nameof(Movies));
            }

            ViewBag.Movies = new SelectList(await _context.Movies.ToListAsync(), "MovieId", "Title", model.MovieId);
            ViewBag.Rooms = new SelectList(await _context.Rooms.ToListAsync(), "RoomId", "RoomName", model.RoomId);
            return View(model);
        }
    }
}