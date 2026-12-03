using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ZigZig.Cinema.Models;

public class MovieController : Controller
{
    private readonly ApplicationDbContext _context;

    public MovieController(ApplicationDbContext context)
    {
        _context = context;
    }

    // Gán đường dẫn: /Movie/Details/5
    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var movie = await _context.Movies
            .Include(m => m.Showtimes) // Lấy danh sách suất chiếu đi kèm
            .FirstOrDefaultAsync(m => m.MovieId == id);

        if (movie == null) return NotFound();

        return View(movie); // Trả về View Details.cshtml hiển thị thông tin như Ảnh 1
    }
}