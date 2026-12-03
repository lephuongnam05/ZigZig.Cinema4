using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ZigZig.Cinema.Models;

namespace ZigZig.Cinema.Controllers
{
    public class NewsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public NewsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // Kiểm tra quyền Admin
        private bool IsAdmin()
        {
            var role = HttpContext.Session.GetString("UserRole");
            return !string.IsNullOrEmpty(role) && role.Equals("Admin", StringComparison.OrdinalIgnoreCase);
        }

        // Tự động tìm MovieId nếu tiêu đề bài viết trùng hoặc chứa tên phim
        private async Task<int?> FindMatchingMovieIdAsync(string? title)
        {
            if (string.IsNullOrWhiteSpace(title)) return null;

            var cleanTitle = title.Trim().ToLower();
            var matchedMovie = await _context.Movies
                .FirstOrDefaultAsync(m => m.Title != null &&
                    (m.Title.Trim().ToLower() == cleanTitle || cleanTitle.Contains(m.Title.Trim().ToLower())));

            return matchedMovie?.MovieId;
        }

        // Tự động lấy ảnh thumbnail từ link YouTube để lưu vào cột ImageUrl
        private string? GetYouTubeThumbnail(string? trailerUrl)
        {
            if (string.IsNullOrWhiteSpace(trailerUrl)) return null;

            string videoId = string.Empty;
            var url = trailerUrl.Trim();

            if (url.Contains("watch?v="))
                videoId = url.Split("watch?v=")[1].Split('&')[0];
            else if (url.Contains("youtu.be/"))
                videoId = url.Split("youtu.be/")[1].Split('?')[0];
            else if (url.Contains("shorts/"))
                videoId = url.Split("shorts/")[1].Split('?')[0];
            else if (url.Contains("/embed/"))
                videoId = url.Split("/embed/")[1].Split('?')[0];

            return string.IsNullOrEmpty(videoId) ? null : $"https://img.youtube.com/vi/{videoId}/hqdefault.jpg";
        }

        // GET: /News (Dành cho khách xem danh sách)
        public async Task<IActionResult> Index()
        {
            var newsList = await _context.News
                .Where(n => n.IsActive)
                .OrderByDescending(n => n.CreatedDate)
                .ToListAsync();
            return View(newsList);
        }

        // GET: /News/Details/5 (Xem chi tiết tin)
        public async Task<IActionResult> Details(int id)
        {
            var news = await _context.News.FindAsync(id);
            if (news == null) return NotFound();

            // Tự động liên kết MovieId nếu bài viết chưa có
            if (news.MovieId == null)
            {
                var matchedId = await FindMatchingMovieIdAsync(news.Title);
                if (matchedId != null)
                {
                    news.MovieId = matchedId;
                    await _context.SaveChangesAsync();
                }
            }

            return View(news);
        }

        // ==========================================
        // KHU VỰC QUẢN LÝ CHO ADMIN
        // ==========================================

        // GET: /News/AdminIndex (Danh sách quản lý admin)
        public async Task<IActionResult> AdminIndex()
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            var newsList = await _context.News
                .OrderByDescending(n => n.CreatedDate)
                .ToListAsync();
            return View(newsList);
        }

        // GET: /News/Create
        public IActionResult Create()
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");
            return View();
        }

        // POST: /News/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(News news)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            if (ModelState.IsValid)
            {
                news.CreatedDate = DateTime.Now;
                news.ImageUrl = GetYouTubeThumbnail(news.TrailerUrl);

                if (news.MovieId == null)
                {
                    news.MovieId = await FindMatchingMovieIdAsync(news.Title);
                }

                _context.News.Add(news);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(AdminIndex));
            }
            return View(news);
        }

        // GET: /News/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            var news = await _context.News.FindAsync(id);
            if (news == null) return NotFound();
            return View(news);
        }

        // POST: /News/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, News news)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");
            if (id != news.NewsId) return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    var existingNews = await _context.News.FindAsync(id);
                    if (existingNews == null) return NotFound();

                    existingNews.Title = news.Title;
                    existingNews.Summary = news.Summary;
                    existingNews.Content = news.Content;
                    existingNews.IsActive = news.IsActive;
                    existingNews.TrailerUrl = news.TrailerUrl;
                    existingNews.MovieId = news.MovieId ?? await FindMatchingMovieIdAsync(news.Title);

                    var ytThumb = GetYouTubeThumbnail(news.TrailerUrl);
                    if (!string.IsNullOrEmpty(ytThumb))
                    {
                        existingNews.ImageUrl = ytThumb;
                    }

                    _context.Update(existingNews);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!_context.News.Any(e => e.NewsId == news.NewsId)) return NotFound();
                    else throw;
                }
                return RedirectToAction(nameof(AdminIndex));
            }
            return View(news);
        }

        // POST: /News/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            var news = await _context.News.FindAsync(id);
            if (news != null)
            {
                _context.News.Remove(news);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(AdminIndex));
        }
    }
}