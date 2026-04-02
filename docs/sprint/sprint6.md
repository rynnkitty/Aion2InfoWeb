# Sprint 6: 던전 통계 + 숫자 포맷팅 + 마무리 구현 계획

> **For Claude:** REQUIRED SUB-SKILL: karpathy-guidelines를 준수하여 각 Task를 구현하세요.

**Goal:** GET /api/dungeons/{dungeonId}/stats API 구현, 던전 목록/상세 페이지 구현, 숫자 포맷팅을 전 페이지에 통일 적용하여 Phase 3(MVP)를 완성한다.

**Architecture:** 기존 Minimal API 확장 메서드 패턴(`MapXxxEndpoints`)으로 던전 엔드포인트를 추가하고, `DungeonService`로 집계 쿼리를 분리한다. 던전 목록/상세는 Razor Pages SSR로 구현하며, 직업 분포 도넛 차트는 Chart.js로 렌더링한다. 숫자 포맷팅은 C# 헬퍼 클래스와 기존 `utils.js`를 모든 Razor 페이지에 일관되게 적용한다.

**Tech Stack:** ASP.NET Core 8.0 Minimal API, Razor Pages, EF Core + SQLite, Chart.js, Bootstrap 5 다크 테마, xUnit 통합 테스트

**Sprint 기간:** 6주차 (2026-04-10 ~ 2026-04-16)

**브랜치:** `sprint6` (sprint5에서 분기됨)

---

## 스프린트 목표

| # | 목표 | 우선순위 |
|---|------|----------|
| 1 | GET /api/dungeons/{dungeonId}/stats 엔드포인트 구현 | Must Have |
| 2 | 던전 목록 페이지 (`/dungeons`) 구현 | Must Have |
| 3 | 던전 상세 페이지 (`/dungeons/{dungeonId}`) 구현 | Must Have |
| 4 | 숫자 포맷팅 완성 — C# 헬퍼 + 전 페이지 통일 적용 | Must Have |

---

## 구현 범위

### 포함 항목
- `GET /api/dungeons/{dungeonId}/stats` — 던전 통계 API (PRD 5.6절)
  - 던전명, 총 기록 수, 평균 클리어 타임, 평균 파티 DPS
  - 직업 분포: PlayerRecord → Character.JobCode 기준 비율
  - Top 기록: 빠른 클리어 Top 10 (ElapsedSeconds ASC)
  - 보스 목록: 고유 Target별 기록 수 + 평균 클리어 타임
- `Pages/Dungeons/Index.cshtml` + `Index.cshtml.cs` — 던전 목록 (카드 레이아웃)
- `Pages/Dungeons/Detail.cshtml` + `Detail.cshtml.cs` — 던전 상세 (도넛 차트, Top 10 테이블)
- `Services/DungeonService.cs` — 집계 쿼리 서비스
- `Dtos/DungeonDto.cs` — 던전 통계 응답 DTO
- `Endpoints/DungeonEndpoints.cs` — Minimal API 엔드포인트
- `Helpers/FormatHelper.cs` — C# 서버사이드 숫자 포맷 헬퍼 (static 클래스)
- 기존 페이지(Index, Rankings, Records/Detail, Characters/Detail)에 숫자 포맷 적용
- `_Layout.cshtml` 네비게이션 바에 "던전" 링크 추가
- xUnit 통합 테스트: GET /api/dungeons/{dungeonId}/stats 정상/비정상 시나리오

### 제외 항목
- 던전 마스터 테이블 신규 도입 (CombatSession.DungeonId/DungeonName 기반으로 동적 생성)
- 던전별 랭킹 페이지 신규 구현 (Sprint 7 대상)
- Chart.js 애니메이션 커스터마이징 (기본값 사용)
- 페이지네이션 (던전 수가 적으므로 전체 목록 표시)

---

## 의존성 확인

Sprint 6 시작 전 Sprint 5 완료 항목 검증:

- ✅ `Pages/Shared/_Layout.cshtml` — 네비게이션 바, 검색 자동완성 드롭다운
- ✅ `wwwroot/js/utils.js` — formatDps, formatDamage, formatTime, formatPercent (기존 구현)
- ✅ `wwwroot/css/site.css` — 직업별 색상 CSS (`.job-0`~`.job-7`, `.job-bg-0`~`.job-bg-7`)
- ✅ EF Core 엔티티: `CombatSession` (DungeonId?: int, DungeonName?: string, Target: string, ElapsedSeconds: double, TotalPartyDamage: long)
- ✅ EF Core 엔티티: `PlayerRecord` (CharacterId, Dps: long, DamagePercent, CritRate)
- ✅ EF Core 엔티티: `Character` (JobCode: int, JobName: string)
- ✅ `Endpoints/CharacterEndpoints.cs` — 기존 확장 메서드 패턴 참고
- ✅ `Services/CharacterProfileService.cs` — 기존 서비스 패턴 참고
- ✅ `Program.cs` — `AddScoped<CharacterProfileService>()`, `app.MapCharacterEndpoints()` 패턴 참고
- ✅ `tests/Aion2Info.Tests/Helpers/` — TestWebAppFactory, DtoFactory (재사용 가능)

---

## Task Breakdown

### Task 1: 던전 통계 응답 DTO 정의

**파일:**
- 신규: `src/Aion2Info.Web/Dtos/DungeonDto.cs`

**Step 1: DungeonDto.cs 작성**

PRD 5.6절 응답 구조를 C# record로 정의한다.

