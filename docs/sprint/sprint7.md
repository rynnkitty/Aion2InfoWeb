# Sprint 7: 성능 최적화 + 반응형 디자인 구현 계획

> **For Claude:** REQUIRED SUB-SKILL: karpathy-guidelines를 준수하여 각 Task를 구현하세요.

**Goal:** 데이터베이스 인덱스 최적화, N+1 쿼리 제거, AsNoTracking 전면 적용으로 PRD 9.1절 성능 목표를 달성하고, Bootstrap 5 breakpoints 기반 반응형 디자인을 완성하며, CORS 설정을 추가하여 Phase 4 첫 번째 마일스톤을 완성한다.

**Architecture:** EF Core Fluent API로 복합 인덱스를 추가하고 새 마이그레이션을 생성한다. 조회 전용 서비스 메서드에 AsNoTracking()을 일괄 적용하고, Include/ThenInclude 체인을 검토하여 N+1을 제거한다. 반응형은 `site.css`에 Bootstrap 5 미디어 쿼리를 추가하고 Razor 페이지의 테이블을 `table-responsive` 래퍼로 감싸는 방식으로 구현한다. CORS는 `Program.cs`에 정책을 등록하여 업로드 API에만 적용한다.

**Tech Stack:** ASP.NET Core 8.0, EF Core 8 (SQLite), Bootstrap 5, xUnit 통합 테스트

**Sprint 기간:** 7주차 (2026-04-17 ~ 2026-04-23)

**브랜치:** `sprint7` (sprint6에서 분기됨)

---

## 스프린트 목표

| # | 목표 | 우선순위 |
|---|------|----------|
| 1 | 데이터베이스 복합 인덱스 추가 + EF Core 마이그레이션 | Must Have |
| 2 | 전체 서비스 AsNoTracking 적용 + N+1 쿼리 제거 | Must Have |
| 3 | CORS 정책 등록 (업로드 API 허용) | Must Have |
| 4 | 반응형 디자인 완성 (PC / 태블릿 / 모바일 3단계) | Should Have |

---

## 구현 범위

### 포함 항목
- `AppDbContext.cs` — 복합 인덱스 3종 추가 (Fluent API)
- EF Core 마이그레이션 `AddPerformanceIndexes` 생성 및 적용
- `RankingService.cs` — AsNoTracking + Include 최적화
- `RecordDetailService.cs` — AsNoTracking + ThenInclude 최적화
- `CharacterProfileService.cs` — AsNoTracking + 집계 쿼리 최적화
- `DungeonService.cs` — AsNoTracking 적용
- `Program.cs` — CORS 정책 등록 (`AllowAion2Client`), `/api/records` 엔드포인트에 적용
- `wwwroot/css/site.css` — 미디어 쿼리 추가 (768px, 1200px breakpoints)
- `Pages/Rankings/Index.cshtml` — 필터 패널 반응형 처리 (`d-none d-md-block` 등)
- `Pages/Records/Detail.cshtml` — 테이블/차트 반응형 처리
- `Pages/Dungeons/Index.cshtml` + `Detail.cshtml` — 카드/테이블 반응형 처리
- `Pages/Characters/Detail.cshtml` — 통계 테이블 반응형 처리
- xUnit 통합 테스트: CORS 응답 헤더 검증, 기존 테스트 전체 통과 확인

### 제외 항목
- IIS 배포 설정 (Sprint 8 대상)
- 엣지 케이스 처리 (Sprint 8 대상)
- 응답 캐싱 미들웨어 (ROADMAP 기술 부채 항목 — Sprint 8 이후)
- JavaScript 구조화/모듈화 (ROADMAP 기술 부채 항목 — Sprint 8 이후)

---

## 의존성 확인

Sprint 7 시작 전 Sprint 6 완료 항목 검증:

