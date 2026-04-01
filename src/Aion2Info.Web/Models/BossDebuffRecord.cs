namespace Aion2Info.Web.Models;

/// <summary>보스 디버프</summary>
public class BossDebuffRecord
{
    public int Id { get; set; }

    // 외래키
    public int CombatSessionId { get; set; }
    public CombatSession CombatSession { get; set; } = null!;

    /// <summary>디버프 코드</summary>
    public int BuffId { get; set; }

    /// <summary>디버프명</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>아이콘 URL</summary>
    public string IconUrl { get; set; } = string.Empty;

    /// <summary>지속 시간 (초)</summary>
    public double UptimeSeconds { get; set; }

    /// <summary>업타임 비율 (%)</summary>
    public double UptimePercent { get; set; }

    /// <summary>시전자 이름 (nullable)</summary>
    public string? CasterName { get; set; }
}