```csharp
// src/Aion2Info.Web/Dtos/DungeonDto.cs
namespace Aion2Info.Web.Dtos;

/// <summary>던전 통계 API 응답 루트 DTO</summary>
public record DungeonStatsDto(
    int DungeonId,
    string DungeonName,
    int TotalRecords,
    double AvgClearTime,        // 초 단위
    double AvgPartyDps,
    IReadOnlyList<JobDistributionDto> JobDistribution,
    IReadOnlyList<DungeonTopRecordDto> TopRecords,
    IReadOnlyList<BossStatsDto> BossStats
);

/// <summary>직업 분포 항목</summary>
public record JobDistributionDto(
    int JobCode,
    string JobName,
    int Count,
    double Percent           // 0.0 ~ 100.0
);

/// <summary>빠른 클리어 Top 10 항목</summary>
public record DungeonTopRecordDto(
    int SessionId,
    string Target,           // 보스명
    double ElapsedSeconds,
    double PartyDps,
    DateTime Timestamp
);

/// <summary>보스별 기록 통계</summary>
public record BossStatsDto(
    string Target,
    int RecordCount,
    double AvgClearTime      // 초 단위
);
```

**Step 2: 빌드 확인**

```bash
cd D:\99.실험실\Aion2InfoWeb
dotnet build src/Aion2Info.Web/Aion2Info.Web.csproj
```

예상 결과: `Build succeeded` (경고 0, 에러 0)

**Step 3: 커밋**

```bash
git add src/Aion2Info.Web/Dtos/DungeonDto.cs
git commit -m "feat: 던전 통계 응답 DTO 정의 (DungeonStatsDto 외 4종)"
```

---

### Task 2: DungeonService 구현

**파일:**
- 신규: `src/Aion2Info.Web/Services/DungeonService.cs`

**Step 1: 실패하는 테스트 먼저 작성**

테스트 파일을 먼저 작성한다(TDD). DungeonService 미구현 상태이므로 컴파일 에러가 발생하는 것이 정상이다.

```csharp
// tests/Aion2Info.Tests/DungeonEndpointsTests.cs
using System.Net;
using System.Net.Http.Json;
using Aion2Info.Tests.Helpers;
using Aion2Info.Web.Dtos;

namespace Aion2Info.Tests;

/// <summary>GET /api/dungeons/{dungeonId}/stats 통합 테스트</summary>
public class DungeonEndpointsTests : IClassFixture<TestWebAppFactory>
{
    private readonly HttpClient _client;

    public DungeonEndpointsTests(TestWebAppFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task GetDungeonStats_없는_던전_404_반환()
    {
        var response = await _client.GetAsync("/api/dungeons/9999/stats");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetDungeonStats_데이터_있을_때_200_반환()
    {
        // 데이터 삽입: dungeonId=1 세션 2건 업로드
        var dto1 = DtoFactory.CreateValid(
            target: "리카온",
            dungeonId: 1,
            dungeonName: "카이나조스 성채",
            players: new() { DtoFactory.CreatePlayer("테스터A", 2001, isUploader: true) }
        );
        var dto2 = DtoFactory.CreateValid(
            target: "리카온",
            dungeonId: 1,
            dungeonName: "카이나조스 성채",
            players: new() { DtoFactory.CreatePlayer("테스터B", 2002, isUploader: true) }
        );
        (await _client.PostAsJsonAsync("/api/records", dto1)).EnsureSuccessStatusCode();
        (await _client.PostAsJsonAsync("/api/records", dto2)).EnsureSuccessStatusCode();

        var response = await _client.GetAsync("/api/dungeons/1/stats");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var stats = await response.Content.ReadFromJsonAsync<DungeonStatsDto>();
        Assert.NotNull(stats);
        Assert.Equal(1, stats.DungeonId);
        Assert.Equal("카이나조스 성채", stats.DungeonName);
        Assert.Equal(2, stats.TotalRecords);
        Assert.NotEmpty(stats.BossStats);
        Assert.NotEmpty(stats.JobDistribution);
    }

    [Fact]
    public async Task GetDungeonStats_TopRecords_최대_10건_반환()
    {
        // 11건 삽입
        for (int i = 0; i < 11; i++)
        {
            var dto = DtoFactory.CreateValid(
                target: "보스X",
                dungeonId: 2,
                dungeonName: "테스트던전",
                players: new() { DtoFactory.CreatePlayer($"플레이어{i}", 3000 + i, isUploader: true) }
            );
            (await _client.PostAsJsonAsync("/api/records", dto)).EnsureSuccessStatusCode();
        }

        var response = await _client.GetAsync("/api/dungeons/2/stats");
        var stats = await response.Content.ReadFromJsonAsync<DungeonStatsDto>();

        Assert.NotNull(stats);
        Assert.True(stats.TopRecords.Count <= 10, $"TopRecords는 최대 10건이어야 하지만 {stats.TopRecords.Count}건");
    }
}
```

> **주의:** `DtoFactory.CreateValid`에 `dungeonId`/`dungeonName` 파라미터가 아직 없다. Step 2에서 DtoFactory를 먼저 확장한다.

**Step 2: DtoFactory에 dungeonId/dungeonName 파라미터 추가**

`tests/Aion2Info.Tests/Helpers/DtoFactory.cs`의 `CreateValid` 메서드에 선택적 파라미터를 추가한다.

