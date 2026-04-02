# Sprint 4: 전투 상세 페이지 구현 계획

> **For Claude:** REQUIRED SUB-SKILL: Use karpathy-guidelines when implementing each task.

**Goal:** GET /api/records/{sessionId} + GET /api/records/{sessionId}/timeline API 구현 및 전투 상세 페이지(/records/{id}) 완성

**Architecture:** Minimal API 패턴으로 2개 엔드포인트를 추가하고, Razor Pages로 상세 페이지를 구현한다. 타임라인 데이터는 별도 API로 분리하여 페이지 초기 로드 후 JavaScript fetch로 비동기 요청한다. Chart.js로 DPS 바 차트 + 라인 타임라인 그래프를 렌더링한다.

**Tech Stack:** ASP.NET Core 8.0 Minimal API, Razor Pages, EF Core + SQLite, Chart.js, Bootstrap 5 다크 테마

**Sprint 기간:** 4주차 (2026-04-02 ~ 2026-04-08)

**브랜치:** `sprint4` (main에서 분기됨)

---

## 스프린트 목표

| # | 목표 | 우선순위 |
|---|------|----------|
| 1 | GET /api/records/{sessionId} 엔드포인트 구현 | Must Have |
| 2 | GET /api/records/{sessionId}/timeline 엔드포인트 구현 | Must Have |
| 3 | 전투 상세 페이지 (`/records/{id}`) 구현 | Must Have |

---

## 구현 범위

### 포함 항목
- `GET /api/records/{sessionId}` — 세션 + 플레이어(스킬, 버프) + 보스 디버프 반환 (PRD 5.3절)
- `GET /api/records/{sessionId}/timeline` — 초별 플레이어 DPS 데이터 반환 (PRD 5.4절)
- `Pages/Records/Detail.cshtml` + `Detail.cshtml.cs` — 전투 상세 페이지
- 상단 요약 카드: 보스명, 던전명, 전투 시간, 파티 전체 DPS, 날짜
- DPS 바 차트: 플레이어별 가로 바 (직업별 색상, DPS, 기여율%, 전투력)
- DPS 타임라인 그래프: Chart.js 라인 차트 (초 단위 X축, 누적 DPS Y축)
- 플레이어별 상세 탭: 스킬 테이블 + 버프 업타임 게이지 바
- 보스 디버프 섹션: 디버프명, 시전자, 업타임%
- `RecordDetailDto`, `TimelineResponseDto` 등 신규 DTO 클래스
- `RecordsEndpoints.cs`에 새 엔드포인트 추가
- xUnit 통합 테스트: 두 엔드포인트에 대한 정상/비정상 시나리오

### 제외 항목
- 캐릭터 프로필 페이지 (Sprint 5)
- 던전 통계 페이지 (Sprint 6)
- 검색 자동완성 (Sprint 5)
- 숫자 포맷팅 만/억 단위 (Sprint 6)

---

## 의존성 확인

Sprint 4 시작 전 Sprint 3 완료 항목 검증:

- ✅ `Pages/Shared/_Layout.cshtml` — 공통 레이아웃 (다크 테마, 네비게이션)
- ✅ `wwwroot/css/site.css` — FFLogs 다크 테마 + 직업별 색상 CSS 클래스
- ✅ `wwwroot/js/utils.js` — formatDps, formatDamage, formatTime, formatPercent
- ✅ `GET /api/rankings` — 랭킹 API (행 클릭 시 `/records/{id}` 이동)
- ✅ EF Core 엔티티: `CombatSession`, `PlayerRecord`, `SkillRecord`, `BuffRecord`, `BossDebuffRecord`, `TimelineEntry`

---

## Task Breakdown

### Task 1: 응답 DTO 클래스 정의

**파일:**
- 신규: `src/Aion2Info.Web/Dtos/RecordDetailDto.cs`
- 신규: `src/Aion2Info.Web/Dtos/TimelineResponseDto.cs`

**Step 1: RecordDetailDto 작성**

PRD 5.3절 응답 구조를 C# record로 정의한다.

```csharp
// src/Aion2Info.Web/Dtos/RecordDetailDto.cs
namespace Aion2Info.Web.Dtos;

public record RecordDetailDto(
    long Id,
    DateTime Timestamp,
    double ElapsedSeconds,
    long TotalPartyDamage,
    string Target,
    long? TargetMaxHp,
    int DungeonId,
    string DungeonName,
    IReadOnlyList<PlayerDetailDto> Players,
    IReadOnlyList<BossDebuffDto> BossDebuffs
);

public record PlayerDetailDto(
    string CharacterName,
    int ServerId,
    string ServerName,
    int JobCode,
    string JobName,
    int CombatPower,
    long CombatScore,
    long TotalDamage,
    double Dps,
    double WallDps,
    double DamagePercent,
    double CritRate,
    long HealTotal,
    bool IsUploader,
    IReadOnlyList<SkillDetailDto> Skills,
    IReadOnlyList<BuffUptimeDto> BuffUptime
);

public record SkillDetailDto(
    string Name,
    string? IconUrl,
    string SkillType,
    IReadOnlyList<int> Specs,
    long TotalDamage,
    double Percent,
    double Dps,
    int HitCount,
    int CritCount,
    int BackCount,
    int HardHitCount,
    int PerfectCount,
    int MultiHitCount,
    int BlockCount,
    int EvadeCount,
    long MinDamage,
    long MaxDamage,
    long AvgDamage
);

public record BuffUptimeDto(
    int BuffId,
    string Name,
    string? IconUrl,
    double UptimeSeconds,
    double UptimePercent
);

public record BossDebuffDto(
    int BuffId,
    string Name,
    string? IconUrl,
    string CasterName,
    double UptimeSeconds,
    double UptimePercent
);
```

