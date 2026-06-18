namespace Aion2Info.Web.Dtos;

public record CharacterProfileDto(
    string Name,
    int ServerId,
    string ServerName,
    int JobCode,
    string JobName,
    int CombatPower,
    int CombatScore,
    DateTime LastSeenAt,
    CharacterStatsDto Stats,
    IReadOnlyList<TopSkillDto> TopSkills,
    IReadOnlyList<RecentRecordDto> RecentRecords,
    IReadOnlyList<DailyDpsDto> DailyDpsTrend
);

public record CharacterStatsDto(
    int TotalRecords,
    long MaxDps,
    double AvgDps,
    double AvgCritRate,
    double AvgDamagePercent
);

public record TopSkillDto(
    string SkillName,
    string SkillIconUrl,
    int UseCount,
    double AvgPercent
);

public record RecentRecordDto(
    int SessionId,
    DateTime Timestamp,
    string Target,
    string? DungeonName,
    long Dps,
    double DamagePercent,
    double ElapsedSeconds
);

public record DailyDpsDto(
    DateOnly Date,
    double AvgDps
);

public record CharacterSearchResultDto(
    string Name,
    int ServerId,
    string ServerName,
    int JobCode,
    string JobName
);
