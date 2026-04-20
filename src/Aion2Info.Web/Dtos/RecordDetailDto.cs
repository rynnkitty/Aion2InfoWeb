namespace Aion2Info.Web.Dtos;

public record RecordDetailDto(
    int Id,
    DateTime Timestamp,
    double ElapsedSeconds,
    long TotalPartyDamage,
    string Target,
    long TargetMaxHp,
    int? DungeonId,
    string? DungeonName,
    IReadOnlyList<PlayerDetailDto> Players,
    IReadOnlyList<BossDebuffDto> BossDebuffs
);

public record PlayerDetailDto(
    string CharacterName,
    int ServerId,
    string ServerName,
    int JobCode,
    string JobName,
    int CombatPower,
    int CombatScore,
    long TotalDamage,
    long Dps,
    long WallDps,
    double DamagePercent,
    double CritRate,
    long HealTotal,
    bool IsUploader,
    IReadOnlyList<SkillDetailDto> Skills,
    IReadOnlyList<BuffUptimeDto> BuffUptime
);

public record SkillDetailDto(
    string Name,
    string IconUrl,
    string? SkillType,
    IReadOnlyList<int> Specs,
    long TotalDamage,
    double Percent,
    long Dps,
    int HitCount,
    int CritCount,
    int BackCount,
    int HardHitCount,
    int PerfectCount,
    int MultiHitCount,
    int BlockCount,
    int EvadeCount,
    long MinDamage,
    long MaxDamage,
    long AvgDamage
);

public record BuffUptimeDto(
    int BuffId,
    string Name,
    string IconUrl,
    double UptimeSeconds,
    double UptimePercent
);

public record BossDebuffDto(
    int BuffId,
    string Name,
    string IconUrl,
    string? CasterName,
    double UptimeSeconds,
    double UptimePercent
);
