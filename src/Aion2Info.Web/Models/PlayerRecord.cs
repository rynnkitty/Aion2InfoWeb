namespace Aion2Info.Web.Models;

/// <summary>플레이어별 전투 기록</summary>
public class PlayerRecord
{
    public int Id { get; set; }

    // 외래키
    public int CombatSessionId { get; set; }
    public CombatSession CombatSession { get; set; } = null!;

    public int CharacterId { get; set; }
    public Character Character { get; set; } = null!;

    /// <summary>총 피해량</summary>
    public long TotalDamage { get; set; }

    /// <summary>게임 시간 기준 DPS</summary>
    public long Dps { get; set; }

    /// <summary>실제 시간 기준 DPS</summary>
    public long WallDps { get; set; }

    /// <summary>파티 기여율 (%)</summary>
    public double DamagePercent { get; set; }

    /// <summary>치명타율 (%)</summary>
    public double CritRate { get; set; }

    /// <summary>총 힐량</summary>
    public long HealTotal { get; set; }

    /// <summary>업로더 여부</summary>
    public bool IsUploader { get; set; }

    /// <summary>전투 시점 전투력</summary>
    public int CombatPower { get; set; }

    /// <summary>전투 시점 전투력 점수</summary>
    public int CombatScore { get; set; }

    // 네비게이션 프로퍼티
    public ICollection<SkillRecord> SkillRecords { get; set; } = new List<SkillRecord>();
    public ICollection<BuffRecord> BuffRecords { get; set; } = new List<BuffRecord>();
}