```csharp
// 기존 CreateValid 시그니처에 파라미터 추가 (기본값 null — 기존 호출 코드와 호환)
public static CombatRecordUploadDto CreateValid(
    string? id = null,
    DateTime? timestamp = null,
    string target = "리카온",
    List<PlayerUploadDto>? players = null,
    int? dungeonId = null,           // 추가
    string? dungeonName = null)      // 추가
{
    return new CombatRecordUploadDto
    {
        Id = id ?? Guid.NewGuid().ToString(),
        Timestamp = timestamp ?? DateTime.UtcNow,
        ElapsedSeconds = 120,
        TotalPartyDamage = 1_000_000,
        Target = target,
        TargetMaxHp = 50_000_000,
        DungeonId = dungeonId,        // 추가
        DungeonName = dungeonName,    // 추가
        Players = players ?? new List<PlayerUploadDto> { CreatePlayer("테스터", 1, isUploader: true) }
    };
}
```

**Step 3: 빌드 시도 (컴파일 에러 예상 — DungeonService 미구현)**

```bash
dotnet build src/Aion2Info.Web/Aion2Info.Web.csproj
```

**Step 4: DungeonService 구현**

```csharp
// src/Aion2Info.Web/Services/DungeonService.cs
using Aion2Info.Web.Data;
using Aion2Info.Web.Dtos;
using Microsoft.EntityFrameworkCore;

namespace Aion2Info.Web.Services;

/// <summary>던전 통계 집계 서비스</summary>
public class DungeonService(AppDbContext db)
{
    /// <summary>던전 목록 — DungeonId별 카드 데이터 반환</summary>
    public async Task<IReadOnlyList<DungeonSummaryDto>> GetDungeonListAsync()
    {
        var grouped = await db.CombatSessions
            .Where(s => s.DungeonId != null)
            .AsNoTracking()
            .GroupBy(s => new { s.DungeonId, s.DungeonName })
            .Select(g => new DungeonSummaryDto(
                g.Key.DungeonId!.Value,
                g.Key.DungeonName ?? "알 수 없음",
                g.Count(),
                g.Average(s => s.ElapsedSeconds),
                // 파티 평균 DPS = TotalPartyDamage / ElapsedSeconds
                g.Average(s => s.ElapsedSeconds > 0 ? (double)s.TotalPartyDamage / s.ElapsedSeconds : 0)
            ))
            .OrderBy(d => d.DungeonName)
            .ToListAsync();

        return grouped;
    }

    /// <summary>던전 상세 통계 반환. DungeonId가 없으면 null 반환.</summary>
    public async Task<DungeonStatsDto?> GetDungeonStatsAsync(int dungeonId)
    {
        var sessions = await db.CombatSessions
            .Where(s => s.DungeonId == dungeonId)
            .Include(s => s.PlayerRecords)
                .ThenInclude(pr => pr.Character)
            .AsNoTracking()
            .ToListAsync();

        if (sessions.Count == 0) return null;

        var dungeonName = sessions[0].DungeonName ?? "알 수 없음";
        var totalRecords = sessions.Count;
        var avgClearTime = sessions.Average(s => s.ElapsedSeconds);
        var avgPartyDps = sessions.Average(s =>
            s.ElapsedSeconds > 0 ? (double)s.TotalPartyDamage / s.ElapsedSeconds : 0);

        // 직업 분포 — PlayerRecord.Character.JobCode 기준
        var allPlayers = sessions.SelectMany(s => s.PlayerRecords).ToList();
        var totalPlayerCount = allPlayers.Count;

        var jobDistribution = allPlayers
            .GroupBy(pr => new { pr.Character.JobCode, pr.Character.JobName })
            .Select(g => new JobDistributionDto(
                g.Key.JobCode,
                g.Key.JobName,
                g.Count(),
                totalPlayerCount > 0 ? Math.Round(g.Count() * 100.0 / totalPlayerCount, 1) : 0
            ))
            .OrderByDescending(j => j.Count)
            .ToList();

        // Top 10 기록 (빠른 클리어 기준 — ElapsedSeconds ASC)
        var topRecords = sessions
            .Where(s => s.ElapsedSeconds > 0)
            .OrderBy(s => s.ElapsedSeconds)
            .Take(10)
            .Select(s => new DungeonTopRecordDto(
                s.Id,
                s.Target,
                s.ElapsedSeconds,
                s.ElapsedSeconds > 0 ? (double)s.TotalPartyDamage / s.ElapsedSeconds : 0,
                s.Timestamp
            ))
            .ToList();

        // 보스별 기록 통계
        var bossStats = sessions
            .GroupBy(s => s.Target)
            .Select(g => new BossStatsDto(
                g.Key,
                g.Count(),
                g.Average(s => s.ElapsedSeconds)
            ))
            .OrderByDescending(b => b.RecordCount)
            .ToList();

        return new DungeonStatsDto(
            dungeonId,
            dungeonName,
            totalRecords,
            avgClearTime,
            avgPartyDps,
            jobDistribution,
            topRecords,
            bossStats
        );
    }
}
```

> **주의:** `DungeonSummaryDto`는 던전 목록 페이지용 DTO다. Task 1의 `DungeonDto.cs`에 추가해야 한다.

**Step 5: DungeonSummaryDto를 DungeonDto.cs에 추가**

`src/Aion2Info.Web/Dtos/DungeonDto.cs` 파일 끝에 추가:

```csharp
/// <summary>던전 목록 카드용 요약 DTO</summary>
public record DungeonSummaryDto(
    int DungeonId,
    string DungeonName,
    int TotalRecords,
    double AvgClearTime,     // 초 단위
    double AvgPartyDps
);
```

**Step 6: 빌드 확인**

```bash
dotnet build src/Aion2Info.Web/Aion2Info.Web.csproj
```

예상 결과: `Build succeeded`

**Step 7: 커밋**

