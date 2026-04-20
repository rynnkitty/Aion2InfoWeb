namespace Aion2Info.Web.Models;

/// <summary>초별 DPS 타임라인</summary>
public class TimelineEntry
{
    public int Id { get; set; }

    // 외래키
    public int CombatSessionId { get; set; }
    public CombatSession CombatSession { get; set; } = null!;

    /// <summary>전투 시작으로부터 N번째 초</summary>
    public int Second { get; set; }

    /// <summary>해당 초의 플레이어별 피해 JSON</summary>
    public string PlayersJson { get; set; } = "[]";
}
