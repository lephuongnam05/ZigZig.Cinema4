
using Microsoft.EntityFrameworkCore;
using ZigZig.Cinema.Models;
using ZigZig.Cinema.Services;
var builder = WebApplication.CreateBuilder(args);

// 1. Thêm Dịch vụ Controllers & Views
builder.Services.AddControllersWithViews();

// 2. Lấy chuỗi kết nối từ appsettings.json và Đăng ký DbContext với SQL Server
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));

// 3. Đăng ký Session (quản lý đăng nhập và trạng thái giữ ghế)
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

// 4. Đăng ký HttpContextAccessor
builder.Services.AddHttpContextAccessor();

builder.Services.AddTransient<IEmailService, EmailService>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

// Bật Middleware Session
app.UseSession();

app.UseAuthorization();

// Routing mặc định cho Controller & Action
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();