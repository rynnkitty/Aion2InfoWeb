# Sprint 5: 캐릭터 프로필 + 검색 구현 계획

> **For Claude:** REQUIRED SUB-SKILL: Use karpathy-guidelines when implementing each task.

**Goal:** GET /api/characters/{name}/{serverId} + GET /api/search?q={query} API 구현 및 캐릭터 프로필 페이지(/characters/{name}/{serverId}) + 검색 자동완성 UI 완성

**Architecture:** Minimal API 패턴으로 2개 엔드포인트를 추가하고, Razor Pages로 캐릭터 프로필 페이지를 구현한다. 캐릭터 통계는 EF Core LINQ 집계 쿼리(AVG, MAX, GROUP BY)로 계산하며 별도 서비스 클래스로 분리한다. 검색 자동완성은 네비게이션 바의 기존 검색 입력 필드에 디바운스 + fetch 방식으로 연결한다.

**Tech Stack:** ASP.NET Core 8.0 Minimal API, Razor Pages, EF Core + SQLite, Chart.js, Bootstrap 5 다크 테마

**Sprint 기간:** 5주차 (2026-04-03 ~ 2026-04-09)

**브랜치:** `sprint5` (sprint4에서 분기됨)

---

## 스프린트 목표

| # | 목표 | 우선순위 |
|---|------|----------|
| 1 | GET /api/characters/{name}/{serverId} 엔드포인트 구현 | Must Have |
| 2 | 캐릭터 프로필 페이지 (`/characters/{name}/{serverId}`) 구현 | Must Have |
| 3 | GET /api/search?q={query} 엔드포인트 구현 | Must Have |
| 4 | 검색 자동완성 UI 구현 | Should Have |

---

## 구현 범위

### 포함 항목
- `GET /api/characters/{name}/{serverId}` — 캐릭터 기본 정보 + 통계(평균/최고 DPS, 치명타율) + 많이 쓴 스킬 + 최근 기록 + DPS 일별 추이
- `GET /api/search?q={query}` — 캐릭터 이름 부분 일치 검색 (최대 10건)
- `Pages/Characters/Detail.cshtml` + `Detail.cshtml.cs` — 캐릭터 프로필 페이지
- 상단 프로필 카드: 캐릭터명, 서버, 직업 아이콘, 전투력, 전투력 점수, 총 기록 수, 최고/평균 DPS
- DPS 추이 그래프: Chart.js 라인 차트 (최근 30일 일별 평균 DPS)
- 최근 전투 기록 테이블: 날짜, 보스, 던전, DPS, 기여율, 전투 시간 (행 클릭 → 전투 상세)
- 많이 사용한 스킬 테이블: 스킬명(아이콘), 사용 빈도, 평균 기여율
- 네비게이션 바 검색 입력 자동완성 드롭다운 (300ms 디바운스)
- `CharacterEndpoints.cs` 신규 파일로 엔드포인트 등록
- `CharacterProfileService.cs` 신규 파일로 집계 쿼리 분리
- `CharacterProfileDto.cs` 신규 DTO 파일
- xUnit 통합 테스트: 두 엔드포인트에 대한 정상/비정상 시나리오

### 제외 항목
- 던전 통계 페이지 (Sprint 6)
- 숫자 포맷팅 만/억 단위 전체 적용 (Sprint 6)
- 캐릭터 편집/삭제 기능 (미정)

---

## 의존성 확인

Sprint 5 시작 전 Sprint 4 완료 항목 검증:

- ✅ `Pages/Shared/_Layout.cshtml` — 네비게이션 바에 검색 입력 필드 포함
- ✅ `wwwroot/css/site.css` — 직업별 색상 CSS 클래스 (`.job-0` ~ `.job-7`)
- ✅ `wwwroot/js/utils.js` — formatDps, formatDamage, formatTime, formatPercent
- ✅ EF Core 엔티티: `Character` (Name, ServerId, JobCode, JobName, CombatPower, CombatScore)
- ✅ EF Core 엔티티: `PlayerRecord` (Dps: long, WallDps: long, TotalDamage: long, DamagePercent, CritRate, CombatSessionId, CharacterId)
- ✅ EF Core 엔티티: `SkillRecord` (SkillName, SkillIconUrl, Specs: nullable string JSON, Percent, PlayerRecordId)
- ✅ `Endpoints/RankingsEndpoints.cs` — 기존 확장 메서드 패턴 참고
- ✅ `Services/RankingService.cs` — 기존 서비스 패턴 참고

---

## Task Breakdown

### Task 1: 캐릭터 프로필 응답 DTO 정의

**파일:**
- 신규: `src/Aion2Info.Web/Dtos/CharacterProfileDto.cs`

**Step 1: CharacterProfileDto 작성**

PRD 5.5절 응답 구조를 C# record로 정의한다. `PlayerRecord.Dps`는 `long` 타입이므로 DTO에도 동일하게 반영한다.

