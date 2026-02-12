using Game.Data;
using Game.Hubs;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// MVC
builder.Services.AddControllersWithViews();

// EF Core + PostgreSQL
builder.Services.AddDbContext<AppDbContext>(opt =>
{
    var cs = builder.Configuration.GetConnectionString("Default");

    // Production'da env majburiy bo'lsin
    if (string.IsNullOrWhiteSpace(cs))
        throw new InvalidOperationException(
            "ConnectionStrings:Default is not set. Set env var ConnectionStrings__Default.");

    opt.UseNpgsql(cs);
});

// Session (username saqlash uchun)
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(opt =>
{
    opt.Cookie.Name = ".Game.Session";
    opt.Cookie.HttpOnly = true;
    opt.Cookie.IsEssential = true;
    opt.Cookie.SameSite = SameSiteMode.Lax;
    opt.IdleTimeout = TimeSpan.FromDays(30);
});

// SignalR
builder.Services.AddSignalR();

var app = builder.Build();

// Render/Docker reverse proxy uchun
app.UseForwardedHeaders(new ForwardedHeadersOptions
{
    ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto
});

// Auto migrate (deploy paytida jadval yaratiladi)
// Muammo bo'lsa logga chiqaradi, app yiqilmaydi
try
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();
}
catch (Exception ex)
{
    app.Logger.LogError(ex, "Database migration failed.");
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

// Render TLS'ni o'zi boshqaradi. Bu middleware ba'zan warning/redirect loop qiladi.
// Shuning uchun Production'da ishlatmaymiz.
if (app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}

app.UseStaticFiles();

app.UseRouting();
app.UseSession();

// SignalR
app.MapHub<GameHub>("/hubs/game");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