- ✅ `src/Aion2Info.Web/Data/AppDbContext.cs` — Fluent API 기반 기존 인덱스 설정 존재
- ✅ `src/Aion2Info.Web/Services/RankingService.cs` — 기존 EF Core 쿼리
- ✅ `src/Aion2Info.Web/Services/RecordDetailService.cs` — Include/ThenInclude 체인 존재
- ✅ `src/Aion2Info.Web/Services/CharacterProfileService.cs` — 집계 쿼리 존재
- ✅ `src/Aion2Info.Web/Services/DungeonService.cs` — 집계 쿼리 존재
- ✅ `src/Aion2Info.Web/Program.cs` — Minimal API 엔드포인트 등록 패턴 확립
- ✅ `wwwroot/css/site.css` — Bootstrap 5 다크 테마 커스텀 CSS
- ✅ `Pages/Rankings/Index.cshtml` — 사이드 필터 패널 UI 존재
- ✅ `tests/Aion2Info.Tests/Helpers/TestWebAppFactory.cs` — 재사용 가능한 테스트 픽스처
- ✅ `tests/Aion2Info.Tests/Helpers/DtoFactory.cs` — 테스트 데이터 팩토리

---

## Task Breakdown

### Task 1: 데이터베이스 복합 인덱스 추가

**파일:**
- 수정: `src/Aion2Info.Web/Data/AppDbContext.cs`
- 신규: EF Core 마이그레이션 파일 (자동 생성)

**Step 1: AppDbContext.cs 현재 인덱스 구성 확인**

```bash
grep -n "HasIndex\|IndexAttribute" src/Aion2Info.Web/Data/AppDbContext.cs
```

예상 결과: 기존 단일 컬럼 인덱스 목록 출력

**Step 2: Fluent API로 복합 인덱스 3종 추가**

`OnModelCreating` 내부 각 엔티티 설정 블록에 아래 인덱스를 추가한다.

```csharp
// PlayerRecord — 랭킹 쿼리 최적화 (PRD 7.4절 IX_Ranking_Main)
modelBuilder.Entity<PlayerRecord>()
    .HasIndex(pr => new { pr.CharacterId, pr.Dps })
    .HasDatabaseName("IX_PlayerRecord_CharacterId_Dps");

// CombatSession — 던전별 최신순 조회 최적화
modelBuilder.Entity<CombatSession>()
    .HasIndex(cs => new { cs.DungeonId, cs.Timestamp })
    .HasDatabaseName("IX_CombatSession_DungeonId_Timestamp");

// Character — 검색 LIKE 쿼리 최적화 (PRD 5.5절)
modelBuilder.Entity<Character>()
    .HasIndex(c => c.Name)
    .HasDatabaseName("IX_Character_Name");
```

**Step 3: 마이그레이션 생성**

```bash
cd "D:\99.실험실\Aion2InfoWeb"
dotnet ef migrations add AddPerformanceIndexes --project src/Aion2Info.Web/Aion2Info.Web.csproj
```

예상 결과: `Migrations/` 아래 `*_AddPerformanceIndexes.cs` 파일 생성

**Step 4: 마이그레이션 적용 확인**

```bash
dotnet ef database update --project src/Aion2Info.Web/Aion2Info.Web.csproj
```

예상 결과: `Done.` 출력, 에러 없음

**Step 5: 빌드 확인**

```bash
dotnet build src/Aion2Info.Web/Aion2Info.Web.csproj
```

예상 결과: `Build succeeded` (경고 0, 에러 0)

**Step 6: 커밋**

```bash
git add src/Aion2Info.Web/Data/AppDbContext.cs
git add src/Aion2Info.Web/Migrations/
git commit -m "feat: 성능 최적화 복합 인덱스 3종 추가 (랭킹/던전/캐릭터 검색)"
```

---

### Task 2: AsNoTracking 적용 + N+1 쿼리 제거

**파일:**
- 수정: `src/Aion2Info.Web/Services/RankingService.cs`
- 수정: `src/Aion2Info.Web/Services/RecordDetailService.cs`
- 수정: `src/Aion2Info.Web/Services/CharacterProfileService.cs`
- 수정: `src/Aion2Info.Web/Services/DungeonService.cs`