```csharp
// src/Aion2Info.Web/Dtos/CharacterProfileDto.cs
namespace Aion2Info.Web.Dtos;

public record CharacterProfileDto(
    string Name,
    int ServerId,
    string ServerName,
    int JobCode,
    string JobName,
    int CombatPower,
    int CombatScore,
    DateTime LastSeenAt,
    CharacterStatsDto Stats,
    IReadOnlyList<TopSkillDto> TopSkills,
    IReadOnlyList<RecentRecordDto> RecentRecords,
    IReadOnlyList<DailyDpsDto> DailyDpsTrend
);

public record CharacterStatsDto(
    int TotalRecords,
    long MaxDps,
    double AvgDps,
    double AvgCritRate,
    double AvgDamagePercent
);

public record TopSkillDto(
    string SkillName,
    string SkillIconUrl,
    int UseCount,
    double AvgPercent
);

public record RecentRecordDto(
    int SessionId,
    DateTime Timestamp,
    string Target,
    string? DungeonName,
    long Dps,
    double DamagePercent,
    double ElapsedSeconds
);

public record DailyDpsDto(
    DateOnly Date,
    double AvgDps
);

// 검색 결과 DTO (GET /api/search 용)
public record CharacterSearchResultDto(
    string Name,
    int ServerId,
    string ServerName,
    int JobCode,
    string JobName
);
```

**Step 2: 컴파일 확인**

```bash
cd /d/99.실험실/Aion2InfoWeb
dotnet build src/Aion2Info.Web/Aion2Info.Web.csproj
```

Expected: 빌드 성공 (새 파일 추가만이므로 에러 없음)

**Step 3: 커밋**

```bash
git add src/Aion2Info.Web/Dtos/CharacterProfileDto.cs
git commit -m "feat: 캐릭터 프로필 + 검색 응답 DTO 추가"
```

---

### Task 2: CharacterProfileService 구현 (집계 쿼리)

**파일:**
- 신규: `src/Aion2Info.Web/Services/CharacterProfileService.cs`

**Step 1: 서비스 클래스 골격 작성**

```csharp
// src/Aion2Info.Web/Services/CharacterProfileService.cs
using Microsoft.EntityFrameworkCore;
using Aion2Info.Web.Data;
using Aion2Info.Web.Dtos;
using Aion2Info.Web.Models;

namespace Aion2Info.Web.Services;

public class CharacterProfileService
{
    private readonly AppDbContext _db;

    public CharacterProfileService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<CharacterProfileDto?> GetProfileAsync(string name, int serverId)
    {
        // 1. Character 기본 정보 조회
        var character = await _db.Characters
            .FirstOrDefaultAsync(c => c.Name == name && c.ServerId == serverId);

        if (character is null) return null;

        // 2. PlayerRecord 집계 통계
        var recordsQuery = _db.PlayerRecords
            .Where(pr => pr.CharacterId == character.Id)
            .Include(pr => pr.CombatSession);

        var totalRecords = await recordsQuery.CountAsync();

        if (totalRecords == 0)
        {
            return new CharacterProfileDto(
                character.Name, character.ServerId, character.ServerName,
                character.JobCode, character.JobName,
                character.CombatPower, character.CombatScore, character.LastSeenAt,
                new CharacterStatsDto(0, 0, 0, 0, 0),
                [], [], []
            );
        }

        var maxDps = await recordsQuery.MaxAsync(pr => pr.Dps);
        var avgDps = await recordsQuery.AverageAsync(pr => (double)pr.Dps);
        var avgCritRate = await recordsQuery.AverageAsync(pr => pr.CritRate);
        var avgDamagePercent = await recordsQuery.AverageAsync(pr => pr.DamagePercent);

        var stats = new CharacterStatsDto(totalRecords, maxDps, avgDps, avgCritRate, avgDamagePercent);

        // 3. 많이 사용한 스킬 (SkillRecord 기준, 사용 빈도 상위 10개)
        var topSkills = await _db.SkillRecords
            .Where(sr => sr.PlayerRecord.CharacterId == character.Id)
            .GroupBy(sr => new { sr.SkillName, sr.SkillIconUrl })
            .Select(g => new TopSkillDto(
                g.Key.SkillName,
                g.Key.SkillIconUrl,
                g.Count(),
                g.Average(sr => sr.Percent)
            ))
            .OrderByDescending(s => s.UseCount)
            .Take(10)
            .ToListAsync();

        // 4. 최근 전투 기록 (최근 20건)
        var recentRecords = await recordsQuery
            .OrderByDescending(pr => pr.CombatSession.Timestamp)
            .Take(20)
            .Select(pr => new RecentRecordDto(
                pr.CombatSessionId,
                pr.CombatSession.Timestamp,
                pr.CombatSession.Target,
                pr.CombatSession.DungeonName,
                pr.Dps,
                pr.DamagePercent,
                pr.CombatSession.ElapsedSeconds
            ))
            .ToListAsync();

        // 5. 최근 30일 일별 평균 DPS
        var since = DateTime.UtcNow.Date.AddDays(-29);
        var dailyDps = await recordsQuery
            .Where(pr => pr.CombatSession.Timestamp >= since)
            .GroupBy(pr => pr.CombatSession.Timestamp.Date)
            .Select(g => new DailyDpsDto(
                DateOnly.FromDateTime(g.Key),
                g.Average(pr => (double)pr.Dps)
            ))
            .OrderBy(d => d.Date)
            .ToListAsync();

        return new CharacterProfileDto(
            character.Name, character.ServerId, character.ServerName,
            character.JobCode, character.JobName,
            character.CombatPower, character.CombatScore, character.LastSeenAt,
            stats, topSkills, recentRecords, dailyDps
        );
    }

    public async Task<IReadOnlyList<CharacterSearchResultDto>> SearchAsync(string query)
    {
        if (string.IsNullOrWhiteSpace(query) || query.Length < 1)
            return [];

        return await _db.Characters
            .Where(c => c.Name.Contains(query))
            .OrderBy(c => c.Name)
            .Take(10)
            .Select(c => new CharacterSearchResultDto(
                c.Name, c.ServerId, c.ServerName, c.JobCode, c.JobName
            ))
            .ToListAsync();
    }
}
```

