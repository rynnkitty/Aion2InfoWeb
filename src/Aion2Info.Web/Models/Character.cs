namespace Aion2Info.Web.Models;

/// <summary>캐릭터 — 유니크 키: (Name, ServerId)</summary>
public class Character
{
    public int Id { get; set; }

    /// <summary>캐릭터 닉네임</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>서버 ID</summary>
    public int ServerId { get; set; }

    /// <summary>서버명</summary>
    public string ServerName { get; set; } = string.Empty;

    /// <summary>직업 코드 (0-7)</summary>
    public int JobCode { get; set; }

    /// <summary>직업명</summary>
    public string JobName { get; set; } = string.Empty;

    /// <summary>최근 전투력</summary>
    public int CombatPower { get; set; }

    /// <summary>최근 전투력 점수</summary>
    public int CombatScore { get; set; }

    /// <summary>마지막 활동 시각</summary>
    public DateTime LastSeenAt { get; set; }

    // 네비게이션 프로퍼티
    public ICollection<PlayerRecord> PlayerRecords { get; set; } = new List<PlayerRecord>();
}
