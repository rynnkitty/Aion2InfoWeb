using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Aion2Info.Web.Data;

namespace Aion2Info.Web.Pages;

public class IndexModel : PageModel
{
    private readonly AppDbContext _db;

    public IndexModel(AppDbContext db)
    {
        _db = db;
    }

    // 최근 업로드 10건
    public List<RecentRecordViewModel> RecentRecords { get; set; } = new();

    // 주간 Top DPS 5건
    public List<TopDpsViewModel> WeeklyTopDps { get; set; } = new();

    public async Task OnGetAsync()
    {
        // 최근 업로드 10건: CombatSession 기준
        RecentRecords = await _db.CombatSessions
            .OrderByDescending(s => s.Timestamp)
            .Take(10)
            .Select(s => new RecentRecordViewModel
            {
                SessionId      = s.Id,
                Target         = s.Target,
                DungeonName    = s.DungeonName ?? "필드",
                TotalPartyDps  = s.ElapsedSeconds > 0
                    ? (long)(s.TotalPartyDamage / s.ElapsedSeconds)
                    : 0,
                ElapsedSeconds = s.ElapsedSeconds,
                Timestamp      = s.Timestamp,
            })
            .ToListAsync();

        // 주간 Top DPS: 이번 주 월요일 00:00 UTC 이후 PlayerRecord
        var weekStart = DateTime.UtcNow.Date.AddDays(-(int)DateTime.UtcNow.DayOfWeek + 1);
        WeeklyTopDps = await _db.PlayerRecords
            .Include(pr => pr.Character)
            .Include(pr => pr.CombatSession)
            .Where(pr => pr.CombatSession.Timestamp >= weekStart
                      && pr.CombatSession.ElapsedSeconds >= 1)
            .OrderByDescending(pr => pr.Dps)
            .Take(5)
            .Select(pr => new TopDpsViewModel
            {
                SessionId     = pr.CombatSessionId,
                CharacterName = pr.Character.Name,
                JobCode       = pr.Character.JobCode,
                JobName       = pr.Character.JobName,
                ServerId      = pr.Character.ServerId,
                ServerName    = pr.Character.ServerName,
                Dps           = pr.Dps,
                Target        = pr.CombatSession.Target,
                Timestamp     = pr.CombatSession.Timestamp,
            })
            .ToListAsync();
    }
}

public class RecentRecordViewModel
{
    public int SessionId        { get; set; }
    public string Target        { get; set; } = "";
    public string DungeonName   { get; set; } = "";
    public long TotalPartyDps   { get; set; }
    public double ElapsedSeconds { get; set; }
    public DateTime Timestamp   { get; set; }
}

public class TopDpsViewModel
{
    public int SessionId       { get; set; }
    public string CharacterName { get; set; } = "";
    public int JobCode         { get; set; }
    public string JobName      { get; set; } = "";
    public int ServerId        { get; set; }
    public string ServerName   { get; set; } = "";
    public long Dps            { get; set; }
    public string Target       { get; set; } = "";
    public DateTime Timestamp  { get; set; }
}
