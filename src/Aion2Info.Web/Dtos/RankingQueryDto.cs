namespace Aion2Info.Web.Dtos;

/// <summary>GET /api/rankings 쿼리 파라미터 (PRD 5.2절)</summary>
public class RankingQueryDto
{
    public int?    DungeonId { get; set; }
    public string? Target    { get; set; }
    public int?    JobCode   { get; set; }
    public int?    ServerId  { get; set; }

    /// <summary>정렬 기준: dps(기본) / totalDamage / critRate</summary>
    public string Metric   { get; set; } = "dps";

    /// <summary>기간 필터: all(기본) / daily / weekly / monthly</summary>
    public string Period   { get; set; } = "all";

    public int Page     { get; set; } = 1;
    public int PageSize { get; set; } = 50;
}

/// <summary>랭킹 항목 응답 DTO (PRD 5.2절)</summary>
public class RankingItemDto
{
    public int    Rank           { get; set; }
    public int    SessionId      { get; set; }
    public string CharacterName  { get; set; } = "";
    public int    ServerId       { get; set; }
    public string ServerName     { get; set; } = "";
    public int    JobCode        { get; set; }
    public string JobName        { get; set; } = "";
    public int    CombatScore    { get; set; }
    public int    CombatPower    { get; set; }
    public long   Dps            { get; set; }
    public long   TotalDamage    { get; set; }
    public double DamagePercent  { get; set; }
    public double CritRate       { get; set; }
    public double ElapsedSeconds { get; set; }
    public string Target         { get; set; } = "";
    public string DungeonName    { get; set; } = "";
    public DateTime Timestamp    { get; set; }
}

/// <summary>랭킹 페이지네이션 응답 래퍼</summary>
public class RankingResponseDto
{
    public int Total    { get; set; }
    public int Page     { get; set; }
    public int PageSize { get; set; }
    public List<RankingItemDto> Items { get; set; } = new();
}
