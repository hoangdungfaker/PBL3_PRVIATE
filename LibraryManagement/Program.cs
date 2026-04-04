using LibraryManagement.Data;
using Microsoft.EntityFrameworkCore;
using LibraryManagement.Services;
using LibraryManagement.Services;



var builder = WebApplication.CreateBuilder(args);


builder.Services.AddScoped<AccountService>();
builder.Services.AddControllersWithViews();

builder.Services.AddDbContext<LibraryDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));


builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});
builder.Services.AddScoped<BookService>();
builder.Services.AddScoped<ReaderService>();
builder.Services.AddScoped<StaffService>();
builder.Services.AddScoped<LibraryCardService>();
builder.Services.AddScoped<BorrowService>();
builder.Services.AddScoped<ReportService>();
builder.Services.AddScoped<NotificationService>();
builder.Services.AddSingleton<NewsService>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseSession();
app.Use(async (context, next) =>
{
    if (context.Session.GetInt32("MaTaiKhoan") == null &&
        context.Request.Cookies.TryGetValue(SessionHelper.RememberLoginCookieName, out var rememberValue) &&
        int.TryParse(rememberValue, out var maTaiKhoan))
    {
        var accountService = context.RequestServices.GetRequiredService<AccountService>();
        var taiKhoan = await accountService.GetByIdAsync(maTaiKhoan);

        if (taiKhoan != null && taiKhoan.TrangThai == "HoatDong")
        {
            var vaiTro = taiKhoan.PhanQuyens
                .Select(pq => pq.VaiTro.TenVaiTro)
                .FirstOrDefault() ?? "DocGia";

            SessionHelper.SignIn(context, taiKhoan, vaiTro);
        }
        else
        {
            context.Response.Cookies.Delete(SessionHelper.RememberLoginCookieName);
        }
    }

    await next();
});
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Account}/{action=Login}/{id?}");

app.Run();
