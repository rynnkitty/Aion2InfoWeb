using System.ComponentModel.DataAnnotations;

namespace Aion2Info.Web.Dtos;

/// <summary>전투 기록 업로드 요청 본문</summary>
public class CombatRecordUploadDto
{
    /// <summary>클라이언트 세션 ID</summary>
    [Required]
    public string Id { get; set; } = string.Empty;

    /// <summary>전투 시작 시각 (ISO 8601)</summary>
    [Required]
    public DateTime Timestamp { get; set; }

    /// <summary>전투 지속 시간 (초)</summary>
    [Range(0.1, 7200)]
    public double ElapsedSeconds { get; set; }

    /// <summary>파티 전체 누적 피해량</summary>
    [Range(0, long.MaxValue)]
    public long TotalPartyDamage { get; set; }

    /// <summary>보스 이름</summary>
    [Required]
    public string Target { get; set; } = string.Empty;

    /// <summary>보스 최대 HP</summary>
    [Range(0, long.MaxValue)]
    public long TargetMaxHp { get; set; }

    /// <summary>던전 ID (nullable)</summary>
    public int? DungeonId { get; set; }

    /// <summary>던전 이름 (nullable)</summary>
    public string? DungeonName { get; set; }

    /// <summary>플레이어 목록</summary>
    [Required]
    [MinLength(1)]
    public List<PlayerUploadDto> Players { get; set; } = new();

    /// <summary>타임라인 (nullable)</summary>
    public List<TimelineUploadDto>? Timeline { get; set; }

    /// <summary>보스 디버프 목록 (nullable)</summary>
    public List<BossDebuffUploadDto>? BossDebuffs { get; set; }
}

/// <summary>플레이어 업로드 DTO</summary>
public class PlayerUploadDto
{
    [Required]
    public int EntityId { get; set; }

    [Required]
    public string Name { get; set; } = string.Empty;

    [Range(-1, 7)]
    public int JobCode { get; set; }

    [Required]
    public int ServerId { get; set; }

    public string ServerName { get; set; } = string.Empty;
    public string JobName { get; set; } = string.Empty;
    public int CombatScore { get; set; }
    public int CombatPower { get; set; }

    [Range(0, long.MaxValue)]
    public long TotalDamage { get; set; }

    [Range(0, long.MaxValue)]
    public long Dps { get; set; }

    [Range(0, long.MaxValue)]
    public long WallDps { get; set; }

    [Range(0, 100)]
    public double DamagePercent { get; set; }

    [Range(0, 100)]
    public double CritRate { get; set; }

    [Range(0, long.MaxValue)]
    public long HealTotal { get; set; }

    public bool IsUploader { get; set; }

    /// <summary>스킬 통계 목록</summary>
    public List<SkillUploadDto>? TopSkills { get; set; }

    /// <summary>버프 업타임 목록</summary>
    public List<BuffUploadDto>? BuffUptime { get; set; }
}

/// <summary>스킬 업로드 DTO</summary>
public class SkillUploadDto
{
    [Required]
    public string SkillName { get; set; } = string.Empty;

    public string SkillIconUrl { get; set; } = string.Empty;
    public string? SkillType { get; set; }
    public string? Specs { get; set; }

    public long TotalDamage { get; set; }
    public double Percent { get; set; }
    public long Dps { get; set; }
    public int HitCount { get; set; }
    public int CritCount { get; set; }
    public int BackCount { get; set; }
    public int HardHitCount { get; set; }
    public int PerfectCount { get; set; }
    public int MultiHitCount { get; set; }
    public int BlockCount { get; set; }
    public int EvadeCount { get; set; }
    public long MinDamage { get; set; }
    public long MaxDamage { get; set; }
    public long AvgDamage { get; set; }
}

/// <summary>버프 업로드 DTO</summary>
public class BuffUploadDto
{
    public int BuffId { get; set; }

    [Required]
    public string Name { get; set; } = string.Empty;

    public string IconUrl { get; set; } = string.Empty;
    public double UptimeSeconds { get; set; }
    public double UptimePercent { get; set; }
}

/// <summary>타임라인 업로드 DTO</summary>
public class TimelineUploadDto
{
    public int Second { get; set; }
    public string PlayersJson { get; set; } = "[]";
}

/// <summary>보스 디버프 업로드 DTO</summary>
public class BossDebuffUploadDto
{
    public int BuffId { get; set; }

    [Required]
    public string Name { get; set; } = string.Empty;

    public string IconUrl { get; set; } = string.Empty;
    public double UptimeSeconds { get; set; }
    public double UptimePercent { get; set; }
    public string? CasterName { get; set; }
}
