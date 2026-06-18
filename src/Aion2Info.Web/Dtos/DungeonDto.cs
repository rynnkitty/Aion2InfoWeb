namespace Aion2Info.Web.Dtos;

/// <summary>던전 통계 API 응답 루트 DTO</summary>
public record DungeonStatsDto(
    int DungeonId,
    string DungeonName,
    int TotalRecords,
    double AvgClearTime,        // 초 단위
    double AvgPartyDps,
    IReadOnlyList<JobDistributionDto> JobDistribution,
    IReadOnlyList<DungeonTopRecordDto> TopRecords,
    IReadOnlyList<BossStatsDto> BossStats
);

/// <summary>던전 목록 카드용 요약 DTO</summary>
public record DungeonSummaryDto(
    int DungeonId,
    string DungeonName,
    int TotalRecords,
    double AvgClearTime,        // 초 단위
    double AvgPartyDps
);

/// <summary>직업 분포 항목</summary>
public record JobDistributionDto(
    int JobCode,
    string JobName,
    int Count,
    double Percent              // 0.0 ~ 100.0
);

/// <summary>빠른 클리어 Top 10 항목</summary>
public record DungeonTopRecordDto(
    int SessionId,
    string Target,              // 보스명
    double ElapsedSeconds,
    double PartyDps,
    DateTime Timestamp
);

/// <summary>보스별 기록 통계</summary>
public record BossStatsDto(
    string Target,
    int RecordCount,
    double AvgClearTime         // 초 단위
);
