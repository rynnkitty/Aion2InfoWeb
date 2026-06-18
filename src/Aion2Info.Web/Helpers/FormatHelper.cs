namespace Aion2Info.Web.Helpers;

/// <summary>PRD 10.4절 숫자 포맷 헬퍼 — 서버사이드 Razor 뷰용</summary>
public static class FormatHelper
{
    /// <summary>DPS/초당 피해량 — 만 단위: "520만", 1억 이상: "1.2억"</summary>
    public static string FormatDps(long value)
    {
        if (value >= 100_000_000)
            return $"{value / 100_000_000.0:0.#}억";
        if (value >= 10_000)
            return $"{value / 10_000.0:0.#}만";
        return value.ToString("N0");
    }

    /// <summary>피해량(누적) — 억 단위 우선: "24억", 만 이하는 "만" 단위</summary>
    public static string FormatDamage(long value)
    {
        if (value >= 100_000_000)
            return $"{value / 100_000_000.0:0.#}억";
        if (value >= 10_000)
            return $"{value / 10_000.0:0.#}만";
        return value.ToString("N0");
    }

    /// <summary>비율 — 소수점 1자리: "35.5%"</summary>
    public static string FormatPercent(double value) => $"{value:0.0}%";

    /// <summary>시간(초) → "3분 4초" 형식</summary>
    public static string FormatTime(double seconds)
    {
        var total = (int)seconds;
        var min = total / 60;
        var sec = total % 60;
        return min > 0 ? $"{min}분 {sec}초" : $"{sec}초";
    }

    /// <summary>double DPS 버전 (AvgPartyDps 등 double 값용)</summary>
    public static string FormatDps(double value) => FormatDps((long)value);
}