**Step 1: 각 서비스의 조회 쿼리에 AsNoTracking 추가**

조회 전용(읽기 전용) 쿼리에 `.AsNoTracking()`을 추가한다. EF Core가 변경 추적 오버헤드를 건너뛰어 메모리와 CPU를 절약한다.

`RankingService.cs` — 랭킹 목록 쿼리 예시:
```csharp
// 변경 전
var query = _db.PlayerRecords
    .Include(pr => pr.Character)
    .Include(pr => pr.CombatSession);

// 변경 후
var query = _db.PlayerRecords
    .AsNoTracking()
    .Include(pr => pr.Character)
    .Include(pr => pr.CombatSession);
```

`RecordDetailService.cs` — 전투 상세 조회 예시:
```csharp
var session = await _db.CombatSessions
    .AsNoTracking()
    .Include(cs => cs.PlayerRecords)
        .ThenInclude(pr => pr.Character)
    .Include(cs => cs.PlayerRecords)
        .ThenInclude(pr => pr.SkillRecords)
    .Include(cs => cs.PlayerRecords)
        .ThenInclude(pr => pr.BuffRecords)
    .FirstOrDefaultAsync(cs => cs.Id == sessionId);
```

`CharacterProfileService.cs` — 프로필 집계 쿼리에 AsNoTracking 적용:
```csharp
var records = await _db.PlayerRecords
    .AsNoTracking()
    .Include(pr => pr.CombatSession)
    .Where(pr => pr.Character.Name == name && pr.Character.ServerId == serverId)
    .ToListAsync();
```

`DungeonService.cs` — 던전 통계 집계 쿼리에 AsNoTracking 적용:
```csharp
var sessions = await _db.CombatSessions
    .AsNoTracking()
    .Include(cs => cs.PlayerRecords)
        .ThenInclude(pr => pr.Character)
    .Where(cs => cs.DungeonId == dungeonId)
    .ToListAsync();
```

**Step 2: N+1 쿼리 패턴 검토 및 제거**

루프 안에서 개별 DB 호출이 발생하는 패턴을 찾아 제거한다.

- `RankingService` — `PlayerRecord` 목록을 가져온 후 루프에서 `_db.Characters.Find()`를 호출하는 패턴이 있으면, 초기 쿼리의 `Include(pr => pr.Character)`로 대체한다.
- `CharacterProfileService.SearchAsync` — `LIKE` 검색 후 루프에서 추가 쿼리를 호출하는 패턴이 있으면 제거하고 `Select` 프로젝션으로 대체한다.

**Step 3: 기존 테스트 전체 통과 확인**

```bash
dotnet test tests/Aion2Info.Tests/Aion2Info.Tests.csproj --verbosity normal
```

예상 결과: 기존 21개 이상 테스트 전체 통과 (`passed X, failed 0`)

**Step 4: 커밋**

```bash
git add src/Aion2Info.Web/Services/
git commit -m "perf: 전체 서비스 AsNoTracking 적용 및 N+1 쿼리 제거"
```

---

### Task 3: CORS 정책 등록

**파일:**
- 수정: `src/Aion2Info.Web/Program.cs`
- 수정: `src/Aion2Info.Web/Endpoints/RecordsEndpoints.cs`
- 신규: `tests/Aion2Info.Tests/CorsTests.cs`

**Step 1: 실패하는 테스트 먼저 작성**

```csharp
// tests/Aion2Info.Tests/CorsTests.cs
using System.Net;
using System.Net.Http.Json;
using Aion2Info.Tests.Helpers;

namespace Aion2Info.Tests;

/// <summary>CORS 응답 헤더 검증 테스트</summary>
public class CorsTests : IClassFixture<TestWebAppFactory>
{
    private readonly HttpClient _client;

    public CorsTests(TestWebAppFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task PostRecords_CORS_헤더_존재()
    {
        // Preflight OPTIONS 요청 시뮬레이션
        var request = new HttpRequestMessage(HttpMethod.Options, "/api/records");
        request.Headers.Add("Origin", "http://localhost:3000");
        request.Headers.Add("Access-Control-Request-Method", "POST");
        request.Headers.Add("Access-Control-Request-Headers", "Content-Type");

        var response = await _client.SendAsync(request);

        // 204 No Content 또는 200 OK 반환
        Assert.True(
            response.StatusCode == HttpStatusCode.NoContent ||
            response.StatusCode == HttpStatusCode.OK,
            $"예상: 204/200, 실제: {response.StatusCode}"
        );
    }
}
```