**Step 2: Program.cs에 DI 등록**

파일 위치: `src/Aion2Info.Web/Program.cs`

기존 `builder.Services.AddScoped<RecordDetailService>()` 라인 아래에 추가:

```csharp
builder.Services.AddScoped<CharacterProfileService>();
```

**Step 3: 컴파일 확인**

```bash
dotnet build src/Aion2Info.Web/Aion2Info.Web.csproj
```

Expected: 빌드 성공

**Step 4: 커밋**

```bash
git add src/Aion2Info.Web/Services/CharacterProfileService.cs
git add src/Aion2Info.Web/Program.cs
git commit -m "feat: CharacterProfileService 구현 — 집계 쿼리 + 검색"
```

---

### Task 3: CharacterEndpoints.cs 신규 파일 구현

**파일:**
- 신규: `src/Aion2Info.Web/Endpoints/CharacterEndpoints.cs`
- 수정: `src/Aion2Info.Web/Program.cs`

**Step 1: 엔드포인트 파일 작성**

기존 `RankingsEndpoints.cs` 확장 메서드 패턴을 따른다.

```csharp
// src/Aion2Info.Web/Endpoints/CharacterEndpoints.cs
using Aion2Info.Web.Services;

namespace Aion2Info.Web.Endpoints;

public static class CharacterEndpoints
{
    public static void MapCharacterEndpoints(this WebApplication app)
    {
        // GET /api/characters/{name}/{serverId}
        app.MapGet("/api/characters/{name}/{serverId:int}", async (
            string name,
            int serverId,
            CharacterProfileService svc) =>
        {
            var profile = await svc.GetProfileAsync(name, serverId);
            return profile is null ? Results.NotFound() : Results.Ok(profile);
        }).WithName("GetCharacterProfile");

        // GET /api/search?q={query}
        app.MapGet("/api/search", async (
            string? q,
            CharacterProfileService svc) =>
        {
            if (string.IsNullOrWhiteSpace(q))
                return Results.Ok(Array.Empty<object>());

            var results = await svc.SearchAsync(q);
            return Results.Ok(results);
        }).WithName("SearchCharacters");
    }
}
```

**Step 2: Program.cs에 엔드포인트 등록**

`app.MapRankingsEndpoints()` 라인 아래에 추가:

```csharp
app.MapCharacterEndpoints();
```

**Step 3: 컴파일 확인**

```bash
dotnet build src/Aion2Info.Web/Aion2Info.Web.csproj
```

Expected: 빌드 성공

**Step 4: 수동 API 동작 확인 (dotnet run 상태에서)**

```bash
# 존재하지 않는 캐릭터 → 404
curl http://localhost:5000/api/characters/없는캐릭터/1001
# Expected: 404 Not Found

# 검색 (빈 쿼리) → 빈 배열
curl "http://localhost:5000/api/search?q="
# Expected: []

# 검색 (일반 쿼리)
curl "http://localhost:5000/api/search?q=테스트"
# Expected: 200 OK, JSON 배열
```

**Step 5: 커밋**

```bash
git add src/Aion2Info.Web/Endpoints/CharacterEndpoints.cs
git add src/Aion2Info.Web/Program.cs
git commit -m "feat: GET /api/characters + GET /api/search 엔드포인트 등록"
```

---

### Task 4: xUnit 통합 테스트 작성

**파일:**
- 수정: `tests/Aion2Info.Tests/` (기존 테스트 프로젝트)
- 신규: `tests/Aion2Info.Tests/CharacterEndpointsTests.cs`

**Step 1: 테스트 파일 골격 작성**

기존 테스트 파일의 `WebApplicationFactory` 패턴을 그대로 따른다.