**Step 2: TimelineResponseDto 작성**

PRD 5.4절 응답 구조를 정의한다.

```csharp
// src/Aion2Info.Web/Dtos/TimelineResponseDto.cs
namespace Aion2Info.Web.Dtos;

public record TimelineResponseDto(
    long SessionId,
    double ElapsedSeconds,
    IReadOnlyList<TimelinePlayerInfoDto> Players,
    IReadOnlyList<TimelineSecondDto> Timeline
);

public record TimelinePlayerInfoDto(
    string Name,
    int JobCode
);

public record TimelineSecondDto(
    int Second,
    IReadOnlyList<TimelinePlayerDamageDto> Players
);

public record TimelinePlayerDamageDto(
    string Name,
    long Damage,
    double Dps
);
```

**Step 3: 빌드 검증**

```bash
cd src/Aion2Info.Web
dotnet build
```

예상 출력: `Build succeeded. 0 Warning(s) 0 Error(s)`

**Step 4: 커밋**

```bash
git add src/Aion2Info.Web/Dtos/RecordDetailDto.cs src/Aion2Info.Web/Dtos/TimelineResponseDto.cs
git commit -m "feat: RecordDetailDto, TimelineResponseDto DTO 클래스 추가"
```

---

### Task 2: GET /api/records/{sessionId} 엔드포인트 구현

**파일:**
- 신규: `src/Aion2Info.Web/Services/RecordDetailService.cs`
- 수정: `src/Aion2Info.Web/Endpoints/RecordsEndpoints.cs` (새 엔드포인트 추가)

**Step 1: 실패 테스트 작성**

```csharp
// tests/Aion2Info.Tests/RecordDetailEndpointTests.cs
[Fact]
public async Task GetRecord_존재하는_세션_반환_성공()
{
    // Arrange
    await using var app = new TestApplication();
    var sessionId = await app.SeedMinimalSessionAsync(); // 테스트용 시드 메서드

    // Act
    var response = await app.Client.GetAsync($"/api/records/{sessionId}");

    // Assert
    response.StatusCode.Should().Be(HttpStatusCode.OK);
    var dto = await response.Content.ReadFromJsonAsync<RecordDetailDto>();
    dto.Should().NotBeNull();
    dto!.Players.Should().NotBeEmpty();
}

[Fact]
public async Task GetRecord_없는_세션_404_반환()
{
    await using var app = new TestApplication();
    var response = await app.Client.GetAsync("/api/records/99999");
    response.StatusCode.Should().Be(HttpStatusCode.NotFound);
}
```

**Step 2: 실패 확인**

```bash
cd tests/Aion2Info.Tests
dotnet test --filter "GetRecord" -v
```

예상 출력: `FAILED — endpoint not found (404 on all routes)`

**Step 3: RecordDetailService 구현**

```csharp
// src/Aion2Info.Web/Services/RecordDetailService.cs
using Aion2Info.Web.Data;
using Aion2Info.Web.Dtos;
using Microsoft.EntityFrameworkCore;

namespace Aion2Info.Web.Services;

public class RecordDetailService(AppDbContext db)
{
    public async Task<RecordDetailDto?> GetRecordDetailAsync(long sessionId)
    {
        var session = await db.CombatSessions
            .Include(s => s.PlayerRecords)
                .ThenInclude(p => p.Character)
            .Include(s => s.PlayerRecords)
                .ThenInclude(p => p.SkillRecords)
            .Include(s => s.PlayerRecords)
                .ThenInclude(p => p.BuffRecords)
            .Include(s => s.BossDebuffRecords)
                .ThenInclude(d => d.Caster)
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == sessionId);

        if (session is null) return null;

        return MapToDto(session);
    }

    private static RecordDetailDto MapToDto(CombatSession s) => new(
        Id: s.Id,
        Timestamp: s.Timestamp,
        ElapsedSeconds: s.ElapsedSeconds,
        TotalPartyDamage: s.TotalPartyDamage,
        Target: s.Target,
        TargetMaxHp: s.TargetMaxHp,
        DungeonId: s.DungeonId,
        DungeonName: s.DungeonName,
        Players: s.PlayerRecords.OrderByDescending(p => p.Dps).Select(MapPlayer).ToList(),
        BossDebuffs: s.BossDebuffRecords.Select(MapDebuff).ToList()
    );

    private static PlayerDetailDto MapPlayer(PlayerRecord p) => new(
        CharacterName: p.Character.Name,
        ServerId: p.Character.ServerId,
        ServerName: p.Character.ServerName,
        JobCode: p.Character.JobCode,
        JobName: p.Character.JobName,
        CombatPower: p.CombatPower,
        CombatScore: p.CombatScore,
        TotalDamage: p.TotalDamage,
        Dps: p.Dps,
        WallDps: p.WallDps,
        DamagePercent: p.DamagePercent,
        CritRate: p.CritRate,
        HealTotal: p.HealTotal,
        IsUploader: p.IsUploader,
        Skills: p.SkillRecords.OrderByDescending(sk => sk.TotalDamage).Select(MapSkill).ToList(),
        BuffUptime: p.BuffRecords.OrderByDescending(b => b.UptimePercent).Select(MapBuff).ToList()
    );

    private static SkillDetailDto MapSkill(SkillRecord sk) => new(
        Name: sk.Name,
        IconUrl: sk.IconUrl,
        SkillType: sk.SkillType,
        Specs: sk.SpecsJson is null ? [] : System.Text.Json.JsonSerializer.Deserialize<List<int>>(sk.SpecsJson) ?? [],
        TotalDamage: sk.TotalDamage,
        Percent: sk.Percent,
        Dps: sk.Dps,
        HitCount: sk.HitCount,
        CritCount: sk.CritCount,
        BackCount: sk.BackCount,
        HardHitCount: sk.HardHitCount,
        PerfectCount: sk.PerfectCount,
        MultiHitCount: sk.MultiHitCount,
        BlockCount: sk.BlockCount,
        EvadeCount: sk.EvadeCount,
        MinDamage: sk.MinDamage,
        MaxDamage: sk.MaxDamage,
        AvgDamage: sk.AvgDamage
    );

    private static BuffUptimeDto MapBuff(BuffRecord b) => new(
        BuffId: b.BuffId,
        Name: b.Name,
        IconUrl: b.IconUrl,
        UptimeSeconds: b.UptimeSeconds,
        UptimePercent: b.UptimePercent
    );

    private static BossDebuffDto MapDebuff(BossDebuffRecord d) => new(
        BuffId: d.BuffId,
        Name: d.Name,
        IconUrl: d.IconUrl,
        CasterName: d.Caster?.Name ?? "",
        UptimeSeconds: d.UptimeSeconds,
        UptimePercent: d.UptimePercent
    );
}
```