```bash
git add src/Aion2Info.Web/Dtos/DungeonDto.cs
git add src/Aion2Info.Web/Services/DungeonService.cs
git add tests/Aion2Info.Tests/DungeonEndpointsTests.cs
git add tests/Aion2Info.Tests/Helpers/DtoFactory.cs
git commit -m "feat: DungeonService 집계 쿼리 구현 + 테스트 스캐폴드"
```

---

### Task 3: DungeonEndpoints Minimal API 구현

**파일:**
- 신규: `src/Aion2Info.Web/Endpoints/DungeonEndpoints.cs`
- 수정: `src/Aion2Info.Web/Program.cs`

**Step 1: DungeonEndpoints.cs 작성**

기존 `CharacterEndpoints.cs` 패턴을 그대로 따른다.

```csharp
// src/Aion2Info.Web/Endpoints/DungeonEndpoints.cs
using Aion2Info.Web.Services;

namespace Aion2Info.Web.Endpoints;

/// <summary>던전 통계 Minimal API 엔드포인트</summary>
public static class DungeonEndpoints
{
    public static void MapDungeonEndpoints(this WebApplication app)
    {
        app.MapGet("/api/dungeons/{dungeonId:int}/stats", async (
            int dungeonId,
            DungeonService svc) =>
        {
            var stats = await svc.GetDungeonStatsAsync(dungeonId);
            return stats is null ? Results.NotFound() : Results.Ok(stats);
        }).WithName("GetDungeonStats");
    }
}
```

**Step 2: Program.cs에 서비스 등록 및 엔드포인트 연결**

`src/Aion2Info.Web/Program.cs`에서 두 줄 추가:

1. `builder.Services.AddScoped<DungeonService>();` — CharacterProfileService 등록 바로 아래에 추가
2. `app.MapDungeonEndpoints();` — `app.MapCharacterEndpoints();` 바로 아래에 추가

추가 후 Program.cs의 관련 블록:

```csharp
// 서비스 등록
builder.Services.AddScoped<CombatMergeService>();
builder.Services.AddScoped<RankingService>();
builder.Services.AddScoped<RecordDetailService>();
builder.Services.AddScoped<TimelineService>();
builder.Services.AddScoped<CharacterProfileService>();
builder.Services.AddScoped<DungeonService>();  // 추가

// ...

app.MapRazorPages();
app.MapRecordsEndpoints();
app.MapRankingsEndpoints();
app.MapCharacterEndpoints();
app.MapDungeonEndpoints();  // 추가
```

**Step 3: 빌드 확인**

```bash
dotnet build src/Aion2Info.Web/Aion2Info.Web.csproj
```

**Step 4: 테스트 실행**

```bash
dotnet test tests/Aion2Info.Tests/Aion2Info.Tests.csproj --filter "DungeonEndpointsTests" -v normal
```

예상 결과: 3개 테스트 모두 통과 (PASS)

**Step 5: 전체 테스트 회귀 확인**

```bash
dotnet test tests/Aion2Info.Tests/Aion2Info.Tests.csproj -v normal
```

예상 결과: 기존 테스트 포함 전체 통과

**Step 6: 커밋**

```bash
git add src/Aion2Info.Web/Endpoints/DungeonEndpoints.cs
git add src/Aion2Info.Web/Program.cs
git commit -m "feat: GET /api/dungeons/{dungeonId}/stats 엔드포인트 구현"
```

---

### Task 4: C# 서버사이드 숫자 포맷 헬퍼 구현

**파일:**
- 신규: `src/Aion2Info.Web/Helpers/FormatHelper.cs`

**배경:** Razor 페이지(.cshtml)에서 `@` 구문으로 서버사이드 숫자 포맷을 적용하려면 C# 헬퍼가 필요하다. `wwwroot/js/utils.js`의 JavaScript 함수와 동일한 로직을 C#으로 구현하여 SSR 페이지에서 일관된 표시를 보장한다.

**Step 1: FormatHelper.cs 작성**

```csharp
// src/Aion2Info.Web/Helpers/FormatHelper.cs
namespace Aion2Info.Web.Helpers;

/// <summary>
/// 서버사이드 숫자 포맷 헬퍼 (PRD 10.4절).
/// Razor 페이지에서 @FormatHelper.Dps(value) 형태로 사용한다.
/// JavaScript utils.js와 동일한 포맷 규칙을 적용한다.
/// </summary>
public static class FormatHelper
{
    /// <summary>DPS 포맷: 만 단위 축약. 예: 5200000 → "520만" / 365000 → "365,000"</summary>
    public static string Dps(long value)
    {
        if (value >= 10_000)
        {
            double man = value / 10_000.0;
            return man % 1 == 0
                ? $"{(long)man:N0}만"
                : $"{man:F1}만";
        }
        return $"{value:N0}";
    }

    /// <summary>DPS 포맷 (double 오버로드)</summary>
    public static string Dps(double value) => Dps((long)value);

    /// <summary>피해량 포맷: 억/만 단위 축약. 예: 2400000000 → "24억" / 45000000 → "4500만"</summary>
    public static string Damage(long value)
    {
        if (value >= 100_000_000)
        {
            double eok = value / 100_000_000.0;
            return eok % 1 == 0 ? $"{(long)eok}억" : $"{eok:F1}억";
        }
        if (value >= 10_000)
        {
            double man = value / 10_000.0;
            return man % 1 == 0 ? $"{(long)man:N0}만" : $"{man:F0}만";
        }
        return $"{value:N0}";
    }

    /// <summary>전투 시간 포맷: 초 → "X분 Y초" 또는 "Y초". 예: 183.5 → "3분 3초" / 45 → "45초"</summary>
    public static string Time(double seconds)
    {
        var totalSec = (int)Math.Floor(seconds);
        var min = totalSec / 60;
        var sec = totalSec % 60;
        return min > 0 ? $"{min}분 {sec}초" : $"{sec}초";
    }

    /// <summary>비율 포맷: 소수점 1자리. 예: 35.5 → "35.5%"</summary>
    public static string Percent(double value) => $"{value:F1}%";
}
```

