namespace Aion2Info.Web.Models;

/// <summary>버프 업타임</summary>
public class BuffRecord
{
    public int Id { get; set; }

    // 외래키
    public int PlayerRecordId { get; set; }
    public PlayerRecord PlayerRecord { get; set; } = null!;

    /// <summary>버프 코드</summary>
    public int BuffId { get; set; }

    /// <summary>버프명</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>아이콘 URL</summary>
    public string IconUrl { get; set; } = string.Empty;

    /// <summary>지속 시간 (초)</summary>
    public double UptimeSeconds { get; set; }

    /// <summary>업타임 비율 (%)</summary>
    public double UptimePercent { get; set; }
}