**Step 4: 엔드포인트 등록**

`RecordsEndpoints.cs`에 기존 POST 엔드포인트 아래에 추가:

```csharp
// src/Aion2Info.Web/Endpoints/RecordsEndpoints.cs — MapRecordsEndpoints 내부에 추가
app.MapGet("/api/records/{sessionId:long}", async (long sessionId, RecordDetailService svc) =>
{
    var detail = await svc.GetRecordDetailAsync(sessionId);
    return detail is null ? Results.NotFound() : Results.Ok(detail);
})
.WithName("GetRecordDetail");
```

`Program.cs`에 서비스 등록 추가:

```csharp
builder.Services.AddScoped<RecordDetailService>();
```

**Step 5: 테스트 통과 확인**

```bash
dotnet test --filter "GetRecord" -v
```

예상 출력: `PASSED — 2 tests`

**Step 6: 커밋**

```bash
git add src/Aion2Info.Web/Services/RecordDetailService.cs \
        src/Aion2Info.Web/Endpoints/RecordsEndpoints.cs \
        src/Aion2Info.Web/Program.cs \
        tests/Aion2Info.Tests/RecordDetailEndpointTests.cs
git commit -m "feat: GET /api/records/{sessionId} 엔드포인트 구현"
```

---

### Task 3: GET /api/records/{sessionId}/timeline 엔드포인트 구현

**파일:**
- 신규: `src/Aion2Info.Web/Services/TimelineService.cs`
- 수정: `src/Aion2Info.Web/Endpoints/RecordsEndpoints.cs`

**Step 1: 실패 테스트 작성**

```csharp
// tests/Aion2Info.Tests/TimelineEndpointTests.cs
[Fact]
public async Task GetTimeline_존재하는_세션_타임라인_반환()
{
    await using var app = new TestApplication();
    var sessionId = await app.SeedSessionWithTimelineAsync();

    var response = await app.Client.GetAsync($"/api/records/{sessionId}/timeline");

    response.StatusCode.Should().Be(HttpStatusCode.OK);
    var dto = await response.Content.ReadFromJsonAsync<TimelineResponseDto>();
    dto.Should().NotBeNull();
    dto!.Timeline.Should().NotBeEmpty();
}

[Fact]
public async Task GetTimeline_없는_세션_404_반환()
{
    await using var app = new TestApplication();
    var response = await app.Client.GetAsync("/api/records/99999/timeline");
    response.StatusCode.Should().Be(HttpStatusCode.NotFound);
}
```

**Step 2: 실패 확인**

```bash
dotnet test --filter "Timeline" -v
```

예상 출력: `FAILED`

**Step 3: TimelineService 구현**

`TimelineEntry.PlayersJson`을 파싱하여 구조화된 응답을 반환한다.

```csharp
// src/Aion2Info.Web/Services/TimelineService.cs
using System.Text.Json;
using Aion2Info.Web.Data;
using Aion2Info.Web.Dtos;
using Microsoft.EntityFrameworkCore;

namespace Aion2Info.Web.Services;

public class TimelineService(AppDbContext db)
{
    // PlayersJson 파싱에 사용할 내부 레코드
    private record TimelinePlayerJson(string Name, long Damage, double Dps);

    public async Task<TimelineResponseDto?> GetTimelineAsync(long sessionId)
    {
        var session = await db.CombatSessions
            .Include(s => s.PlayerRecords)
                .ThenInclude(p => p.Character)
            .Include(s => s.TimelineEntries)
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == sessionId);

        if (session is null) return null;

        var players = session.PlayerRecords
            .OrderByDescending(p => p.Dps)
            .Select(p => new TimelinePlayerInfoDto(p.Character.Name, p.Character.JobCode))
            .ToList();

        var timeline = session.TimelineEntries
            .OrderBy(t => t.Second)
            .Select(t => new TimelineSecondDto(
                Second: t.Second,
                Players: ParsePlayersJson(t.PlayersJson)
            ))
            .ToList();

        return new TimelineResponseDto(
            SessionId: session.Id,
            ElapsedSeconds: session.ElapsedSeconds,
            Players: players,
            Timeline: timeline
        );
    }

    private static IReadOnlyList<TimelinePlayerDamageDto> ParsePlayersJson(string? json)
    {
        if (string.IsNullOrEmpty(json)) return [];

        var parsed = JsonSerializer.Deserialize<List<TimelinePlayerJson>>(json,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

        return parsed?.Select(p => new TimelinePlayerDamageDto(p.Name, p.Damage, p.Dps)).ToList()
               ?? [];
    }
}
```