**Step 2: 빌드 확인**

```bash
dotnet build src/Aion2Info.Web/Aion2Info.Web.csproj
```

**Step 3: 커밋**

```bash
git add src/Aion2Info.Web/Helpers/FormatHelper.cs
git commit -m "feat: C# 서버사이드 숫자 포맷 헬퍼 (FormatHelper) 구현"
```

---

### Task 5: 던전 목록 페이지 구현 (`/dungeons`)

**파일:**
- 신규: `src/Aion2Info.Web/Pages/Dungeons/Index.cshtml`
- 신규: `src/Aion2Info.Web/Pages/Dungeons/Index.cshtml.cs`
- 수정: `src/Aion2Info.Web/Pages/Shared/_Layout.cshtml`

**Step 1: Pages/Dungeons/ 디렉토리 생성**

```bash
mkdir "D:\99.실험실\Aion2InfoWeb\src\Aion2Info.Web\Pages\Dungeons"
```

**Step 2: Index.cshtml.cs PageModel 작성**

```csharp
// src/Aion2Info.Web/Pages/Dungeons/Index.cshtml.cs
using Aion2Info.Web.Dtos;
using Aion2Info.Web.Services;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Aion2Info.Web.Pages.Dungeons;

public class IndexModel(DungeonService svc) : PageModel
{
    public IReadOnlyList<DungeonSummaryDto> Dungeons { get; private set; } = [];

    public async Task OnGetAsync()
    {
        Dungeons = await svc.GetDungeonListAsync();
    }
}
```

**Step 3: Index.cshtml Razor 페이지 작성**

```razor
@page
@model Aion2Info.Web.Pages.Dungeons.IndexModel
@using Aion2Info.Web.Helpers
@{
    ViewData["Title"] = "던전 목록";
}

<div class="d-flex align-items-center mb-4">
    <h2 class="aion-section-title mb-0">던전 목록</h2>
    <span class="ms-3 text-muted">@Model.Dungeons.Count개 던전</span>
</div>

@if (!Model.Dungeons.Any())
{
    <div class="aion-empty-state text-center py-5">
        <p class="text-muted">아직 업로드된 던전 기록이 없습니다.</p>
    </div>
}
else
{
    <div class="row g-3">
        @foreach (var dungeon in Model.Dungeons)
        {
            <div class="col-12 col-md-6 col-lg-4">
                <a href="/dungeons/@dungeon.DungeonId" class="text-decoration-none">
                    <div class="card aion-card h-100 dungeon-card">
                        <div class="card-body">
                            <h5 class="card-title aion-gold mb-3">@dungeon.DungeonName</h5>
                            <div class="row g-2 text-center">
                                <div class="col-4">
                                    <div class="text-muted small">기록 수</div>
                                    <div class="fw-bold">@dungeon.TotalRecords</div>
                                </div>
                                <div class="col-4">
                                    <div class="text-muted small">평균 클리어</div>
                                    <div class="fw-bold">@FormatHelper.Time(dungeon.AvgClearTime)</div>
                                </div>
                                <div class="col-4">
                                    <div class="text-muted small">평균 파티 DPS</div>
                                    <div class="fw-bold aion-dps">@FormatHelper.Dps(dungeon.AvgPartyDps)</div>
                                </div>
                            </div>
                        </div>
                    </div>
                </a>
            </div>
        }
    </div>
}
```

**Step 4: _Layout.cshtml 네비게이션에 "던전" 링크 추가**

`src/Aion2Info.Web/Pages/Shared/_Layout.cshtml`의 `<ul class="navbar-nav me-auto">` 블록에서 "랭킹" `<li>` 다음에 추가:

```html
<li class="nav-item">
    <a class="nav-link" asp-page="/Dungeons/Index">던전</a>
</li>
```

**Step 5: 빌드 및 구조 확인**

```bash
dotnet build src/Aion2Info.Web/Aion2Info.Web.csproj
```

예상 결과: `Build succeeded`

**Step 6: 커밋**

```bash
git add src/Aion2Info.Web/Pages/Dungeons/Index.cshtml
git add src/Aion2Info.Web/Pages/Dungeons/Index.cshtml.cs
git add src/Aion2Info.Web/Pages/Shared/_Layout.cshtml
git commit -m "feat: 던전 목록 페이지 (/dungeons) + 네비게이션 링크 추가"
```

---

### Task 6: 던전 상세 페이지 구현 (`/dungeons/{dungeonId}`)

**파일:**
- 신규: `src/Aion2Info.Web/Pages/Dungeons/Detail.cshtml`
- 신규: `src/Aion2Info.Web/Pages/Dungeons/Detail.cshtml.cs`

**Step 1: Detail.cshtml.cs PageModel 작성**

```csharp
// src/Aion2Info.Web/Pages/Dungeons/Detail.cshtml.cs
using Aion2Info.Web.Dtos;
using Aion2Info.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Aion2Info.Web.Pages.Dungeons;

public class DetailModel(DungeonService svc) : PageModel
{
    public DungeonStatsDto? Stats { get; private set; }

    public async Task<IActionResult> OnGetAsync(int dungeonId)
    {
        Stats = await svc.GetDungeonStatsAsync(dungeonId);
        if (Stats is null) return NotFound();
        return Page();
    }
}
```