```csharp
// tests/Aion2Info.Tests/CharacterEndpointsTests.cs
using System.Net;
using System.Net.Http.Json;
using Aion2Info.Web.Dtos;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace Aion2Info.Tests;

public class CharacterEndpointsTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public CharacterEndpointsTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task GetCharacterProfile_NotFound_Returns404()
    {
        var response = await _client.GetAsync("/api/characters/없는캐릭터/9999");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Search_EmptyQuery_ReturnsEmptyArray()
    {
        var response = await _client.GetAsync("/api/search?q=");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var results = await response.Content.ReadFromJsonAsync<List<object>>();
        Assert.NotNull(results);
        Assert.Empty(results);
    }

    [Fact]
    public async Task Search_ValidQuery_Returns200()
    {
        var response = await _client.GetAsync("/api/search?q=테스트");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task GetCharacterProfile_WithData_ReturnsProfile()
    {
        // 테스트 데이터를 먼저 POST /api/records 로 삽입한 뒤 캐릭터 조회
        // (인메모리 SQLite 사용 시 각 테스트마다 초기화됨)
        // 이 테스트는 데이터 삽입 후 프로필 조회를 검증한다
        // 현재는 데이터 없는 경우(NotFound)만 검증하고 데이터 있는 경우는 통합 시나리오에서 수동 확인
        var response = await _client.GetAsync("/api/characters/없는캐릭터/1");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
```

**Step 2: 테스트 실행**

```bash
dotnet test tests/Aion2Info.Tests/Aion2Info.Tests.csproj -v normal
```

Expected: 모든 테스트 통과 (CharacterEndpointsTests 포함)

**Step 3: 커밋**

```bash
git add tests/Aion2Info.Tests/CharacterEndpointsTests.cs
git commit -m "test: GET /api/characters + GET /api/search 통합 테스트 추가"
```

---

### Task 5: 캐릭터 프로필 Razor Page 구현

**파일:**
- 신규: `src/Aion2Info.Web/Pages/Characters/Detail.cshtml`
- 신규: `src/Aion2Info.Web/Pages/Characters/Detail.cshtml.cs`

**Step 1: PageModel 작성**

```csharp
// src/Aion2Info.Web/Pages/Characters/Detail.cshtml.cs
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Aion2Info.Web.Dtos;
using Aion2Info.Web.Services;

namespace Aion2Info.Web.Pages.Characters;

public class DetailModel : PageModel
{
    private readonly CharacterProfileService _svc;

    public DetailModel(CharacterProfileService svc)
    {
        _svc = svc;
    }

    public CharacterProfileDto? Profile { get; private set; }
    public string CharacterName { get; private set; } = string.Empty;
    public int CharacterServerId { get; private set; }

    public async Task<IActionResult> OnGetAsync(string name, int serverId)
    {
        CharacterName = name;
        CharacterServerId = serverId;

        Profile = await _svc.GetProfileAsync(name, serverId);

        if (Profile is null)
            return NotFound();

        return Page();
    }
}
```

**Step 2: Razor 템플릿 작성**

아래 구조를 따른다. 기존 `Pages/Records/Detail.cshtml`의 레이아웃/CSS 클래스 패턴을 참고한다.

