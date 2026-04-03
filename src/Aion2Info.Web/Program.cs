using Microsoft.EntityFrameworkCore;
using Aion2Info.Web.Data;
using Aion2Info.Web.Endpoints;
using Aion2Info.Web.Services;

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

// 서비스 등록
builder.Services.AddScoped<CombatMergeService>();
builder.Services.AddScoped<RankingService>();
builder.Services.AddScoped<RecordDetailService>();
builder.Services.AddScoped<TimelineService>();
builder.Services.AddScoped<CharacterProfileService>();
builder.Services.AddScoped<DungeonService>();

// Razor Pages 등록
builder.Services.AddRazorPages();

// CORS 정책 — Aion2DPSViewer 클라이언트 허용 (PRD 9.3절)
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAion2Client", policy =>
    {
        policy
            .WithOrigins(
                "http://localhost:3000",        // 개발용
                "https://aion2info.example.com" // 프로덕션 (실제 도메인으로 교체)
            )
            .WithMethods("POST", "OPTIONS")
            .WithHeaders("Content-Type", "Authorization");
    });
});

var app = builder.Build();

// SQLite DB 초기화 — 테스트 환경은 EnsureCreated, 그 외는 Migrate
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    if (app.Environment.IsEnvironment("Testing"))
        db.Database.EnsureCreated();
    else
        db.Database.Migrate();
    db.Database.ExecuteSqlRaw("PRAGMA journal_mode=WAL;");
}

app.UseCors();

app.MapRazorPages();
app.MapRecordsEndpoints();
app.MapRankingsEndpoints();
app.MapCharacterEndpoints();
app.MapDungeonEndpoints();

app.Run();

// 통합 테스트에서 WebApplicationFactory<Program> 사용을 위한 선언
public partial class Program { }