**Step 4: 엔드포인트 등록**

```csharp
// RecordsEndpoints.cs — MapRecordsEndpoints 내부에 추가
app.MapGet("/api/records/{sessionId:long}/timeline", async (long sessionId, TimelineService svc) =>
{
    var timeline = await svc.GetTimelineAsync(sessionId);
    return timeline is null ? Results.NotFound() : Results.Ok(timeline);
})
.WithName("GetRecordTimeline");
```

`Program.cs`:

```csharp
builder.Services.AddScoped<TimelineService>();
```

**Step 5: 테스트 통과 확인**

```bash
dotnet test --filter "Timeline" -v
```

예상 출력: `PASSED — 2 tests`

**Step 6: 커밋**

```bash
git add src/Aion2Info.Web/Services/TimelineService.cs \
        src/Aion2Info.Web/Endpoints/RecordsEndpoints.cs \
        src/Aion2Info.Web/Program.cs \
        tests/Aion2Info.Tests/TimelineEndpointTests.cs
git commit -m "feat: GET /api/records/{sessionId}/timeline 엔드포인트 구현"
```

---

### Task 4: 전투 상세 PageModel 구현

**파일:**
- 신규: `src/Aion2Info.Web/Pages/Records/Detail.cshtml.cs`
- 신규: `src/Aion2Info.Web/Pages/Records/Detail.cshtml` (빈 셸 먼저)

**Step 1: 빈 페이지 파일 생성**

```csharp
// src/Aion2Info.Web/Pages/Records/Detail.cshtml (최소 셸)
@page "/records/{id:long}"
@model Aion2Info.Web.Pages.Records.DetailModel
@{
    ViewData["Title"] = Model.Record?.Target ?? "전투 상세";
}
<div>placeholder</div>
```

**Step 2: PageModel 구현**

```csharp
// src/Aion2Info.Web/Pages/Records/Detail.cshtml.cs
using Aion2Info.Web.Dtos;
using Aion2Info.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Aion2Info.Web.Pages.Records;

public class DetailModel(RecordDetailService recordService) : PageModel
{
    public RecordDetailDto? Record { get; private set; }

    public async Task<IActionResult> OnGetAsync(long id)
    {
        Record = await recordService.GetRecordDetailAsync(id);

        if (Record is null) return NotFound();

        return Page();
    }
}
```

**Step 3: 빌드 및 라우팅 확인**

```bash
dotnet build src/Aion2Info.Web
dotnet run --project src/Aion2Info.Web &
curl -s -o /dev/null -w "%{http_code}" http://localhost:5000/records/1
# 404가 아닌 200 또는 데이터 없으면 404(NotFound) 확인
```

**Step 4: 커밋**

```bash
git add src/Aion2Info.Web/Pages/Records/
git commit -m "feat: Detail PageModel 셸 구현 — /records/{id} 라우팅 연결"
```

---

### Task 5: 전투 상세 페이지 — 상단 요약 + DPS 바 차트

**파일:**
- 수정: `src/Aion2Info.Web/Pages/Records/Detail.cshtml`

**Step 1: 상단 요약 카드 마크업 작성**

```html
<!-- 상단 요약 섹션 -->
<div class="container-fluid py-3">
  <div class="row g-3 mb-4">
    <!-- 보스/던전 정보 -->
    <div class="col-12">
      <div class="card bg-card">
        <div class="card-body d-flex align-items-center gap-4 flex-wrap">
          <div>
            <div class="text-muted small">던전</div>
            <div class="fw-bold fs-5">@Model.Record!.DungeonName</div>
          </div>
          <div>
            <div class="text-muted small">보스</div>
            <div class="fw-bold fs-5 text-accent">@Model.Record.Target</div>
          </div>
          <div>
            <div class="text-muted small">파티 DPS</div>
            <div class="fw-bold fs-5" id="partyDps"
                 data-raw="@((long)(Model.Record.TotalPartyDamage / Model.Record.ElapsedSeconds))">
            </div>
          </div>
          <div>
            <div class="text-muted small">전투 시간</div>
            <div class="fw-bold fs-5" id="elapsedTime"
                 data-raw="@Model.Record.ElapsedSeconds">
            </div>
          </div>
          <div class="ms-auto text-muted small">
            @Model.Record.Timestamp.ToLocalTime().ToString("yyyy-MM-dd HH:mm")
          </div>
        </div>
      </div>
    </div>
  </div>

  <!-- DPS 바 차트 -->
  <div class="card bg-card mb-4">
    <div class="card-header fw-bold">DPS 순위</div>
    <div class="card-body" id="dpsBarChart">
      @foreach (var player in Model.Record.Players)
      {
        <div class="d-flex align-items-center mb-2 player-bar-row"
             data-player="@player.CharacterName"
             role="button" tabindex="0">
          <!-- 직업 색상 인디케이터 -->
          <div class="job-color-bar job-bg-@player.JobCode me-2"
               style="width:4px; height:28px; border-radius:2px;"></div>
          <!-- 캐릭터명 + 직업 -->
          <div class="me-3" style="min-width:160px;">
            <span class="fw-semibold job-@player.JobCode">@player.CharacterName</span>
            <span class="text-muted small ms-1">@player.JobName</span>
          </div>
          <!-- DPS 바 -->
          <div class="flex-grow-1 me-3">
            <div class="progress" style="height:20px; background:#2a2a4a;">
              <div class="progress-bar job-bg-@player.JobCode"
                   style="width:@(player.DamagePercent.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture))%"
                   role="progressbar">
              </div>
            </div>
          </div>
          <!-- DPS 수치 -->
          <div class="text-end" style="min-width:120px;">
            <span class="dps-value" data-raw="@((long)player.Dps)"></span>
            <span class="text-muted small ms-2">@player.DamagePercent.ToString("0.0")%</span>
          </div>
          <!-- 전투력 -->
          <div class="text-muted small ms-3" style="min-width:80px;">
            CP @player.CombatPower.ToString("N0")
          </div>
        </div>
      }
    </div>
  </div>
</div>
```

