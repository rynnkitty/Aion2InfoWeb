namespace Aion2Info.Web.Models;

/// <summary>전투 세션 — 한 번의 전투를 대표하는 최상위 엔티티</summary>
public class CombatSession
{
    public int Id { get; set; }

    /// <summary>클라이언트가 생성한 원본 세션 ID</summary>
    public string ClientId { get; set; } = string.Empty;

    /// <summary>전투 시작 시각 (UTC, ISO 8601)</summary>
    public DateTime Timestamp { get; set; }

    /// <summary>전투 지속 시간 (초)</summary>
    public double ElapsedSeconds { get; set; }

    /// <summary>파티 전체 누적 피해량</summary>
    public long TotalPartyDamage { get; set; }

    /// <summary>공격 대상(보스) 이름</summary>
    public string Target { get; set; } = string.Empty;

    /// <summary>보스 최대 HP</summary>
    public long TargetMaxHp { get; set; }

    /// <summary>던전 ID (nullable)</summary>
    public int? DungeonId { get; set; }

    /// <summary>던전 이름 (nullable)</summary>
    public string? DungeonName { get; set; }

    /// <summary>서버 수신 시각</summary>
    public DateTime CreatedAt { get; set; }

    // 네비게이션 프로퍼티
    public ICollection<PlayerRecord> PlayerRecords { get; set; } = new List<PlayerRecord>();
    public ICollection<TimelineEntry> TimelineEntries { get; set; } = new List<TimelineEntry>();
    public ICollection<BossDebuffRecord> BossDebuffRecords { get; set; } = new List<BossDebuffRecord>();
}
