using Aion2Info.Web.Data;
using Aion2Info.Web.Dtos;
using Microsoft.EntityFrameworkCore;

namespace Aion2Info.Web.Services;

/// <summary>던전 통계 집계 서비스</summary>
public class DungeonService(AppDbContext db)
{
    /// <summary>던전 목록 — DungeonId별 카드 데이터 반환</summary>
    public async Task<IReadOnlyList<DungeonSummaryDto>> GetDungeonListAsync()
    {
        var grouped = await db.CombatSessions
            .Where(s => s.DungeonId != null)
            .AsNoTracking()
            .GroupBy(s => new { s.DungeonId, s.DungeonName })
            .Select(g => new DungeonSummaryDto(
                g.Key.DungeonId!.Value,
                g.Key.DungeonName ?? "알 수 없음",
                g.Count(),
                g.Average(s => s.ElapsedSeconds),
                g.Average(s => s.ElapsedSeconds > 0 ? (double)s.TotalPartyDamage / s.ElapsedSeconds : 0)
            ))
            .OrderBy(d => d.DungeonName)
            .ToListAsync();

        return grouped;
    }

    /// <summary>던전 상세 통계 반환. DungeonId 없으면 null 반환.</summary>
    public async Task<DungeonStatsDto?> GetDungeonStatsAsync(int dungeonId)
    {
        var sessions = await db.CombatSessions
            .Where(s => s.DungeonId == dungeonId)
            .Include(s => s.PlayerRecords)
                .ThenInclude(pr => pr.Character)
            .AsNoTracking()
            .ToListAsync();

        if (sessions.Count == 0) return null;

        var dungeonName = sessions[0].DungeonName ?? "알 수 없음";
        var avgClearTime = sessions.Average(s => s.ElapsedSeconds);
        var avgPartyDps = sessions.Average(s =>
            s.ElapsedSeconds > 0 ? (double)s.TotalPartyDamage / s.ElapsedSeconds : 0);

        // 직업 분포
        var allPlayers = sessions.SelectMany(s => s.PlayerRecords).ToList();
        var totalPlayerCount = allPlayers.Count;

        var jobDistribution = allPlayers
            .GroupBy(pr => new { pr.Character.JobCode, pr.Character.JobName })
            .Select(g => new JobDistributionDto(
                g.Key.JobCode,
                g.Key.JobName,
                g.Count(),
                totalPlayerCount > 0 ? Math.Round(g.Count() * 100.0 / totalPlayerCount, 1) : 0
            ))
            .OrderByDescending(j => j.Count)
            .ToList();

        // Top 10 기록 (빠른 클리어 기준)
        var topRecords = sessions
            .Where(s => s.ElapsedSeconds > 0)
            .OrderBy(s => s.ElapsedSeconds)
            .Take(10)
            .Select(s => new DungeonTopRecordDto(
                s.Id,
                s.Target,
                s.ElapsedSeconds,
                (double)s.TotalPartyDamage / s.ElapsedSeconds,
                s.Timestamp
            ))
            .ToList();

        // 보스별 기록 통계
        var bossStats = sessions
            .GroupBy(s => s.Target)
            .Select(g => new BossStatsDto(
                g.Key,
                g.Count(),
                g.Average(s => s.ElapsedSeconds)
            ))
            .OrderByDescending(b => b.RecordCount)
            .ToList();

        return new DungeonStatsDto(
            dungeonId,
            dungeonName,
            sessions.Count,
            avgClearTime,
            avgPartyDps,
            jobDistribution,
            topRecords,
            bossStats
        );
    }
}