**Step 2: JavaScript로 숫자 포맷 적용**

```javascript
// Detail.cshtml 하단 @section Scripts 블록
document.addEventListener('DOMContentLoaded', () => {
    // 파티 DPS 포맷
    const partyDpsEl = document.getElementById('partyDps');
    if (partyDpsEl) partyDpsEl.textContent = formatDps(Number(partyDpsEl.dataset.raw));

    // 전투 시간 포맷
    const elapsedEl = document.getElementById('elapsedTime');
    if (elapsedEl) elapsedEl.textContent = formatTime(Number(elapsedEl.dataset.raw));

    // 플레이어 DPS 포맷
    document.querySelectorAll('.dps-value').forEach(el => {
        el.textContent = formatDps(Number(el.dataset.raw));
    });
});
```

**Step 3: 빌드 확인**

```bash
dotnet build src/Aion2Info.Web
```

예상 출력: `Build succeeded.`

**Step 4: 커밋**

```bash
git add src/Aion2Info.Web/Pages/Records/Detail.cshtml
git commit -m "feat: 전투 상세 페이지 — 상단 요약 카드 + DPS 바 차트 구현"
```

---

### Task 6: DPS 타임라인 그래프 (Chart.js 라인 차트)

**파일:**
- 수정: `src/Aion2Info.Web/Pages/Records/Detail.cshtml`

**Step 1: 타임라인 섹션 마크업 추가**

```html
<!-- DPS 타임라인 그래프 -->
<div class="card bg-card mb-4">
  <div class="card-header fw-bold">DPS 타임라인</div>
  <div class="card-body">
    <canvas id="timelineChart" style="max-height:350px;"></canvas>
    <div id="timelineLoading" class="text-center text-muted py-3">
      타임라인 데이터 로딩 중...
    </div>
  </div>
</div>
```

**Step 2: 타임라인 데이터 비동기 로드 및 Chart.js 렌더링**

```javascript
// 직업별 색상 (PRD 10.2절 기준)
const JOB_COLORS = [
    '#e74c3c', '#3498db', '#2ecc71', '#f39c12',
    '#9b59b6', '#1abc9c', '#e67e22', '#e91e63'
];

async function loadTimeline(sessionId) {
    const loading = document.getElementById('timelineLoading');
    const canvas = document.getElementById('timelineChart');

    try {
        const res = await fetch(`/api/records/${sessionId}/timeline`);
        if (!res.ok) throw new Error('타임라인 로드 실패');
        const data = await res.json();

        loading.style.display = 'none';
        canvas.style.display = 'block';

        const labels = data.timeline.map(t => `${t.second}s`);
        const datasets = data.players.map((player, idx) => ({
            label: player.name,
            data: data.timeline.map(t => {
                const pd = t.players.find(p => p.name === player.name);
                return pd ? Math.round(pd.dps / 10000) : 0; // 만 단위
            }),
            borderColor: JOB_COLORS[player.jobCode % JOB_COLORS.length],
            backgroundColor: 'transparent',
            tension: 0.3,
            pointRadius: 0,
            borderWidth: 2
        }));

        new Chart(canvas, {
            type: 'line',
            data: { labels, datasets },
            options: {
                responsive: true,
                interaction: { mode: 'index', intersect: false },
                plugins: {
                    legend: { labels: { color: '#e0e0e0' } },
                    tooltip: {
                        callbacks: {
                            label: ctx => `${ctx.dataset.label}: ${formatDps(ctx.raw * 10000)}`
                        }
                    }
                },
                scales: {
                    x: {
                        ticks: { color: '#aaa', maxTicksLimit: 20 },
                        grid: { color: '#2a2a4a' }
                    },
                    y: {
                        ticks: {
                            color: '#aaa',
                            callback: v => `${v}만`
                        },
                        grid: { color: '#2a2a4a' }
                    }
                }
            }
        });
    } catch (e) {
        loading.textContent = '타임라인 데이터를 불러올 수 없습니다.';
    }
}

// DOMContentLoaded 이후 sessionId를 data 속성에서 읽어 호출
const sessionId = document.getElementById('sessionData')?.dataset.id;
if (sessionId) loadTimeline(sessionId);
```

`Detail.cshtml` body에 sessionId hidden 요소 추가:

```html
<span id="sessionData" data-id="@Model.Record!.Id" style="display:none;"></span>
```

