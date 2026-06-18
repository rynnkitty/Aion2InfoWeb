using Microsoft.EntityFrameworkCore;
using Aion2Info.Web.Data;
using Aion2Info.Web.Dtos;

namespace Aion2Info.Web.Services;

public class RankingService
{
    private readonly AppDbContext _db;

    public RankingService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<RankingResponseDto> GetRankingsAsync(RankingQueryDto query)
    {
        // pageSize 상한 적용 (PRD 5.2절: 최대 100)
        query.PageSize = Math.Clamp(query.PageSize, 1, 100);
        query.Page     = Math.Max(1, query.Page);

        // 기간 필터 기준 날짜 계산 (UTC)
        DateTime? since = query.Period switch
        {
            "daily"   => DateTime.UtcNow.Date,
            "weekly"  => DateTime.UtcNow.Date.AddDays(-(int)DateTime.UtcNow.DayOfWeek + 1),
            "monthly" => new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1, 0, 0, 0, DateTimeKind.Utc),
            _         => (DateTime?)null,
        };

        // 기본 쿼리: PlayerRecord + Character + CombatSession (조회 전용이므로 AsNoTracking 적용)
        var q = _db.PlayerRecords
            .AsNoTracking()
            .Include(pr => pr.Character)
            .Include(pr => pr.CombatSession)
            .Where(pr => pr.CombatSession.ElapsedSeconds >= 1) // 즉사 전투 제외
            .AsQueryable();

        // 필터 적용
        if (query.DungeonId.HasValue)
            q = q.Where(pr => pr.CombatSession.DungeonId == query.DungeonId);
        if (!string.IsNullOrWhiteSpace(query.Target))
            q = q.Where(pr => pr.CombatSession.Target == query.Target);
        if (query.JobCode.HasValue)
            q = q.Where(pr => pr.Character.JobCode == query.JobCode);
        if (query.ServerId.HasValue)
            q = q.Where(pr => pr.Character.ServerId == query.ServerId);
        if (since.HasValue)
            q = q.Where(pr => pr.CombatSession.Timestamp >= since.Value);

        // 정렬 적용
        q = query.Metric switch
        {
            "totalDamage" => q.OrderByDescending(pr => pr.TotalDamage),
            "critRate"    => q.OrderByDescending(pr => pr.CritRate),
            _             => q.OrderByDescending(pr => pr.Dps), // 기본: dps
        };

        var total = await q.CountAsync();

        var items = await q
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync();

        // rank 번호 = (page-1)*pageSize + 순서
        int rankOffset = (query.Page - 1) * query.PageSize;

        var result = items.Select((pr, index) => new RankingItemDto
        {
            Rank           = rankOffset + index + 1,
            SessionId      = pr.CombatSessionId,
            CharacterName  = pr.Character.Name,
            ServerId       = pr.Character.ServerId,
            ServerName     = pr.Character.ServerName,
            JobCode        = pr.Character.JobCode,
            JobName        = pr.Character.JobName,
            CombatScore    = pr.Character.CombatScore,
            CombatPower    = pr.Character.CombatPower,
            Dps            = pr.Dps,
            TotalDamage    = pr.TotalDamage,
            DamagePercent  = pr.DamagePercent,
            CritRate       = pr.CritRate,
            ElapsedSeconds = pr.CombatSession.ElapsedSeconds,
            Target         = pr.CombatSession.Target,
            DungeonName    = pr.CombatSession.DungeonName ?? "필드",
            Timestamp      = pr.CombatSession.Timestamp,
        }).ToList();

        return new RankingResponseDto
        {
            Total    = total,
            Page     = query.Page,
            PageSize = query.PageSize,
            Items    = result,
        };
    }
}