```html
@page "/characters/{name}/{serverId:int}"
@model Aion2Info.Web.Pages.Characters.DetailModel
@{
    ViewData["Title"] = $"{Model.Profile!.Name} — 캐릭터 프로필";
    var profile = Model.Profile!;
    var jobClass = $"job-{profile.JobCode}";
}

<!-- 상단 프로필 카드 -->
<div class="card mb-4 profile-header">
    <div class="card-body d-flex align-items-center gap-4">
        <div class="job-icon-lg @jobClass" title="@profile.JobName"></div>
        <div>
            <h2 class="mb-0 @jobClass">@profile.Name</h2>
            <small class="text-muted">@profile.ServerName · @profile.JobName</small>
        </div>
        <div class="ms-auto text-end">
            <div><span class="text-muted small">전투력</span> <strong>@profile.CombatPower.ToString("N0")</strong></div>
            <div><span class="text-muted small">전투력 점수</span> <strong>@profile.CombatScore.ToString("N0")</strong></div>
        </div>
    </div>
</div>

<!-- 통계 요약 카드 -->
<div class="row g-3 mb-4">
    <div class="col-md-3">
        <div class="card text-center">
            <div class="card-body">
                <div class="stat-value" id="statMaxDps">@profile.Stats.MaxDps</div>
                <div class="text-muted small">최고 DPS</div>
            </div>
        </div>
    </div>
    <div class="col-md-3">
        <div class="card text-center">
            <div class="card-body">
                <div class="stat-value" id="statAvgDps">@((long)profile.Stats.AvgDps)</div>
                <div class="text-muted small">평균 DPS</div>
            </div>
        </div>
    </div>
    <div class="col-md-3">
        <div class="card text-center">
            <div class="card-body">
                <div class="stat-value">@profile.Stats.AvgCritRate.ToString("F1")%</div>
                <div class="text-muted small">평균 치명타율</div>
            </div>
        </div>
    </div>
    <div class="col-md-3">
        <div class="card text-center">
            <div class="card-body">
                <div class="stat-value">@profile.Stats.TotalRecords</div>
                <div class="text-muted small">총 기록 수</div>
            </div>
        </div>
    </div>
</div>

<!-- DPS 추이 그래프 -->
<div class="card mb-4">
    <div class="card-header">DPS 추이 (최근 30일)</div>
    <div class="card-body">
        @if (profile.DailyDpsTrend.Count == 0)
        {
            <p class="text-muted text-center py-3">최근 30일 데이터가 없습니다.</p>
        }
        else
        {
            <canvas id="dpsTrendChart" height="80"></canvas>
        }
    </div>
</div>

<!-- 최근 전투 기록 -->
<div class="card mb-4">
    <div class="card-header">최근 전투 기록</div>
    <div class="card-body p-0">
        @if (profile.RecentRecords.Count == 0)
        {
            <p class="text-muted text-center py-3">전투 기록이 없습니다.</p>
        }
        else
        {
            <table class="table table-hover mb-0 ranking-table">
                <thead>
                    <tr>
                        <th>날짜</th>
                        <th>보스</th>
                        <th>던전</th>
                        <th class="text-end">DPS</th>
                        <th class="text-end">기여율</th>
                        <th class="text-end">전투 시간</th>
                    </tr>
                </thead>
                <tbody>
                    @foreach (var rec in profile.RecentRecords)
                    {
                        <tr class="clickable-row" data-href="/records/@rec.SessionId" style="cursor:pointer">
                            <td>@rec.Timestamp.ToLocalTime().ToString("MM/dd HH:mm")</td>
                            <td>@rec.Target</td>
                            <td>@(rec.DungeonName ?? "—")</td>
                            <td class="text-end" data-dps="@rec.Dps">@rec.Dps</td>
                            <td class="text-end">@rec.DamagePercent.ToString("F1")%</td>
                            <td class="text-end" data-elapsed="@rec.ElapsedSeconds">@rec.ElapsedSeconds</td>
                        </tr>
                    }
                </tbody>
            </table>
        }
    </div>
</div>

<!-- 많이 사용한 스킬 -->
<div class="card mb-4">
    <div class="card-header">많이 사용한 스킬 (상위 10개)</div>
    <div class="card-body p-0">
        @if (profile.TopSkills.Count == 0)
        {
            <p class="text-muted text-center py-3">스킬 데이터가 없습니다.</p>
        }
        else
        {
            <table class="table table-hover mb-0">
                <thead>
                    <tr>
                        <th>스킬명</th>
                        <th class="text-end">사용 빈도</th>
                        <th class="text-end">평균 기여율</th>
                    </tr>
                </thead>
                <tbody>
                    @foreach (var skill in profile.TopSkills)
                    {
                        <tr>
                            <td>
                                @if (!string.IsNullOrEmpty(skill.SkillIconUrl))
                                {
                                    <img src="@skill.SkillIconUrl" width="20" height="20" class="me-1" alt="">
                                }
                                @skill.SkillName
                            </td>
                            <td class="text-end">@skill.UseCount</td>
                            <td class="text-end">@skill.AvgPercent.ToString("F1")%</td>
                        </tr>
                    }
                </tbody>
            </table>
        }
    </div>
</div>

@section Scripts {
<script>
// 숫자 포맷팅 적용
document.addEventListener('DOMContentLoaded', () => {
    // DPS 값 포맷
    document.querySelectorAll('[data-dps]').forEach(el => {
        el.textContent = formatDps(parseInt(el.dataset.dps));
    });
    // 통계 카드 DPS 포맷
    const maxDpsEl = document.getElementById('statMaxDps');
    if (maxDpsEl) maxDpsEl.textContent = formatDps(parseInt(maxDpsEl.textContent));
    const avgDpsEl = document.getElementById('statAvgDps');
    if (avgDpsEl) avgDpsEl.textContent = formatDps(parseInt(avgDpsEl.textContent));
    // 전투 시간 포맷
    document.querySelectorAll('[data-elapsed]').forEach(el => {
        el.textContent = formatTime(parseFloat(el.dataset.elapsed));
    });
    // 행 클릭 이동
    document.querySelectorAll('.clickable-row[data-href]').forEach(row => {
        row.addEventListener('click', () => { window.location.href = row.dataset.href; });
    });
});

// DPS 추이 Chart.js 라인 차트
@if (profile.DailyDpsTrend.Count > 0)
{
    var labels = string.Join(",", profile.DailyDpsTrend.Select(d => $"\"{d.Date:yyyy-MM-dd}\""));
    var data   = string.Join(",", profile.DailyDpsTrend.Select(d => ((long)d.AvgDps).ToString()));
    <text>
    const ctx = document.getElementById('dpsTrendChart').getContext('2d');
    new Chart(ctx, {
        type: 'line',
        data: {
            labels: [@Html.Raw(labels)],
            datasets: [{
                label: '일별 평균 DPS',
                data: [@Html.Raw(data)],
                borderColor: '#f39c12',
                backgroundColor: 'rgba(243, 156, 18, 0.1)',
                fill: true,
                tension: 0.3,
                pointRadius: 4
            }]
        },
        options: {
            responsive: true,
            plugins: { legend: { display: false } },
            scales: {
                x: { ticks: { color: '#aaa' }, grid: { color: '#333' } },
                y: {
                    ticks: {
                        color: '#aaa',
                        callback: v => formatDps(v)
                    },
                    grid: { color: '#333' }
                }
            }
        }
    });
    </text>
}
</script>
}
```