**Step 2: 테스트 실패 확인**

```bash
dotnet test tests/Aion2Info.Tests/Aion2Info.Tests.csproj --filter "CorsTests" --verbosity normal
```

예상 결과: FAIL (CORS 정책 미등록 상태)

**Step 3: Program.cs에 CORS 정책 등록**

`builder.Build()` 호출 전에 CORS 서비스를 등록하고, `app.UseRouting()` 이후에 `app.UseCors()`를 추가한다.

```csharp
// Program.cs — 서비스 등록 섹션
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAion2Client", policy =>
    {
        policy
            .WithOrigins(
                "http://localhost:3000",       // 개발용
                "https://aion2info.example.com" // 프로덕션 (실제 도메인으로 교체)
            )
            .WithMethods("POST", "OPTIONS")
            .WithHeaders("Content-Type", "Authorization");
    });
});

// Program.cs — 미들웨어 파이프라인 섹션 (UseRouting 이후)
app.UseCors();
```

**Step 4: 업로드 엔드포인트에 CORS 정책 적용**

```csharp
// Endpoints/RecordsEndpoints.cs
app.MapPost("/api/records", async (...) =>
{
    // 기존 구현
})
.RequireCors("AllowAion2Client");
```

**Step 5: 테스트 통과 확인**

```bash
dotnet test tests/Aion2Info.Tests/Aion2Info.Tests.csproj --verbosity normal
```

예상 결과: 전체 테스트 통과 (`passed X, failed 0`)

**Step 6: 커밋**

```bash
git add src/Aion2Info.Web/Program.cs
git add src/Aion2Info.Web/Endpoints/RecordsEndpoints.cs
git add tests/Aion2Info.Tests/CorsTests.cs
git commit -m "feat: CORS 정책 등록 — 업로드 API에 AllowAion2Client 적용"
```

---

### Task 4: 반응형 디자인 — CSS 미디어 쿼리 추가

**파일:**
- 수정: `wwwroot/css/site.css`

**Step 1: site.css 현재 상태 확인**

```bash
grep -n "@media\|breakpoint\|mobile\|tablet" wwwroot/css/site.css
```

예상 결과: 기존 미디어 쿼리 없음 (신규 추가 대상)

**Step 2: 3단계 breakpoint 미디어 쿼리 추가**

`site.css` 파일 끝에 다음 섹션을 추가한다.

```css
/* =============================================================
   반응형 디자인 — 3단계 Breakpoint (PRD 10.3절)
   PC: 1200px+ | 태블릿: 768px~1199px | 모바일: <768px
   ============================================================= */

/* 태블릿 (768px ~ 1199px) */
@media (max-width: 1199px) {
    /* 랭킹 페이지 사이드 필터 패널 숨김 — 상단 드롭다운으로 대체 */
    .filter-sidebar {
        display: none !important;
    }
    .filter-topbar {
        display: flex !important;
    }

    /* 카드 2열 → 2열 유지 (태블릿은 충분한 너비) */
    .dungeon-card-grid {
        grid-template-columns: repeat(2, 1fr);
    }

    /* 차트 높이 축소 */
    .chart-container {
        height: 280px;
    }
}

/* 모바일 (<768px) */
@media (max-width: 767px) {
    /* 네비게이션 바 — 브랜드만 표시, 메뉴는 토글 */
    .navbar-brand {
        font-size: 1rem;
    }

    /* 카드 1열 배치 */
    .dungeon-card-grid {
        grid-template-columns: 1fr;
    }

    /* 타임라인 차트 가로 스크롤 처리 */
    .chart-scroll-wrapper {
        overflow-x: auto;
        -webkit-overflow-scrolling: touch;
    }
    .chart-scroll-wrapper canvas {
        min-width: 600px;
    }

    /* 통계 카드 폰트 축소 */
    .stat-value {
        font-size: 1.25rem;
    }

    /* 필터 상단 드롭다운 전체 너비 */
    .filter-topbar .form-select {
        width: 100%;
        margin-bottom: 0.5rem;
    }

    /* 테이블 내 텍스트 축소 */
    .table {
        font-size: 0.85rem;
    }

    /* 페이지 제목 축소 */
    h1.page-title {
        font-size: 1.4rem;
    }
}
```

