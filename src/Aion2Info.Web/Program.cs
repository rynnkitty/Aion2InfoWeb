using Microsoft.EntityFrameworkCore;
using Aion2Info.Web.Data;

var builder = WebApplication.CreateBuilder(args);

// Kestrel 요청 크기 제한 (30MB — 대형 전투 데이터 허용)
builder.WebHost.ConfigureKestrel(options =>
{
    options.Limits.MaxRequestBodySize = 30_000_000;
});

// SQLite 연결
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? "Data Source=aion2info.db";

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(connectionString));

var app = builder.Build();

// SQLite WAL 모드 활성화 + DB 마이그레이션 적용
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();
    db.Database.ExecuteSqlRaw("PRAGMA journal_mode=WAL;");
}

app.MapGet("/", () => "Aion2Info API is running.");

app.Run();