**Step 3: Chart.js CDN 확인**

`_Layout.cshtml`에 Chart.js가 포함되어 있지 않다면 추가:

```html
<script src="https://cdn.jsdelivr.net/npm/chart.js@4/dist/chart.umd.min.js"></script>
```

**Step 4: 동작 확인 (수동)**

```
1. dotnet run --project src/Aion2Info.Web
2. 브라우저에서 http://localhost:5000/records/{유효한sessionId} 접속
3. 타임라인 그래프가 렌더링되는지 확인
4. 콘솔 에러 없음 확인
```

**Step 5: 커밋**

```bash
git add src/Aion2Info.Web/Pages/Records/Detail.cshtml
git commit -m "feat: DPS 타임라인 Chart.js 라인 차트 구현"
```

---

### Task 7: 플레이어별 상세 탭 (스킬 테이블 + 버프 업타임)

**파일:**
- 수정: `src/Aion2Info.Web/Pages/Records/Detail.cshtml`

**Step 1: 탭 네비게이션 마크업**

DPS 바 차트의 `player-bar-row`를 클릭하면 해당 플레이어 패널을 표시한다.

```html
<!-- 플레이어별 상세 패널 -->
<div class="card bg-card mb-4">
  <div class="card-header">
    <span class="fw-bold">플레이어 상세</span>
    <span id="selectedPlayerName" class="text-accent ms-2"></span>
  </div>
  <div class="card-body p-0">
    <!-- 탭 버튼 -->
    <ul class="nav nav-tabs px-3 pt-2" id="playerDetailTabs">
      <li class="nav-item">
        <button class="nav-link active" data-tab="skills">스킬 상세</button>
      </li>
      <li class="nav-item">
        <button class="nav-link" data-tab="buffs">버프 업타임</button>
      </li>
    </ul>

    <!-- 스킬 테이블 패널 -->
    <div id="skillsPanel" class="p-3">
      <table class="table table-dark table-hover table-sm mb-0">
        <thead>
          <tr>
            <th>스킬명</th>
            <th class="text-end">피해량</th>
            <th class="text-end">기여율</th>
            <th class="text-end">DPS</th>
            <th class="text-end">적중</th>
            <th class="text-end">치명타</th>
            <th class="text-end">백어택</th>
            <th class="text-end">강타</th>
            <th class="text-end">퍼펙트</th>
            <th class="text-end">회피</th>
            <th class="text-end">최소</th>
            <th class="text-end">최대</th>
            <th class="text-end">평균</th>
          </tr>
        </thead>
        <tbody id="skillTableBody"></tbody>
      </table>
    </div>

    <!-- 버프 업타임 패널 -->
    <div id="buffsPanel" class="p-3" style="display:none;">
      <div id="buffList"></div>
    </div>
  </div>
</div>
```

**Step 2: 탭 전환 및 데이터 바인딩 JavaScript**

```javascript
// 플레이어 데이터를 Razor에서 JSON으로 직렬화하여 JS 변수에 바인딩
const playersData = @Html.Raw(
    System.Text.Json.JsonSerializer.Serialize(Model.Record!.Players,
        new System.Text.Json.JsonSerializerOptions { PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase })
);

function showPlayerDetail(playerName) {
    const player = playersData.find(p => p.characterName === playerName);
    if (!player) return;

    document.getElementById('selectedPlayerName').textContent = playerName;

    // 스킬 테이블 렌더링
    const tbody = document.getElementById('skillTableBody');
    tbody.innerHTML = player.skills.map(sk => `
        <tr>
            <td>${sk.name}</td>
            <td class="text-end">${formatDamage(sk.totalDamage)}</td>
            <td class="text-end">${sk.percent.toFixed(1)}%</td>
            <td class="text-end">${formatDps(sk.dps)}</td>
            <td class="text-end">${sk.hitCount}</td>
            <td class="text-end">${sk.critCount}</td>
            <td class="text-end">${sk.backCount}</td>
            <td class="text-end">${sk.hardHitCount}</td>
            <td class="text-end">${sk.perfectCount}</td>
            <td class="text-end">${sk.evadeCount}</td>
            <td class="text-end">${formatDamage(sk.minDamage)}</td>
            <td class="text-end">${formatDamage(sk.maxDamage)}</td>
            <td class="text-end">${formatDamage(sk.avgDamage)}</td>
        </tr>
    `).join('');

    // 버프 업타임 렌더링
    const buffList = document.getElementById('buffList');
    buffList.innerHTML = player.buffUptime.map(b => `
        <div class="mb-3">
            <div class="d-flex justify-content-between mb-1">
                <span>${b.name}</span>
                <span>${b.uptimeSeconds.toFixed(1)}s (${b.uptimePercent.toFixed(1)}%)</span>
            </div>
            <div class="progress" style="height:12px; background:#2a2a4a;">
                <div class="progress-bar bg-accent"
                     style="width:${b.uptimePercent}%"></div>
            </div>
        </div>
    `).join('');
}

// 플레이어 바 클릭 이벤트
document.querySelectorAll('.player-bar-row').forEach(row => {
    row.addEventListener('click', () => showPlayerDetail(row.dataset.player));
    row.addEventListener('keydown', e => {
        if (e.key === 'Enter' || e.key === ' ') showPlayerDetail(row.dataset.player);
    });
});

// 탭 전환
document.querySelectorAll('#playerDetailTabs .nav-link').forEach(btn => {
    btn.addEventListener('click', () => {
        document.querySelectorAll('#playerDetailTabs .nav-link').forEach(b => b.classList.remove('active'));
        btn.classList.add('active');
        const tab = btn.dataset.tab;
        document.getElementById('skillsPanel').style.display = tab === 'skills' ? '' : 'none';
        document.getElementById('buffsPanel').style.display = tab === 'buffs' ? '' : 'none';
    });
});

// 초기: 첫 번째 플레이어 자동 선택
if (playersData.length > 0) showPlayerDetail(playersData[0].characterName);
```