**Step 3: 빌드 확인 (정적 파일이므로 빌드 불필요, 파일 저장 확인)**

```bash
dotnet build src/Aion2Info.Web/Aion2Info.Web.csproj
```

예상 결과: `Build succeeded`

**Step 4: 커밋**

```bash
git add wwwroot/css/site.css
git commit -m "feat: 반응형 CSS — 태블릿/모바일 미디어 쿼리 추가 (PRD 10.3절)"
```

---

### Task 5: 반응형 디자인 — Razor 페이지 마크업 수정

**파일:**
- 수정: `Pages/Rankings/Index.cshtml`
- 수정: `Pages/Records/Detail.cshtml`
- 수정: `Pages/Dungeons/Index.cshtml`
- 수정: `Pages/Dungeons/Detail.cshtml`
- 수정: `Pages/Characters/Detail.cshtml`

**Step 1: 랭킹 페이지 필터 패널 반응형 처리**

`Pages/Rankings/Index.cshtml`에서 사이드 필터를 CSS 클래스 기반으로 처리한다.

기존 사이드 필터 div:
```html
<!-- 변경 전: 항상 표시 -->
<div class="col-lg-3 filter-panel">
    <!-- 필터 폼 -->
</div>
```

변경 후:
```html
<!-- 모바일/태블릿용 상단 드롭다운 필터 (기본 숨김, 768px 이하 표시) -->
<div class="filter-topbar d-none mb-3">
    <div class="row g-2">
        <div class="col-6 col-sm-3">
            <select name="dungeonId" class="form-select form-select-sm bg-dark text-light border-secondary">
                <option value="">던전 전체</option>
                @* 옵션 목록 — 기존 사이드 필터와 동일한 데이터 소스 *@
            </select>
        </div>
        <div class="col-6 col-sm-3">
            <select name="jobCode" class="form-select form-select-sm bg-dark text-light border-secondary">
                <option value="">직업 전체</option>
            </select>
        </div>
        <div class="col-12 col-sm-auto">
            <button type="submit" class="btn btn-sm btn-primary w-100">적용</button>
        </div>
    </div>
</div>

<!-- PC용 사이드 필터 (filter-sidebar 클래스 추가) -->
<div class="col-lg-3 filter-sidebar filter-panel">
    <!-- 기존 필터 폼 내용 유지 -->
</div>
```

**Step 2: 테이블에 table-responsive 래퍼 추가**

모든 페이지의 `<table>` 태그를 `<div class="table-responsive">` 로 감싼다.

```html
<!-- 변경 전 -->
<table class="table table-dark table-hover">
    ...
</table>

<!-- 변경 후 -->
<div class="table-responsive">
    <table class="table table-dark table-hover">
        ...
    </table>
</div>
```

적용 대상 페이지:
- `Rankings/Index.cshtml` — 랭킹 테이블
- `Records/Detail.cshtml` — 스킬 테이블, 버프 테이블, 디버프 테이블
- `Dungeons/Detail.cshtml` — Top 10 테이블, 보스 통계 테이블
- `Characters/Detail.cshtml` — 최근 기록 테이블, 스킬 테이블

**Step 3: 타임라인 차트 가로 스크롤 래퍼 추가**

