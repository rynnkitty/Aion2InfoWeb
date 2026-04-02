using Aion2Info.Web.Data;
using Aion2Info.Web.Dtos;
using Microsoft.EntityFrameworkCore;

namespace Aion2Info.Web.Services;

/// <summary>캐릭터 프로필 조회 + 검색 서비스</summary>
public class CharacterProfileService(AppDbContext db)
{
    public async Task<CharacterProfileDto?> GetProfileAsync(string name, int serverId)
    {
        var character = await db.Characters
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Name == name && c.ServerId == serverId);

        if (character is null) return null;

        // PlayerRecord 집계
        var records = await db.PlayerRecords
            .Where(pr => pr.CharacterId == character.Id)
            .Include(pr => pr.CombatSession)
            .Include(pr => pr.SkillRecords)
            .AsNoTracking()
            .ToListAsync();

        if (records.Count == 0)
        {
            return new CharacterProfileDto(
                character.Name, character.ServerId, character.ServerName,
                character.JobCode, character.JobName,
                character.CombatPower, character.CombatScore, character.LastSeenAt,
                new CharacterStatsDto(0, 0, 0, 0, 0),
                [], [], []
            );
        }

        var stats = new CharacterStatsDto(
            TotalRecords: records.Count,
            MaxDps: records.Max(pr => pr.Dps),
            AvgDps: records.Average(pr => (double)pr.Dps),
            AvgCritRate: records.Average(pr => pr.CritRate),
            AvgDamagePercent: records.Average(pr => pr.DamagePercent)
        );

        // 많이 사용한 스킬 (전체 SkillRecord 기준 집계)
        var topSkills = records
            .SelectMany(pr => pr.SkillRecords)
            .GroupBy(sr => new { sr.SkillName, sr.SkillIconUrl })
            .Select(g => new TopSkillDto(
                g.Key.SkillName,
                g.Key.SkillIconUrl,
                g.Count(),
                g.Average(sr => sr.Percent)
            ))
            .OrderByDescending(s => s.UseCount)
            .Take(10)
            .ToList();

        // 최근 전투 기록 (최근 20건)
        var recentRecords = records
            .OrderByDescending(pr => pr.CombatSession.Timestamp)
            .Take(20)
            .Select(pr => new RecentRecordDto(
                pr.CombatSessionId,
                pr.CombatSession.Timestamp,
                pr.CombatSession.Target,
                pr.CombatSession.DungeonName,
                pr.Dps,
                pr.DamagePercent,
                pr.CombatSession.ElapsedSeconds
            ))
            .ToList();

        // 최근 30일 일별 평균 DPS
        var since = DateTime.UtcNow.Date.AddDays(-29);
        var dailyDps = records
            .Where(pr => pr.CombatSession.Timestamp >= since)
            .GroupBy(pr => DateOnly.FromDateTime(pr.CombatSession.Timestamp.Date))
            .Select(g => new DailyDpsDto(g.Key, g.Average(pr => (double)pr.Dps)))
            .OrderBy(d => d.Date)
            .ToList();

        return new CharacterProfileDto(
            character.Name, character.ServerId, character.ServerName,
            character.JobCode, character.JobName,
            character.CombatPower, character.CombatScore, character.LastSeenAt,
            stats, topSkills, recentRecords, dailyDps
        );
    }

    public async Task<IReadOnlyList<CharacterSearchResultDto>> SearchAsync(string query)
    {
        if (string.IsNullOrWhiteSpace(query))
            return [];

        return await db.Characters
            .Where(c => c.Name.Contains(query))
            .OrderBy(c => c.Name)
            .Take(10)
            .Select(c => new CharacterSearchResultDto(
                c.Name, c.ServerId, c.ServerName, c.JobCode, c.JobName
            ))
            .AsNoTracking()
            .ToListAsync();
    }
}