**Step 2: Detail.cshtml Razor 페이지 작성**

직업 분포 도넛 차트는 Chart.js로, 나머지는 Bootstrap 테이블로 구성한다.

```razor
@page "/dungeons/{dungeonId:int}"
@model Aion2Info.Web.Pages.Dungeons.DetailModel
@using Aion2Info.Web.Helpers
@using System.Text.Json
@{
    ViewData["Title"] = Model.Stats!.DungeonName;
    var stats = Model.Stats!;

    // 직업 분포 Chart.js 데이터 — 서버에서 JSON으로 직렬화하여 Razor에 주입
    var jobLabels = JsonSerializer.Serialize(stats.JobDistribution.Select(j => $"{j.JobName} ({j.Percent}%)"));
    var jobData = JsonSerializer.Serialize(stats.JobDistribution.Select(j => j.Count));
    // 직업별 색상: PRD 10.2절 직업 코드(0~7) 기준 CSS 변수 → HEX 매핑
    string[] jobColors = ["#f39c12", "#3498db", "#e74c3c", "#2ecc71", "#9b59b6", "#1abc9c", "#e67e22", "#95a5a6"];
    var jobBgColors = JsonSerializer.Serialize(
        stats.JobDistribution.Select(j => jobColors[j.JobCode % jobColors.Length])
    );
}

<!-- 상단 요약 카드 -->
<div class="d-flex align-items-center mb-4">
    <a href="/dungeons" class="btn btn-sm btn-outline-secondary me-3">← 던전 목록</a>
    <h2 class="aion-section-title mb-0">@stats.DungeonName</h2>
</div>

<div class="row g-3 mb-4">
    <div class="col-6 col-md-3">
        <div class="card aion-card text-center p-3">
            <div class="text-muted small">총 기록 수</div>
            <div class="fs-4 fw-bold">@stats.TotalRecords</div>
        </div>
    </div>
    <div class="col-6 col-md-3">
        <div class="card aion-card text-center p-3">
            <div class="text-muted small">평균 클리어</div>
            <div class="fs-4 fw-bold">@FormatHelper.Time(stats.AvgClearTime)</div>
        </div>
    </div>
    <div class="col-6 col-md-3">
        <div class="card aion-card text-center p-3">
            <div class="text-muted small">평균 파티 DPS</div>
            <div class="fs-4 fw-bold aion-dps">@FormatHelper.Dps(stats.AvgPartyDps)</div>
        </div>
    </div>
    <div class="col-6 col-md-3">
        <div class="card aion-card text-center p-3">
            <div class="text-muted small">보스 종류</div>
            <div class="fs-4 fw-bold">@stats.BossStats.Count</div>
        </div>
    </div>
</div>

<div class="row g-4 mb-4">
    <!-- 직업 분포 도넛 차트 -->
    <div class="col-12 col-lg-5">
        <div class="card aion-card h-100">
            <div class="card-body">
                <h5 class="aion-section-title mb-3">직업 분포</h5>
                @if (stats.JobDistribution.Any())
                {
                    <div class="d-flex justify-content-center">
                        <canvas id="jobDonutChart" width="260" height="260"></canvas>
                    </div>
                }
                else
                {
                    <p class="text-muted text-center">데이터 없음</p>
                }
            </div>
        </div>
    </div>

    <!-- 보스별 기록 통계 -->
    <div class="col-12 col-lg-7">
        <div class="card aion-card h-100">
            <div class="card-body">
                <h5 class="aion-section-title mb-3">보스별 통계</h5>
                <div class="table-responsive">
                    <table class="table table-dark table-hover aion-table mb-0">
                        <thead>
                            <tr>
                                <th>보스</th>
                                <th class="text-end">기록 수</th>
                                <th class="text-end">평균 클리어</th>
                            </tr>
                        </thead>
                        <tbody>
                            @foreach (var boss in stats.BossStats)
                            {
                                <tr>
                                    <td>@boss.Target</td>
                                    <td class="text-end">@boss.RecordCount</td>
                                    <td class="text-end">@FormatHelper.Time(boss.AvgClearTime)</td>
                                </tr>
                            }
                        </tbody>
                    </table>
                </div>
            </div>
        </div>
    </div>
</div>

<!-- 빠른 클리어 Top 10 -->
<div class="card aion-card">
    <div class="card-body">
        <h5 class="aion-section-title mb-3">빠른 클리어 Top 10</h5>
        @if (!stats.TopRecords.Any())
        {
            <p class="text-muted">데이터 없음</p>
        }
        else
        {
            <div class="table-responsive">
                <table class="table table-dark table-hover aion-table mb-0">
                    <thead>
                        <tr>
                            <th>순위</th>
                            <th>보스</th>
                            <th class="text-end">클리어 시간</th>
                            <th class="text-end">파티 DPS</th>
                            <th class="text-end">날짜</th>
                        </tr>
                    </thead>
                    <tbody>
                        @for (int i = 0; i < stats.TopRecords.Count; i++)
                        {
                            var rec = stats.TopRecords[i];
                            <tr class="aion-clickable-row" onclick="location.href='/records/@rec.SessionId'" style="cursor:pointer;">
                                <td>
                                    @if (i == 0) { <span class="aion-gold fw-bold">#1</span> }
                                    else { <span>#@(i + 1)</span> }
                                </td>
                                <td>@rec.Target</td>
                                <td class="text-end">@FormatHelper.Time(rec.ElapsedSeconds)</td>
                                <td class="text-end aion-dps">@FormatHelper.Dps(rec.PartyDps)</td>
                                <td class="text-end text-muted">@rec.Timestamp.ToString("MM/dd HH:mm")</td>
                            </tr>
                        }
                    </tbody>
                </table>
            </div>
        }
    </div>
</div>

@section Scripts {
    <script src="https://cdn.jsdelivr.net/npm/chart.js@4.4.3/dist/chart.umd.min.js"></script>
    <script>
        // 직업 분포 도넛 차트
        (function () {
            const canvas = document.getElementById('jobDonutChart');
            if (!canvas) return;

            const labels = @Html.Raw(jobLabels);
            const data = @Html.Raw(jobData);
            const bgColors = @Html.Raw(jobBgColors);

            new Chart(canvas, {
                type: 'doughnut',
                data: {
                    labels: labels,
                    datasets: [{
                        data: data,
                        backgroundColor: bgColors,
                        borderWidth: 2,
                        borderColor: '#1e1e3a'
                    }]
                },
                options: {
                    responsive: false,
                    plugins: {
                        legend: {
                            position: 'right',
                            labels: { color: '#e0e0e0', font: { size: 12 }, padding: 8 }
                        }
                    }
                }
            });
        })();
    </script>
}
```