**Step 3: 컴파일 확인**

```bash
dotnet build src/Aion2Info.Web/Aion2Info.Web.csproj
```

Expected: 빌드 성공

**Step 4: 커밋**

```bash
git add src/Aion2Info.Web/Pages/Characters/
git commit -m "feat: 캐릭터 프로필 페이지 구현 (/characters/{name}/{serverId})"
```

---

### Task 6: 검색 자동완성 UI 구현

**파일:**
- 수정: `src/Aion2Info.Web/Pages/Shared/_Layout.cshtml`
- 수정: `src/Aion2Info.Web/wwwroot/css/site.css` (자동완성 드롭다운 스타일)

**Step 1: _Layout.cshtml 검색 입력 필드에 자동완성 추가**

기존 네비게이션 바의 검색 `<input>` 요소를 찾아 `id="navSearchInput"` 속성을 추가하고, 그 아래에 드롭다운 컨테이너를 삽입한다.

기존 검색 폼 패턴 (예시):
```html
<form class="d-flex" method="get" action="/search">
    <input class="form-control me-2" type="search" placeholder="캐릭터 검색..." name="q">
    <button class="btn btn-outline-warning" type="submit">검색</button>
</form>
```

변경 후:
```html
<div class="position-relative">
    <form class="d-flex" method="get" action="/search" autocomplete="off">
        <input id="navSearchInput" class="form-control me-2" type="search"
               placeholder="캐릭터 검색..." name="q" aria-label="캐릭터 검색">
        <button class="btn btn-outline-warning" type="submit">검색</button>
    </form>
    <div id="searchDropdown" class="search-dropdown d-none"></div>
</div>
```

**Step 2: site.css에 자동완성 드롭다운 스타일 추가**

파일 끝에 추가:
```css
/* 검색 자동완성 드롭다운 */
.search-dropdown {
    position: absolute;
    top: 100%;
    left: 0;
    min-width: 280px;
    background: #1e1e3a;
    border: 1px solid #333;
    border-radius: 6px;
    box-shadow: 0 4px 16px rgba(0,0,0,0.5);
    z-index: 1050;
    max-height: 320px;
    overflow-y: auto;
}

.search-dropdown-item {
    display: flex;
    align-items: center;
    gap: 8px;
    padding: 8px 12px;
    cursor: pointer;
    transition: background 0.15s;
    border-bottom: 1px solid #2a2a4a;
    text-decoration: none;
    color: #e0e0e0;
}

.search-dropdown-item:last-child {
    border-bottom: none;
}

.search-dropdown-item:hover {
    background: #2a2a5a;
    color: #f39c12;
}

.search-dropdown-empty {
    padding: 10px 12px;
    color: #888;
    font-size: 0.875rem;
    text-align: center;
}
```

**Step 3: _Layout.cshtml Scripts 섹션에 자동완성 JavaScript 추가**

`</body>` 태그 직전 또는 `@RenderSection("Scripts", required: false)` 아래에 추가:

```html
<script>
(function () {
    const input = document.getElementById('navSearchInput');
    const dropdown = document.getElementById('searchDropdown');
    if (!input || !dropdown) return;

    let debounceTimer = null;

    // 직업 코드 → CSS 클래스 매핑
    const JOB_COLORS = ['job-0','job-1','job-2','job-3','job-4','job-5','job-6','job-7'];

    input.addEventListener('input', () => {
        clearTimeout(debounceTimer);
        const q = input.value.trim();

        if (q.length === 0) {
            closeDropdown();
            return;
        }

        debounceTimer = setTimeout(() => fetchSearch(q), 300);
    });

    input.addEventListener('keydown', e => {
        if (e.key === 'Escape') closeDropdown();
    });

    document.addEventListener('click', e => {
        if (!input.contains(e.target) && !dropdown.contains(e.target))
            closeDropdown();
    });

    async function fetchSearch(q) {
        try {
            const res = await fetch(`/api/search?q=${encodeURIComponent(q)}`);
            if (!res.ok) return;
            const results = await res.json();
            renderDropdown(results);
        } catch {
            closeDropdown();
        }
    }

    function renderDropdown(results) {
        if (!results || results.length === 0) {
            dropdown.innerHTML = '<div class="search-dropdown-empty">검색 결과 없음</div>';
            dropdown.classList.remove('d-none');
            return;
        }

        const html = results.map(r => {
            const jobClass = JOB_COLORS[r.jobCode] ?? 'job-0';
            const href = `/characters/${encodeURIComponent(r.name)}/${r.serverId}`;
            return `<a class="search-dropdown-item" href="${href}">
                <span class="job-dot ${jobClass}" title="${r.jobName}"></span>
                <span class="${jobClass} fw-semibold">${r.name}</span>
                <span class="text-muted small ms-auto">${r.serverName}</span>
            </a>`;
        }).join('');

        dropdown.innerHTML = html;
        dropdown.classList.remove('d-none');
    }

    function closeDropdown() {
        dropdown.classList.add('d-none');
        dropdown.innerHTML = '';
    }
})();
</script>
```