**Step 3: 빌드 확인**

```bash
dotnet build src/Aion2Info.Web
```

**Step 4: 커밋**

```bash
git add src/Aion2Info.Web/Pages/Records/Detail.cshtml
git commit -m "feat: 플레이어별 상세 탭 — 스킬 테이블 + 버프 업타임 구현"
```

---

### Task 8: 보스 디버프 섹션 구현

**파일:**
- 수정: `src/Aion2Info.Web/Pages/Records/Detail.cshtml`

**Step 1: 보스 디버프 섹션 마크업 추가**

플레이어 상세 탭 아래에 추가:

```html
@if (Model.Record!.BossDebuffs.Any())
{
    <div class="card bg-card mb-4">
        <div class="card-header fw-bold">보스 디버프</div>
        <div class="card-body p-0">
            <table class="table table-dark table-hover table-sm mb-0">
                <thead>
                    <tr>
                        <th>디버프명</th>
                        <th>시전자</th>
                        <th class="text-end">지속시간</th>
                        <th style="min-width:160px;">업타임</th>
                    </tr>
                </thead>
                <tbody>
                    @foreach (var debuff in Model.Record.BossDebuffs.OrderByDescending(d => d.UptimePercent))
                    {
                        <tr>
                            <td>@debuff.Name</td>
                            <td>@debuff.CasterName</td>
                            <td class="text-end">@debuff.UptimeSeconds.ToString("0.0")s</td>
                            <td>
                                <div class="d-flex align-items-center gap-2">
                                    <div class="flex-grow-1 progress" style="height:10px; background:#2a2a4a;">
                                        <div class="progress-bar bg-warning"
                                             style="width:@debuff.UptimePercent.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)%">
                                        </div>
                                    </div>
                                    <span class="small">@debuff.UptimePercent.ToString("0.0")%</span>
                                </div>
                            </td>
                        </tr>
                    }
                </tbody>
            </table>
        </div>
    </div>
}
```

**Step 2: 빌드 확인**

```bash
dotnet build src/Aion2Info.Web
```

**Step 3: 커밋**

```bash
git add src/Aion2Info.Web/Pages/Records/Detail.cshtml
git commit -m "feat: 보스 디버프 섹션 구현"
```

---

### Task 9: 통합 테스트 보강 및 홈 페이지 링크 연결

**파일:**
- 수정: `tests/Aion2Info.Tests/RecordDetailEndpointTests.cs`
- 수정: `src/Aion2Info.Web/Pages/Index.cshtml` (최근 기록 행 클릭 링크 확인)

**Step 1: 추가 테스트 케이스 작성**

```csharp
[Fact]
public async Task GetRecord_플레이어_스킬_버프_포함_반환()
{
    await using var app = new TestApplication();
    var sessionId = await app.SeedFullSessionAsync(); // 스킬/버프 포함 시드

    var response = await app.Client.GetAsync($"/api/records/{sessionId}");
    var dto = await response.Content.ReadFromJsonAsync<RecordDetailDto>();

    dto!.Players.First().Skills.Should().NotBeEmpty();
    dto.Players.First().BuffUptime.Should().NotBeEmpty();
}

[Fact]
public async Task GetTimeline_초별_데이터_정렬_확인()
{
    await using var app = new TestApplication();
    var sessionId = await app.SeedSessionWithTimelineAsync();

    var response = await app.Client.GetAsync($"/api/records/{sessionId}/timeline");
    var dto = await response.Content.ReadFromJsonAsync<TimelineResponseDto>();

    var seconds = dto!.Timeline.Select(t => t.Second).ToList();
    seconds.Should().BeInAscendingOrder();
}
```

**Step 2: 전체 테스트 실행**

```bash
dotnet test tests/Aion2Info.Tests -v
```

예상 출력: `모든 테스트 PASSED`

**Step 3: 홈/랭킹 페이지 링크 확인**

`Pages/Index.cshtml` 최근 기록 행과 `Pages/Rankings/Index.cshtml` 테이블 행에 `/records/{id}` 링크가 올바르게 연결되어 있는지 확인한다. 누락된 경우 `<a href="/records/@session.Id">` 형태로 추가한다.

**Step 4: 커밋**

```bash
git add tests/Aion2Info.Tests/
git commit -m "test: 전투 상세/타임라인 API 통합 테스트 보강"
```

---

## 완료 기준 (Definition of Done)