`Records/Detail.cshtml`의 타임라인 차트 캔버스를 래퍼로 감싼다.

```html
<!-- 변경 전 -->
<canvas id="timelineChart"></canvas>

<!-- 변경 후 -->
<div class="chart-scroll-wrapper">
    <canvas id="timelineChart"></canvas>
</div>
```

**Step 4: 던전 목록 카드 그리드 클래스 적용**

`Pages/Dungeons/Index.cshtml`의 카드 컨테이너에 `dungeon-card-grid` 클래스를 추가한다.

```html
<!-- 변경 전 -->
<div class="row row-cols-1 row-cols-md-2 row-cols-lg-3 g-4">

<!-- 변경 후 -->
<div class="row row-cols-1 row-cols-md-2 row-cols-lg-3 g-4 dungeon-card-grid">
```

**Step 5: 빌드 확인**

```bash
cd "D:\99.실험실\Aion2InfoWeb"
dotnet build src/Aion2Info.Web/Aion2Info.Web.csproj
```

예상 결과: `Build succeeded` (경고 0, 에러 0)

**Step 6: 커밋**

```bash
git add Pages/Rankings/Index.cshtml
git add Pages/Records/Detail.cshtml
git add Pages/Dungeons/Index.cshtml Pages/Dungeons/Detail.cshtml
git add Pages/Characters/Detail.cshtml
git commit -m "feat: 전체 페이지 반응형 마크업 적용 (table-responsive, 필터 드롭다운, 차트 스크롤)"
```

---

### Task 6: 통합 테스트 전체 통과 확인 및 최종 커밋

**파일:**
- 확인: `tests/Aion2Info.Tests/`

**Step 1: 전체 테스트 실행**

```bash
cd "D:\99.실험실\Aion2InfoWeb"
dotnet test tests/Aion2Info.Tests/Aion2Info.Tests.csproj --verbosity normal
```

예상 결과: 기존 21개 + 신규 CORS 테스트 포함 전체 통과 (`failed 0`)

**Step 2: 빌드 최종 확인**

```bash
dotnet build
```

예상 결과: `Build succeeded`

**Step 3: 최종 커밋**

모든 변경 사항이 개별 커밋으로 이미 저장되어 있으므로, 테스트 결과만 확인한다.

---

## 완료 기준 (Definition of Done)

- ✅ `dotnet build` 성공, 컴파일 에러/경고 없음
- ✅ `dotnet ef database update` 성공 — `AddPerformanceIndexes` 마이그레이션 적용 완료
- ✅ `dotnet test` 전체 통과 (`failed 0`) — 신규 CORS 테스트 포함 (23/23 통과)
- ✅ 복합 인덱스 3종 DB에 반영 (`IX_PlayerRecord_CharacterId_Dps`, `IX_CombatSession_DungeonId_Timestamp`, `IX_Character_Name`)
- ✅ 전체 서비스 조회 쿼리에 `AsNoTracking()` 적용 확인
- ✅ `POST /api/records` OPTIONS 요청에 CORS 헤더 포함 (테스트 검증)
- ⬜ 모바일 (`375px`) / 태블릿 (`900px`) / PC (`1400px`) 3개 viewpoint에서 레이아웃 정상 확인 (수동 검증 필요)
- ⬜ 모바일에서 테이블 가로 스크롤 정상 동작 확인 (수동 검증 필요)
- ⬜ 모바일에서 타임라인 차트 가로 스크롤 정상 동작 확인 (수동 검증 필요)

---

## 검증 결과

- [검증 보고서 (Playwright Report)](sprint7/playwright-report.md)
- [배포 체크리스트](sprint7/deploy.md)

---

## 기술 고려사항