**Step 3: 빌드 확인**

```bash
dotnet build src/Aion2Info.Web/Aion2Info.Web.csproj
```

예상 결과: `Build succeeded`

**Step 4: 커밋**

```bash
git add src/Aion2Info.Web/Pages/Dungeons/Detail.cshtml
git add src/Aion2Info.Web/Pages/Dungeons/Detail.cshtml.cs
git commit -m "feat: 던전 상세 페이지 (/dungeons/{id}) — 도넛 차트 + Top 10 테이블"
```

---

### Task 7: 숫자 포맷팅 — 기존 Razor 페이지에 FormatHelper 적용

**파일:**
- 수정: `src/Aion2Info.Web/Pages/Index.cshtml`
- 수정: `src/Aion2Info.Web/Pages/Rankings/Index.cshtml`
- 수정: `src/Aion2Info.Web/Pages/Records/Detail.cshtml`
- 수정: `src/Aion2Info.Web/Pages/Characters/Detail.cshtml`
- 수정: `src/Aion2Info.Web/Pages/Shared/_Layout.cshtml` (`utils.js` 전역 로드 확인)

**배경:** 기존 Razor 페이지에서 숫자를 C# `ToString()` 기본 포맷이나 단순 `@value`로 출력하는 경우가 있다. `FormatHelper`를 사용하여 PRD 10.4절 포맷으로 통일한다.

**Step 1: 각 페이지에서 포맷 미적용 항목 파악**

아래 패턴을 각 파일에서 검색하여 `FormatHelper`로 교체 대상을 식별한다:
- `@item.Dps` → `@FormatHelper.Dps(item.Dps)`
- `@item.TotalDamage` → `@FormatHelper.Damage(item.TotalDamage)`
- `@item.ElapsedSeconds` → `@FormatHelper.Time(item.ElapsedSeconds)`
- `@item.DamagePercent` → `@FormatHelper.Percent(item.DamagePercent)`

**Step 2: 각 페이지 상단에 using 추가**

수정 대상 모든 `.cshtml` 파일 상단에 다음을 추가한다 (`@page` 다음 줄):

```razor
@using Aion2Info.Web.Helpers
```

> `_ViewImports.cshtml`에 추가하면 전체 페이지에 일괄 적용된다. `src/Aion2Info.Web/Pages/_ViewImports.cshtml` 확인 후 전역 추가를 우선 시도한다.

**Step 3: _ViewImports.cshtml에 using 일괄 추가**

`src/Aion2Info.Web/Pages/_ViewImports.cshtml`에 다음 줄 추가:

```razor
@using Aion2Info.Web.Helpers
```

이 방법을 사용하면 개별 페이지에 `@using`을 추가할 필요가 없다.

**Step 4: 빌드 및 확인**

```bash
dotnet build src/Aion2Info.Web/Aion2Info.Web.csproj
```

**Step 5: 커밋**

```bash
git add src/Aion2Info.Web/Pages/_ViewImports.cshtml
git add src/Aion2Info.Web/Pages/Index.cshtml
git add src/Aion2Info.Web/Pages/Rankings/Index.cshtml
git add src/Aion2Info.Web/Pages/Records/Detail.cshtml
git add src/Aion2Info.Web/Pages/Characters/Detail.cshtml
git commit -m "feat: 전 페이지에 FormatHelper 숫자 포맷팅 일괄 적용 (PRD 10.4절)"
```

---

### Task 8: 전체 테스트 회귀 실행 및 최종 정리

**Step 1: 전체 테스트 실행**

```bash
dotnet test tests/Aion2Info.Tests/Aion2Info.Tests.csproj -v normal
```

예상 결과: 기존 18개 + 신규 3개 = 21개 이상 전체 PASS

**Step 2: 빌드 최종 확인**

```bash
dotnet build
```

**Step 3: 누락 파일 체크리스트**

