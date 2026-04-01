namespace Aion2Info.Web.Models;

/// <summary>스킬별 통계</summary>
public class SkillRecord
{
    public int Id { get; set; }

    // 외래키
    public int PlayerRecordId { get; set; }
    public PlayerRecord PlayerRecord { get; set; } = null!;

    /// <summary>스킬명</summary>
    public string SkillName { get; set; } = string.Empty;

    /// <summary>아이콘 URL</summary>
    public string SkillIconUrl { get; set; } = string.Empty;

    /// <summary>스킬 타입: DMG / HEAL / CC (nullable)</summary>
    public string? SkillType { get; set; }

    /// <summary>특화 코드 JSON 배열 (nullable)</summary>
    public string? Specs { get; set; }

    /// <summary>스킬 총 피해량</summary>
    public long TotalDamage { get; set; }

    /// <summary>캐릭터 총 피해 대비 기여율 (%)</summary>
    public double Percent { get; set; }

    /// <summary>스킬 DPS</summary>
    public long Dps { get; set; }

    /// <summary>총 적중</summary>
    public int HitCount { get; set; }

    /// <summary>치명타</summary>
    public int CritCount { get; set; }

    /// <summary>백어택</summary>
    public int BackCount { get; set; }

    /// <summary>강타</summary>
    public int HardHitCount { get; set; }

    /// <summary>퍼펙트 히트</summary>
    public int PerfectCount { get; set; }

    /// <summary>멀티히트</summary>
    public int MultiHitCount { get; set; }

    /// <summary>차단</summary>
    public int BlockCount { get; set; }

    /// <summary>회피</summary>
    public int EvadeCount { get; set; }

    /// <summary>최소 피해</summary>
    public long MinDamage { get; set; }

    /// <summary>최대 피해</summary>
    public long MaxDamage { get; set; }

    /// <summary>평균 피해</summary>
    public long AvgDamage { get; set; }
}