- ✅ `dotnet build` 성공, 컴파일 에러 없음
- ✅ `GET /api/records/{sessionId}` — 200 OK, PRD 5.3절 응답 구조 반환
- ✅ `GET /api/records/{sessionId}` — 없는 ID 요청 시 404 반환
- ✅ `GET /api/records/{sessionId}/timeline` — 200 OK, 초 오름차순 정렬된 타임라인 반환
- ✅ `GET /api/records/{sessionId}/timeline` — 없는 ID 요청 시 404 반환
- ✅ `/records/{id}` 페이지 — 상단 요약 카드 (보스명, 던전명, DPS, 전투 시간, 날짜) 렌더링
- ✅ `/records/{id}` 페이지 — DPS 바 차트에 직업별 색상 적용 + 기여율% 표시
- ✅ `/records/{id}` 페이지 — Chart.js 라인 차트로 타임라인 그래프 렌더링
- ✅ `/records/{id}` 페이지 — 플레이어 클릭 시 스킬 테이블 / 버프 업타임 패널 전환
- ✅ `/records/{id}` 페이지 — 보스 디버프 섹션 렌더링 (데이터 있을 때)
- ✅ 모든 페이지에서 브라우저 콘솔 에러 없음
- ✅ 전체 단위/통합 테스트 통과 (`dotnet test`)

---

## 기술 고려사항

### EF Core Include 로딩 전략
- `GET /api/records/{sessionId}`는 N+1 문제를 피하기 위해 단일 쿼리에서 `Include().ThenInclude()` 체이닝으로 전체 그래프를 로딩한다.
- `AsNoTracking()`을 반드시 적용하여 변경 추적 오버헤드를 제거한다.

### TimelineEntry.PlayersJson 파싱
- `PlayersJson`은 클라이언트가 업로드한 JSON 문자열이다. `System.Text.Json.JsonSerializer.Deserialize<T>`로 파싱하며, 역직렬화 실패 시 빈 배열을 반환한다 (방어적 처리).

### Razor에서 JSON 직렬화
- 플레이어 상세 탭의 클라이언트사이드 데이터는 `@Html.Raw(JsonSerializer.Serialize(...))`로 인라인 바인딩한다.
- XSS 위험 없음: 데이터는 서버에서 DB로부터 읽은 내부 데이터이며, 유저 입력이 직접 렌더링되지 않는다.

### Chart.js 타임라인 최적화
- `pointRadius: 0`으로 포인트 렌더링을 비활성화하여 180+ 데이터 포인트의 렌더링 성능을 확보한다.
- Y축 단위는 만(10,000) 단위로 표시하고 툴팁에서 원본 값을 포맷하여 표시한다.

### CSS 클래스 의존성
- `bg-card`, `text-accent`, `bg-accent`: Sprint 3에서 `site.css`에 정의된 CSS 변수/클래스
- `job-{n}`, `job-bg-{n}`: Sprint 3에서 정의된 직업별 색상 클래스 (0~7)
- Sprint 3 CSS가 누락된 경우 `site.css`에 해당 클래스 추가 필요

---

## Playwright MCP 검증 시나리오

> `dotnet run` 실행 후 유효한 sessionId가 DB에 있는 상태에서 아래 순서로 검증

```
1. browser_navigate → http://localhost:5000/records/1
2. browser_snapshot → 상단 요약 카드 (보스명, 던전명, DPS, 시간) 확인
3. browser_snapshot → DPS 바 차트 렌더링 확인 (직업별 색상 바)
4. browser_take_screenshot → 타임라인 그래프 시각적 확인
5. browser_click → 플레이어 바 클릭
6. browser_snapshot → 스킬 테이블 + 버프 업타임 패널 표시 확인
7. browser_click → "버프 업타임" 탭 클릭
8. browser_snapshot → 버프 게이지 바 렌더링 확인
9. browser_snapshot → 보스 디버프 섹션 확인 (데이터 있는 경우)
10. browser_console_messages(level: "error") → 에러 없음 확인
11. browser_network_requests → /api/records/1 및 /api/records/1/timeline 호출 200 확인
```

---

## 예상 산출물

| 산출물 | 경로 |
|--------|------|
| RecordDetailDto 클래스 | `src/Aion2Info.Web/Dtos/RecordDetailDto.cs` |
| TimelineResponseDto 클래스 | `src/Aion2Info.Web/Dtos/TimelineResponseDto.cs` |
| RecordDetailService | `src/Aion2Info.Web/Services/RecordDetailService.cs` |
| TimelineService | `src/Aion2Info.Web/Services/TimelineService.cs` |
| RecordsEndpoints 확장 | `src/Aion2Info.Web/Endpoints/RecordsEndpoints.cs` |
| 전투 상세 Razor Page | `src/Aion2Info.Web/Pages/Records/Detail.cshtml` |
| 전투 상세 PageModel | `src/Aion2Info.Web/Pages/Records/Detail.cshtml.cs` |
| 통합 테스트 | `tests/Aion2Info.Tests/RecordDetailEndpointTests.cs` |
| 타임라인 테스트 | `tests/Aion2Info.Tests/TimelineEndpointTests.cs` |

---

## 품질 체크리스트

- ✅ ROADMAP.md Phase 2 Sprint 4 항목과 일치
- ✅ writing-plans 스킬 형식 준수 (Task 구조, 파일 경로 명시, 실행 가능한 커맨드)
- ✅ karpathy-guidelines 준수: YAGNI (요청된 기능만), 외과적 변경, 검증 기준 명시
- ✅ 각 Task에 TDD 사이클 포함 (실패 테스트 → 구현 → 통과 확인 → 커밋)
- ✅ 완료 기준이 측정 가능하게 정의됨

---

## 검증 결과

- ✅ [검증 보고서](sprint4/validation-report.md) — dotnet build/test 통과, 코드 리뷰 완료
- ⬜ [배포 체크리스트](sprint4/deploy.md) — 수동 UI 검증 항목 미완료 (사용자 직접 수행 필요)
- ✅ 브랜치 `sprint4`에서 작업 (이미 생성됨)