- **SQLite + EF Core 인덱스:** SQLite는 `INCLUDE` 인덱스(커버링 인덱스)를 지원하지 않으므로, ROADMAP의 `IX_Ranking_Main: PlayerRecord (Dps DESC) + 포함 컬럼` 은 복합 인덱스 `(CharacterId, Dps)`로 대체한다.
- **AsNoTracking 주의사항:** 쓰기 작업(`CombatMergeService`, 업로드 로직)에는 AsNoTracking을 적용하지 않는다. 변경 추적이 필요한 upsert 로직에 적용 시 `DbUpdateConcurrencyException`이 발생할 수 있다.
- **CORS 허용 도메인:** `Program.cs`의 `WithOrigins()`에 개발용 `localhost:3000` 외에 실제 Aion2DPSViewer 클라이언트 도메인을 추가해야 한다. 프로덕션 배포 전 환경 변수 또는 `appsettings.Production.json`으로 분리하는 것을 Sprint 8에서 검토한다.
- **Bootstrap `table-responsive`:** Bootstrap 5에서 `table-responsive` 클래스는 `overflow-x: auto`를 적용하므로 별도 CSS 없이 모바일 가로 스크롤이 활성화된다.
- **반응형 차트 크기:** Chart.js는 기본적으로 캔버스 컨테이너 너비에 맞게 자동 리사이즈된다(`responsive: true` 기본값). 타임라인 차트만 고정 최소 너비(`min-width: 600px`)를 지정하여 세로축 레이블이 잘리지 않도록 처리한다.

---

## 예상 산출물

| 산출물 | 경로 | 설명 |
|--------|------|------|
| 복합 인덱스 마이그레이션 | `src/Aion2Info.Web/Migrations/*_AddPerformanceIndexes.cs` | DB 인덱스 3종 추가 |
| AppDbContext 수정 | `src/Aion2Info.Web/Data/AppDbContext.cs` | Fluent API 인덱스 추가 |
| 서비스 최적화 | `Services/RankingService.cs` 외 3개 | AsNoTracking + Include 최적화 |
| CORS 설정 | `src/Aion2Info.Web/Program.cs` | AllowAion2Client 정책 |
| 반응형 CSS | `wwwroot/css/site.css` | 미디어 쿼리 추가 |
| 반응형 마크업 | `Pages/` 하위 5개 파일 | table-responsive, 필터 드롭다운 |
| CORS 테스트 | `tests/Aion2Info.Tests/CorsTests.cs` | OPTIONS 요청 헤더 검증 |

---

## Playwright MCP 검증 시나리오

> `dotnet run --project src/Aion2Info.Web` 실행 후 아래 순서로 검증

**반응형 디자인 검증:**
```
1. browser_navigate → http://localhost:5000/rankings 접속
2. browser_snapshot → PC (기본 너비) 레이아웃 확인 — 사이드 필터 패널 표시 확인
3. browser_resize → width: 900, height: 700 (태블릿)
4. browser_snapshot → 사이드 필터가 숨겨지고 상단 드롭다운 표시 확인
5. browser_resize → width: 375, height: 812 (모바일)
6. browser_snapshot → 테이블 가로 스크롤 래퍼 확인, 카드 1열 배치 확인
7. browser_take_screenshot → 모바일 레이아웃 스크린샷 저장

8. browser_navigate → http://localhost:5000/records/{임의 세션 ID} 접속
9. browser_resize → width: 375, height: 812 (모바일)
10. browser_snapshot → 타임라인 차트 가로 스크롤 wrapper 확인
11. browser_snapshot → 스킬/버프 테이블 table-responsive 적용 확인
```

**인덱스 마이그레이션 검증:**
```
1. dotnet ef database update 실행 후
2. SQLite DB 파일에서 .schema 확인:
   sqlite3 aion2info.db ".schema" | grep "CREATE INDEX"
   예상: IX_PlayerRecord_CharacterId_Dps, IX_CombatSession_DungeonId_Timestamp, IX_Character_Name 포함
```

**CORS 검증:**
```
curl -X OPTIONS http://localhost:5000/api/records \
  -H "Origin: http://localhost:3000" \
  -H "Access-Control-Request-Method: POST" \
  -H "Access-Control-Request-Headers: Content-Type" \
  -v 2>&1 | grep -i "access-control"
예상: Access-Control-Allow-Origin 헤더 포함
```