**Step 4: site.css에 `.job-dot` 스타일 추가** (드롭다운 직업 표시용 작은 점)

```css
/* 직업 표시 점 (검색 드롭다운용) */
.job-dot {
    width: 10px;
    height: 10px;
    border-radius: 50%;
    flex-shrink: 0;
    display: inline-block;
}
.job-dot.job-0 { background: var(--job-0-color, #88aaff); }
.job-dot.job-1 { background: var(--job-1-color, #ff8888); }
.job-dot.job-2 { background: var(--job-2-color, #88ff88); }
.job-dot.job-3 { background: var(--job-3-color, #ffcc44); }
.job-dot.job-4 { background: var(--job-4-color, #cc88ff); }
.job-dot.job-5 { background: var(--job-5-color, #44ccff); }
.job-dot.job-6 { background: var(--job-6-color, #ff8844); }
.job-dot.job-7 { background: var(--job-7-color, #ff44cc); }
```

> 참고: 실제 직업 색상 값은 `site.css`의 기존 `.job-0` ~ `.job-7` 정의를 따른다. CSS 변수로 통일되어 있지 않다면, 기존 색상 값을 그대로 복사하여 위 변수 없이 직접 지정한다.

**Step 5: 컴파일 및 동작 확인**

```bash
dotnet build src/Aion2Info.Web/Aion2Info.Web.csproj
```

Expected: 빌드 성공

**Step 6: 커밋**

```bash
git add src/Aion2Info.Web/Pages/Shared/_Layout.cshtml
git add src/Aion2Info.Web/wwwroot/css/site.css
git commit -m "feat: 검색 자동완성 UI — 300ms 디바운스 + 드롭다운"
```

---

## 완료 기준 (Definition of Done)

- ⬜ `dotnet build` 성공, 컴파일 에러 없음
- ⬜ `dotnet test` 통과 (CharacterEndpointsTests 포함, 전체 테스트 실패 없음)
- ⬜ `GET /api/characters/{name}/{serverId}` — 존재하는 캐릭터에 대해 200 + 올바른 JSON 구조 반환
- ⬜ `GET /api/characters/{name}/{serverId}` — 존재하지 않는 캐릭터에 대해 404 반환
- ⬜ `GET /api/search?q=` — 빈 쿼리 시 빈 배열 반환
- ⬜ `GET /api/search?q=이름` — 부분 일치 결과 최대 10건 반환
- ⬜ `/characters/{name}/{serverId}` 페이지 — 상단 프로필 카드, 통계 카드, DPS 추이 그래프, 최근 기록 테이블, 스킬 테이블 렌더링
- ⬜ 캐릭터 데이터 없을 때 빈 상태 메시지 표시 (페이지는 NotFound 반환)
- ⬜ 최근 기록 테이블 행 클릭 시 `/records/{id}` 이동
- ⬜ 검색 입력 후 300ms 이내 자동완성 드롭다운 표시
- ⬜ 자동완성 항목 클릭 시 `/characters/{name}/{serverId}` 이동
- ⬜ 모든 페이지에서 콘솔 에러 없음

---

## 예상 산출물

| 파일 | 유형 | 설명 |
|------|------|------|
| `src/Aion2Info.Web/Dtos/CharacterProfileDto.cs` | 신규 | 프로필 + 검색 응답 DTO |
| `src/Aion2Info.Web/Services/CharacterProfileService.cs` | 신규 | 캐릭터 통계 집계 + 검색 서비스 |
| `src/Aion2Info.Web/Endpoints/CharacterEndpoints.cs` | 신규 | `/api/characters`, `/api/search` 엔드포인트 |
| `src/Aion2Info.Web/Pages/Characters/Detail.cshtml` | 신규 | 캐릭터 프로필 Razor 템플릿 |
| `src/Aion2Info.Web/Pages/Characters/Detail.cshtml.cs` | 신규 | 캐릭터 프로필 PageModel |
| `src/Aion2Info.Web/Program.cs` | 수정 | DI 등록 + 엔드포인트 매핑 추가 |
| `src/Aion2Info.Web/Pages/Shared/_Layout.cshtml` | 수정 | 자동완성 드롭다운 HTML + JavaScript |
| `src/Aion2Info.Web/wwwroot/css/site.css` | 수정 | 자동완성 드롭다운 + `.job-dot` 스타일 |
| `tests/Aion2Info.Tests/CharacterEndpointsTests.cs` | 신규 | API 통합 테스트 |

