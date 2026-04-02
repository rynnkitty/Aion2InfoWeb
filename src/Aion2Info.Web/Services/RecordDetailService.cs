using System.Text.Json;
using Aion2Info.Web.Data;
using Aion2Info.Web.Dtos;
using Aion2Info.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace Aion2Info.Web.Services;

/// <summary>전투 상세 조회 서비스</summary>
public class RecordDetailService(AppDbContext db)
{
    public async Task<RecordDetailDto?> GetRecordDetailAsync(int sessionId)
    {
        var session = await db.CombatSessions
            .Include(s => s.PlayerRecords)
                .ThenInclude(p => p.Character)
            .Include(s => s.PlayerRecords)
                .ThenInclude(p => p.SkillRecords)
            .Include(s => s.PlayerRecords)
                .ThenInclude(p => p.BuffRecords)
            .Include(s => s.BossDebuffRecords)
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == sessionId);

        if (session is null) return null;

        return MapToDto(session);
    }

    private static RecordDetailDto MapToDto(CombatSession s) => new(
        Id: s.Id,
        Timestamp: s.Timestamp,
        ElapsedSeconds: s.ElapsedSeconds,
        TotalPartyDamage: s.TotalPartyDamage,
        Target: s.Target,
        TargetMaxHp: s.TargetMaxHp,
        DungeonId: s.DungeonId,
        DungeonName: s.DungeonName,
        Players: s.PlayerRecords.OrderByDescending(p => p.Dps).Select(MapPlayer).ToList(),
        BossDebuffs: s.BossDebuffRecords.Select(MapDebuff).ToList()
    );

    private static PlayerDetailDto MapPlayer(PlayerRecord p) => new(
        CharacterName: p.Character.Name,
        ServerId: p.Character.ServerId,
        ServerName: p.Character.ServerName,
        JobCode: p.Character.JobCode,
        JobName: p.Character.JobName,
        CombatPower: p.CombatPower,
        CombatScore: p.CombatScore,
        TotalDamage: p.TotalDamage,
        Dps: p.Dps,
        WallDps: p.WallDps,
        DamagePercent: p.DamagePercent,
        CritRate: p.CritRate,
        HealTotal: p.HealTotal,
        IsUploader: p.IsUploader,
        Skills: p.SkillRecords.OrderByDescending(sk => sk.TotalDamage).Select(MapSkill).ToList(),
        BuffUptime: p.BuffRecords.OrderByDescending(b => b.UptimePercent).Select(MapBuff).ToList()
    );

    private static SkillDetailDto MapSkill(SkillRecord sk) => new(
        Name: sk.SkillName,
        IconUrl: sk.SkillIconUrl,
        SkillType: sk.SkillType,
        Specs: string.IsNullOrEmpty(sk.Specs)
            ? []
            : JsonSerializer.Deserialize<List<int>>(sk.Specs) ?? [],
        TotalDamage: sk.TotalDamage,
        Percent: sk.Percent,
        Dps: sk.Dps,
        HitCount: sk.HitCount,
        CritCount: sk.CritCount,
        BackCount: sk.BackCount,
        HardHitCount: sk.HardHitCount,
        PerfectCount: sk.PerfectCount,
        MultiHitCount: sk.MultiHitCount,
        BlockCount: sk.BlockCount,
        EvadeCount: sk.EvadeCount,
        MinDamage: sk.MinDamage,
        MaxDamage: sk.MaxDamage,
        AvgDamage: sk.AvgDamage
    );

    private static BuffUptimeDto MapBuff(BuffRecord b) => new(
        BuffId: b.BuffId,
        Name: b.Name,
        IconUrl: b.IconUrl,
        UptimeSeconds: b.UptimeSeconds,
        UptimePercent: b.UptimePercent
    );

    private static BossDebuffDto MapDebuff(BossDebuffRecord d) => new(
        BuffId: d.BuffId,
        Name: d.Name,
        IconUrl: d.IconUrl,
        CasterName: d.CasterName,
        UptimeSeconds: d.UptimeSeconds,
        UptimePercent: d.UptimePercent
    );
}
