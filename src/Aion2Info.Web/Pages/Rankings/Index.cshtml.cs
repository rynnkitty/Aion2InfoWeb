using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Aion2Info.Web.Data;
using Aion2Info.Web.Dtos;
using Aion2Info.Web.Services;

namespace Aion2Info.Web.Pages.Rankings;

public class IndexModel : PageModel
{
    private readonly RankingService _rankingService;
    private readonly AppDbContext _db;

    public IndexModel(RankingService rankingService, AppDbContext db)
    {
        _rankingService = rankingService;
        _db = db;
    }

    // 필터 파라미터 (쿼리스트링 바인딩)
    [BindProperty(SupportsGet = true)] public int?    DungeonId { get; set; }
    [BindProperty(SupportsGet = true)] public string? Target    { get; set; }
    [BindProperty(SupportsGet = true)] public int?    JobCode   { get; set; }
    [BindProperty(SupportsGet = true)] public int?    ServerId  { get; set; }
    [BindProperty(SupportsGet = true)] public string  Metric    { get; set; } = "dps";
    [BindProperty(SupportsGet = true)] public string  Period      { get; set; } = "all";
    [BindProperty(SupportsGet = true)] public int     CurrentPage { get; set; } = 1;

    // 결과
    public RankingResponseDto Rankings { get; set; } = new();

    // 필터 드롭다운용 데이터
    public List<(int Id, string Name)> Dungeons    { get; set; } = new();
    public List<string>                BossTargets { get; set; } = new();
    public List<(int Id, string Name)> Servers     { get; set; } = new();

    // 직업 목록 (직업 토글 버튼용)
    public static readonly (int Code, string Name)[] Jobs =
    {
        (0, "검성"), (1, "궁성"), (2, "마도성"), (3, "살성"),
        (4, "정령성"), (5, "성직자"), (6, "성악사"), (7, "투사"),
    };

    public int TotalPages => Rankings.PageSize > 0
        ? (int)Math.Ceiling((double)Rankings.Total / Rankings.PageSize)
        : 1;

    public int PageNum => CurrentPage;

    public async Task OnGetAsync()
    {
        // 던전 드롭다운 데이터
        Dungeons = await _db.CombatSessions
            .Where(s => s.DungeonId != null)
            .Select(s => new { s.DungeonId, s.DungeonName })
            .Distinct()
            .OrderBy(x => x.DungeonName)
            .Select(x => ValueTuple.Create(x.DungeonId!.Value, x.DungeonName ?? "알 수 없음"))
            .ToListAsync();

        // 선택된 던전의 보스 목록
        if (DungeonId.HasValue)
        {
            BossTargets = await _db.CombatSessions
                .Where(s => s.DungeonId == DungeonId)
                .Select(s => s.Target)
                .Distinct()
                .OrderBy(t => t)
                .ToListAsync();
        }

        // 서버 목록
        Servers = await _db.Characters
            .Select(c => new { c.ServerId, c.ServerName })
            .Distinct()
            .OrderBy(x => x.ServerName)
            .Select(x => ValueTuple.Create(x.ServerId, x.ServerName))
            .ToListAsync();

        // 랭킹 데이터 조회
        var query = new RankingQueryDto
        {
            DungeonId = DungeonId,
            Target    = Target,
            JobCode   = JobCode,
            ServerId  = ServerId,
            Metric    = Metric,
            Period    = Period,
            Page      = CurrentPage,
            PageSize  = 50,
        };

        Rankings = await _rankingService.GetRankingsAsync(query);
    }
}