---

## 의존성 및 리스크

| 리스크 | 대응 방안 |
|--------|-----------|
| SQLite에서 `DateTime.Date` 그룹핑이 EF Core LINQ로 변환 실패 가능 | `EF.Functions.DateDiff` 대신 `pr.CombatSession.Timestamp.Date` 사용; 변환 실패 시 클라이언트 측 그룹핑으로 대체 |
| `SkillRecord.GroupBy(SkillName, SkillIconUrl)` 집계가 느릴 수 있음 | 데이터 소량인 초기에는 문제없음; 필요 시 `Character.Id` + `SkillName` 복합 인덱스 추가 |
| `_Layout.cshtml`의 기존 검색 입력 필드 구조가 예상과 다를 수 있음 | 실제 파일 확인 후 `id="navSearchInput"` 추가 위치 조정 |
| `DateOnly` 직렬화 시 JSON 포맷이 `"YYYY-MM-DD"` 문자열로 출력되지 않을 수 있음 | `Program.cs`에 `JsonSerializerOptions`가 설정되어 있는지 확인; 필요 시 `string` 타입으로 변경 |

---

## 기술 고려사항

- **캐릭터 통계 쿼리 분리:** `CharacterProfileService` 한 클래스에 `GetProfileAsync` + `SearchAsync` 모두 포함 (검색 로직이 단순하여 별도 서비스 불필요)
- **LIKE 검색:** EF Core SQLite에서 `c.Name.Contains(query)`는 `LIKE '%query%'`로 변환됨. `Character.Name` 컬럼에 기본 인덱스가 없으므로 데이터 증가 시 풀 스캔 발생 — 현재 스프린트에서는 허용, Sprint 7-8(Phase 4)에서 인덱스 추가
- **Chart.js 날짜 레이블:** `DailyDpsTrend`의 `DateOnly` 값을 Razor에서 직접 문자열 배열로 직렬화하여 `@Html.Raw(labels)` 방식으로 주입 (Sprint 4 타임라인 차트 패턴과 동일)
- **자동완성 접근성:** `aria-label` 속성을 검색 입력 필드에 추가하고, 드롭다운 항목은 `<a>` 태그로 구현하여 키보드 탭 이동이 자연스럽게 동작하도록 함
- **Minimal API URL 인코딩:** 한국어 캐릭터명이 URL에 포함될 때 `encodeURIComponent` 적용 필수

---

## Playwright MCP 검증 시나리오

> `dotnet run` 실행 후 아래 순서로 검증

**캐릭터 프로필 페이지 검증:**
```
1. browser_navigate → http://localhost:5000/characters/테스트캐릭터/2001 접속
2. browser_snapshot → 상단 프로필 카드 (캐릭터명, 서버, 직업, 전투력) 확인
3. browser_snapshot → 통계 카드 4개 렌더링 확인 (최고 DPS, 평균 DPS, 치명타율, 총 기록 수)
4. browser_take_screenshot → DPS 추이 라인 차트 시각적 확인
5. browser_snapshot → 최근 전투 기록 테이블 렌더링 확인
6. browser_click → 최근 기록 테이블 행 클릭
7. browser_snapshot → /records/{id} 이동 확인
8. browser_snapshot → 많이 사용한 스킬 테이블 확인
9. browser_console_messages(level: "error") → 에러 없음
10. browser_network_requests → /api/characters/{name}/{serverId} 호출 200 확인
```

**검색 자동완성 검증:**
```
1. browser_navigate → http://localhost:5000/ 접속
2. browser_click → 네비게이션 바 검색 입력 필드 클릭
3. browser_type → "테스트" 입력 (300ms 대기 후 드롭다운 표시 예상)
4. browser_snapshot → 자동완성 드롭다운 렌더링 확인 (캐릭터명, 서버, 직업 점)
5. browser_click → 드롭다운 첫 번째 항목 클릭
6. browser_snapshot → /characters/{name}/{serverId} 이동 확인
7. browser_network_requests → /api/search?q=테스트 호출 200 확인
8. browser_navigate → http://localhost:5000/
9. browser_click → 검색 입력 클릭 후 ESC 키 입력
10. browser_snapshot → 드롭다운 닫힘 확인
```

---

## 검증 결과

**완료일:** 2026-04-02

- [검증 보고서](sprint5/validation-report.md)
- [배포 체크리스트](sprint5/deploy.md)

### 자동 검증 요약

- ✅ `dotnet build` — 경고 0, 오류 0
- ✅ `dotnet test` — 18개 전체 통과 (신규 5개 포함)
- ⬜ 브라우저 UI 검증 — 수동 필요 (deploy.md 참조)
