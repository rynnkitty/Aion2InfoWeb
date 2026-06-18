namespace Aion2Info.Web.Dtos;

/// <summary>전투 기록 업로드 응답</summary>
public class CombatRecordResponseDto
{
    /// <summary>생성 또는 병합된 세션 ID</summary>
    public int SessionId { get; set; }

    /// <summary>기존 세션에 병합되었는지 여부</summary>
    public bool Merged { get; set; }
}

/// <summary>에러 응답</summary>
public class ErrorResponseDto
{
    /// <summary>에러 메시지</summary>
    public string Error { get; set; } = string.Empty;
}