- ✅ `src/Aion2Info.Web/Dtos/DungeonDto.cs` (DungeonStatsDto, DungeonSummaryDto, JobDistributionDto, DungeonTopRecordDto, BossStatsDto)
- ✅ `src/Aion2Info.Web/Services/DungeonService.cs`
- ✅ `src/Aion2Info.Web/Endpoints/DungeonEndpoints.cs`
- ✅ `src/Aion2Info.Web/Helpers/FormatHelper.cs`
- ✅ `src/Aion2Info.Web/Pages/Dungeons/Index.cshtml` + `Index.cshtml.cs`
- ✅ `src/Aion2Info.Web/Pages/Dungeons/Detail.cshtml` + `Detail.cshtml.cs`
- ✅ `src/Aion2Info.Web/Program.cs` — DungeonService 등록, MapDungeonEndpoints 호출
- ✅ `src/Aion2Info.Web/Pages/Shared/_Layout.cshtml` — "던전" 네비게이션 링크
- ✅ `src/Aion2Info.Web/Pages/_ViewImports.cshtml` — FormatHelper using 추가
- ✅ `tests/Aion2Info.Tests/DungeonEndpointsTests.cs`
- ✅ `tests/Aion2Info.Tests/Helpers/DtoFactory.cs` — dungeonId/dungeonName 파라미터 추가

**Step 4: 최종 커밋 (미커밋 파일 확인 후)**

```bash
git status
git add <누락된 파일>
git commit -m "chore: Sprint 6 최종 정리 — 전체 빌드 및 테스트 통과 확인"
```

---

## 완료 기준 (Definition of Done)

- ✅ `dotnet build` 성공 — 에러/경고 0
- ✅ `dotnet test` 전체 통과 (기존 + 신규 던전 테스트 3개 포함)
- ✅ `GET /api/dungeons/{dungeonId}/stats` — 던전명, 총 기록 수, 평균 클리어 타임, 직업 분포, Top 10, 보스별 통계 반환
- ✅ `GET /api/dungeons/9999/stats` — 404 반환
- ✅ `/dungeons` 페이지 — 던전 카드 목록 렌더링, 클릭 시 상세 이동
- ✅ `/dungeons/{id}` 페이지 — 보스 통계 테이블 + 직업 분포 도넛 차트 + Top 10 테이블
- ✅ 모든 Razor 페이지에서 DPS는 "N만" 형식, 피해량은 "N억/N만" 형식, 시간은 "X분 Y초" 형식 표시
- ✅ 네비게이션 바에 "던전" 링크 표시 및 동작
- ✅ Chart.js 도넛 차트에서 콘솔 에러 없음

---

## Playwright MCP 검증 시나리오

> `dotnet run` 실행 후 아래 순서로 검증. sprint-close 에이전트가 실행한다.

**던전 목록 페이지 검증:**
```
1. browser_navigate → http://localhost:5000/dungeons 접속
2. browser_snapshot → 네비게이션 바에 "던전" 링크 확인
3. browser_snapshot → 던전 카드 목록 렌더링 확인 (카드명, 기록 수, 평균 클리어, 평균 파티 DPS)
4. browser_click → 던전 카드 클릭
5. browser_snapshot → /dungeons/{id} 상세 페이지 이동 확인
6. browser_console_messages(level: "error") → 에러 없음
```

**던전 상세 페이지 검증:**
```
1. browser_navigate → http://localhost:5000/dungeons/1 접속
2. browser_snapshot → 상단 요약 카드 4개 (기록 수, 평균 클리어, 평균 파티 DPS, 보스 종류)
3. browser_snapshot → 보스별 통계 테이블 렌더링 확인
4. browser_take_screenshot → 직업 분포 도넛 차트 시각적 확인
5. browser_snapshot → 빠른 클리어 Top 10 테이블 확인 (최대 10행)
6. browser_click → Top 10 테이블 행 클릭
7. browser_snapshot → /records/{id} 이동 확인
8. browser_console_messages(level: "error") → 에러 없음
9. browser_network_requests → /api/dungeons/1/stats 200 응답 확인 (직접 API 사용 시)
```

**숫자 포맷팅 전 페이지 검증:**
```
1. browser_navigate → http://localhost:5000/rankings 접속
2. browser_snapshot → DPS 컬럼 "N만" 형식 확인
3. browser_navigate → http://localhost:5000/records/1 접속
4. browser_snapshot → 피해량 "N억" 또는 "N만" 형식, 전투 시간 "X분 Y초" 형식 확인
5. browser_navigate → http://localhost:5000/dungeons 접속
6. browser_snapshot → 평균 파티 DPS "N만" 형식, 평균 클리어 "X분 Y초" 형식 확인
```

---

## 기술 고려사항

- **DungeonService 집계 전략:** CombatSession을 메모리에 로드 후 LINQ로 집계. 데이터 양이 적은 MVP 단계에서는 문제 없음. Sprint 7에서 인덱스 최적화 대상.
- **던전 마스터 테이블 없음:** DungeonId/DungeonName은 CombatSession에서 동적 추출. 동일 DungeonId에 다른 DungeonName이 들어오면 첫 번째 레코드의 이름을 사용 (sessions[0].DungeonName).
- **Chart.js 버전:** CDN 4.4.3 고정 사용 (기존 Detail.cshtml 패턴과 동일).
- **FormatHelper 적용 범위:** `_ViewImports.cshtml`에 using 추가로 전체 Pages에 일괄 적용. 개별 페이지에 중복 using 불필요.
- **DungeonId = null인 CombatSession 처리:** 던전 목록/통계에서는 `DungeonId != null` 필터로 제외 (PRD 11.1절 "DungeonId = null → 필드 카테고리"는 Sprint 8 대상).
- **TopRecords 클릭 → /records/{id}:** 기존 Records/Detail 라우트 (`/records/{sessionId}`) 활용.

---

## 검증 결과

- [검증 보고서](sprint6/validation-report.md)
- [배포 체크리스트](sprint6/deploy.md)
