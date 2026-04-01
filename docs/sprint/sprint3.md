# Sprint 3: 공통 레이아웃 + 홈/랭킹 페이지

## 검증 결과

- [검증 보고서](sprint3/validation-report.md)
- [배포 체크리스트](sprint3/deploy.md)

---

> **For Claude:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task.

**Goal:** FFLogs 스타일 다크 테마 공통 레이아웃을 완성하고, 홈 페이지(최근 업로드 10건 + 주간 Top DPS 5건)와 랭킹 페이지(필터 패널 + 랭킹 테이블)를 구현하여 사용자가 브라우저에서 전투 기록을 조회할 수 있는 상태를 만든다.

**Architecture:** Phase 1에서 완성된 EF Core 모델과 Minimal API를 기반으로 한다. Razor Pages(SSR)로 홈과 랭킹 페이지를 구현하고, GET /api/rankings Minimal API 엔드포인트가 랭킹 페이지의 데이터를 공급한다. 랭킹 필터는 쿼리스트링 기반으로 동작하여 JavaScript 의존성을 최소화한다. 던전/보스 드롭다운 연동에만 최소한의 fetch를 사용한다.

**Tech Stack:** .NET 8.0, ASP.NET Core 8.0 (Minimal API + Razor Pages), Entity Framework Core 8.0, SQLite, Bootstrap 5 (다크 테마 커스텀), Vanilla JavaScript (최소화)

---

## 스프린트 메타 정보

| 항목 | 내용 |
|------|------|
| 스프린트 번호 | Sprint 3 |
| 기간 | 2026-04-08 ~ 2026-04-14 (1주) |
| Phase | Phase 2: 프론트엔드 페이지 + 조회 API |
| 우선순위 | Must Have (Task 1, 2, 3, 4) |
| 브랜치 | `sprint3` |
| 선행 조건 | Sprint 1, 2 완료 — EF Core 엔티티, POST /api/records, 병합 로직, xUnit 테스트 완성 |

## 스프린트 목표

1. 공통 레이아웃 (`_Layout.cshtml`) — 네비게이션 바, 다크 테마 CSS, 직업별 색상 클래스, 숫자 포맷 JS 유틸
2. 홈 페이지 (`/`) — 최근 업로드 10건 목록, 주간 Top DPS 5건 하이라이트 카드
3. GET /api/rankings 엔드포인트 — PRD 5.2절 파라미터 전체, 페이지네이션, rank 계산
4. 랭킹 페이지 (`/rankings`) — 필터 패널(던전/보스/직업/서버/기간/정렬) + 랭킹 테이블 + 페이지네이션

---

## 구현 범위

### 포함 항목
- `Pages/Shared/_Layout.cshtml` — 네비게이션 바 (홈, 랭킹, 던전 링크), 검색 바, 푸터
- `wwwroot/css/site.css` — FFLogs 다크 테마 (Bootstrap 5 CSS 변수 오버라이드 + 직업별 색상 클래스)
- `wwwroot/js/utils.js` — `formatDps`, `formatDamage`, `formatTime` 함수
- `Pages/Index.cshtml` + `Index.cshtml.cs` — 홈 페이지
- `Endpoints/RankingsEndpoints.cs` — GET /api/rankings Minimal API
- `Dtos/RankingQueryDto.cs` + `RankingItemDto.cs` + `RankingResponseDto.cs`
- `Services/RankingService.cs` — 랭킹 쿼리 비즈니스 로직
- `Pages/Rankings/Index.cshtml` + `Rankings/Index.cshtml.cs` — 랭킹 페이지

### 제외 항목 (Sprint 4 이후)
- 전투 상세 페이지 (`/records/{id}`)
- GET /api/records/{sessionId}, GET /api/records/{sessionId}/timeline
- Chart.js 타임라인 그래프
- 검색 자동완성 (Phase 3)
- 던전 목록/상세 페이지

---

## 기술 참고 사항

### 다크 테마 색상 코드 (PRD 10.1절)
| 역할 | 색상 코드 |
|------|-----------|
| 페이지 배경 | `#1a1a2e` |
| 섹션 배경 | `#16213e` |
| 카드/테이블 | `#1e1e3a` |
| 강조 (골드) | `#f39c12` |
| 텍스트 | `#e0e0e0` |
| 테두리 | `#2d2d5e` |

### 직업별 색상 코드 (PRD 10.2절)
| 직업 | JobCode | 색상 |
|------|---------|------|
| 검성 (Warrior) | 0 | `#c79c6e` |
| 궁성 (Archer) | 1 | `#abd473` |
| 마도성 (Sorcerer) | 2 | `#69ccf0` |
| 살성 (Assassin) | 3 | `#fff569` |
| 정령성 (Spiritmaster) | 4 | `#ff7d0a` |
| 성직자 (Cleric) | 5 | `#ffffff` |
| 성악사 (Chanter) | 6 | `#aaaaff` |
| 투사 (Gladiator) | 7 | `#c0c0c0` |

### 엔티티 관계 (기존 Sprint 1 구현 참조)
- `CombatSession` — `PlayerRecord` (1:N, Include로 로딩)
- `PlayerRecord` — `Character` (N:1, FK: `CharacterId`)
- `Character` — `Name`, `ServerId`, `JobCode`, `JobName`, `CombatPower`, `CombatScore`
- 홈 페이지: `CombatSession` 최신 10건 (Timestamp DESC)
- 주간 Top DPS: `PlayerRecord` JOIN `CombatSession` WHERE 주간, ORDER BY `Dps` DESC TAKE 5
- 랭킹: `PlayerRecord` JOIN `Character` + `CombatSession`, 복합 필터

### GET /api/rankings 응답 스키마 (PRD 5.2절)
```json
{
  "total": 1024,
  "page": 1,
  "pageSize": 50,
  "items": [
    {
      "rank": 1,
      "sessionId": 42,
      "characterName": "플레이어명",
      "serverId": 2001,
      "serverName": "이스라펠",
      "jobCode": 0,
      "jobName": "검성",
      "combatScore": 91000,
      "combatPower": 48000,
      "dps": 5200000,
      "totalDamage": 954000000,
      "damagePercent": 43.2,
      "critRate": 38.7,
      "elapsedSeconds": 183.5,
      "target": "카타람 군주",
      "dungeonName": "카타람 요새",
      "timestamp": "2026-03-31T12:00:00Z"
    }
  ]
}
```

---

## Task 1: 공통 레이아웃 + 다크 테마 CSS

**Files:**
- 수정: `src/Aion2Info.Web/Pages/Shared/_Layout.cshtml`
- 수정: `src/Aion2Info.Web/wwwroot/css/site.css`
- 생성: `src/Aion2Info.Web/wwwroot/js/utils.js`
- 수정: `src/Aion2Info.Web/Pages/Shared/_ValidationScriptsPartial.cshtml` (Bootstrap CDN 확인)

### Step 1: 현재 레이아웃 파일 확인

```bash
cat src/Aion2Info.Web/Pages/Shared/_Layout.cshtml
cat src/Aion2Info.Web/wwwroot/css/site.css
```

기존 파일이 존재하면 내용을 파악하고 교체한다. 없으면 새로 생성한다.

### Step 2: `_Layout.cshtml` 작성

Bootstrap 5 CDN + 다크 테마 CSS 연결 + 네비게이션 바 + 푸터 구조:

```html
<!DOCTYPE html>
<html lang="ko" data-bs-theme="dark">
<head>
    <meta charset="utf-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1.0" />
    <title>@ViewData["Title"] - Aion2Info</title>
    <!-- Bootstrap 5 CDN -->
    <link href="https://cdn.jsdelivr.net/npm/bootstrap@5.3.3/dist/css/bootstrap.min.css" rel="stylesheet" />
    <link rel="stylesheet" href="~/css/site.css" asp-append-version="true" />
</head>
<body>
    <nav class="navbar navbar-expand-lg navbar-dark aion-navbar">
        <div class="container-xl">
            <a class="navbar-brand aion-brand" asp-page="/Index">Aion2Info</a>
            <button class="navbar-toggler" type="button" data-bs-toggle="collapse" data-bs-target="#navbarMain">
                <span class="navbar-toggler-icon"></span>
            </button>
            <div class="collapse navbar-collapse" id="navbarMain">
                <ul class="navbar-nav me-auto">
                    <li class="nav-item">
                        <a class="nav-link" asp-page="/Index">홈</a>
                    </li>
                    <li class="nav-item">
                        <a class="nav-link" asp-page="/Rankings/Index">랭킹</a>
                    </li>
                    <li class="nav-item">
                        <a class="nav-link" asp-page="/Dungeons/Index">던전</a>
                    </li>
                </ul>
                <!-- 검색 바 (Phase 3 자동완성은 미구현) -->
                <form class="d-flex" method="get" action="/characters">
                    <input class="form-control me-2 aion-search" type="search" name="q"
                           placeholder="캐릭터 이름 검색..." aria-label="Search" />
                    <button class="btn btn-outline-warning" type="submit">검색</button>
                </form>
            </div>
        </div>
    </nav>

    <main role="main" class="container-xl py-4">
        @RenderBody()
    </main>

    <footer class="aion-footer mt-auto py-3">
        <div class="container-xl text-center">
            <span class="text-muted">Aion2Info &copy; 2026 — 비공식 전투 기록 분석 사이트</span>
        </div>
    </footer>

    <script src="https://cdn.jsdelivr.net/npm/bootstrap@5.3.3/dist/js/bootstrap.bundle.min.js"></script>
    <script src="~/js/utils.js" asp-append-version="true"></script>
    @await RenderSectionAsync("Scripts", required: false)
</body>
</html>
```

### Step 3: `site.css` 작성 (FFLogs 다크 테마)

```css
/* ============================================================
   Aion2Info — FFLogs 스타일 다크 테마
   PRD 10.1절 색상 코드 기준
   ============================================================ */

/* CSS 변수 정의 */
:root {
    --aion-bg-primary:   #1a1a2e;
    --aion-bg-secondary: #16213e;
    --aion-bg-card:      #1e1e3a;
    --aion-accent:       #f39c12;
    --aion-accent-hover: #e67e22;
    --aion-text:         #e0e0e0;
    --aion-text-muted:   #8888aa;
    --aion-border:       #2d2d5e;
    --aion-table-hover:  #252550;
}

/* Bootstrap 5 다크 모드 변수 오버라이드 */
[data-bs-theme="dark"] {
    --bs-body-bg:         var(--aion-bg-primary);
    --bs-body-color:      var(--aion-text);
    --bs-card-bg:         var(--aion-bg-card);
    --bs-border-color:    var(--aion-border);
    --bs-table-bg:        var(--aion-bg-card);
    --bs-table-hover-bg:  var(--aion-table-hover);
    --bs-link-color:      var(--aion-accent);
    --bs-link-hover-color:var(--aion-accent-hover);
}

/* 전체 배경 */
body {
    background-color: var(--aion-bg-primary);
    color: var(--aion-text);
    min-height: 100vh;
    display: flex;
    flex-direction: column;
}

/* 네비게이션 바 */
.aion-navbar {
    background-color: var(--aion-bg-card) !important;
    border-bottom: 1px solid var(--aion-border);
    padding: 0.75rem 0;
}

.aion-brand {
    color: var(--aion-accent) !important;
    font-weight: 700;
    font-size: 1.4rem;
    letter-spacing: 0.05em;
}

.aion-brand:hover {
    color: var(--aion-accent-hover) !important;
}

.aion-navbar .nav-link {
    color: var(--aion-text) !important;
    font-weight: 500;
    padding: 0.5rem 1rem;
    transition: color 0.15s;
}

.aion-navbar .nav-link:hover,
.aion-navbar .nav-link.active {
    color: var(--aion-accent) !important;
}

/* 검색 바 */
.aion-search {
    background-color: var(--aion-bg-secondary) !important;
    border-color: var(--aion-border) !important;
    color: var(--aion-text) !important;
    min-width: 220px;
}

.aion-search:focus {
    border-color: var(--aion-accent) !important;
    box-shadow: 0 0 0 0.2rem rgba(243, 156, 18, 0.25) !important;
}

/* 카드 */
.card {
    background-color: var(--aion-bg-card);
    border: 1px solid var(--aion-border);
}

.card-header {
    background-color: var(--aion-bg-secondary);
    border-bottom: 1px solid var(--aion-border);
    font-weight: 600;
    color: var(--aion-accent);
}

/* 테이블 */
.table {
    --bs-table-bg: var(--aion-bg-card);
    --bs-table-color: var(--aion-text);
    --bs-table-border-color: var(--aion-border);
    --bs-table-hover-bg: var(--aion-table-hover);
}

.table thead th {
    background-color: var(--aion-bg-secondary);
    color: var(--aion-text-muted);
    font-size: 0.8rem;
    text-transform: uppercase;
    letter-spacing: 0.05em;
    border-bottom: 2px solid var(--aion-accent);
    white-space: nowrap;
}

.table tbody tr {
    cursor: pointer;
    transition: background-color 0.1s;
}

.table tbody tr:hover {
    background-color: var(--aion-table-hover) !important;
}

/* 순위 배지 */
.rank-badge {
    display: inline-flex;
    align-items: center;
    justify-content: center;
    width: 2rem;
    height: 2rem;
    border-radius: 50%;
    font-weight: 700;
    font-size: 0.85rem;
}

.rank-1 { background-color: #ffd700; color: #1a1a2e; }
.rank-2 { background-color: #c0c0c0; color: #1a1a2e; }
.rank-3 { background-color: #cd7f32; color: #1a1a2e; }
.rank-other { background-color: var(--aion-bg-secondary); color: var(--aion-text-muted); }

/* 페이지네이션 */
.pagination .page-link {
    background-color: var(--aion-bg-card);
    border-color: var(--aion-border);
    color: var(--aion-text);
}

.pagination .page-link:hover {
    background-color: var(--aion-table-hover);
    color: var(--aion-accent);
}

.pagination .page-item.active .page-link {
    background-color: var(--aion-accent);
    border-color: var(--aion-accent);
    color: #1a1a2e;
}

/* 푸터 */
.aion-footer {
    background-color: var(--aion-bg-card);
    border-top: 1px solid var(--aion-border);
    color: var(--aion-text-muted);
    font-size: 0.85rem;
}

/* 필터 패널 */
.filter-panel {
    background-color: var(--aion-bg-card);
    border: 1px solid var(--aion-border);
    border-radius: 0.5rem;
    padding: 1rem 1.25rem;
    margin-bottom: 1.25rem;
}

/* 기간 필터 탭 */
.period-tabs .nav-link {
    color: var(--aion-text-muted);
    border: 1px solid var(--aion-border);
    margin-right: 0.25rem;
    padding: 0.25rem 0.75rem;
    font-size: 0.85rem;
}

.period-tabs .nav-link.active {
    background-color: var(--aion-accent);
    border-color: var(--aion-accent);
    color: #1a1a2e;
    font-weight: 600;
}

/* ============================================================
   직업별 색상 클래스 (PRD 10.2절)
   ============================================================ */
.job-0  { color: #c79c6e; } /* 검성 Warrior */
.job-1  { color: #abd473; } /* 궁성 Archer */
.job-2  { color: #69ccf0; } /* 마도성 Sorcerer */
.job-3  { color: #fff569; } /* 살성 Assassin */
.job-4  { color: #ff7d0a; } /* 정령성 Spiritmaster */
.job-5  { color: #ffffff; } /* 성직자 Cleric */
.job-6  { color: #aaaaff; } /* 성악사 Chanter */
.job-7  { color: #c0c0c0; } /* 투사 Gladiator */
.job-unknown { color: var(--aion-text-muted); }

/* 직업 배경색 (DPS 바용) */
.job-bg-0  { background-color: #c79c6e; }
.job-bg-1  { background-color: #abd473; }
.job-bg-2  { background-color: #69ccf0; }
.job-bg-3  { background-color: #fff569; }
.job-bg-4  { background-color: #ff7d0a; }
.job-bg-5  { background-color: #ffffff; }
.job-bg-6  { background-color: #aaaaff; }
.job-bg-7  { background-color: #c0c0c0; }

/* 직업 토글 버튼 (랭킹 필터) */
.job-toggle {
    padding: 0.2rem 0.6rem;
    font-size: 0.8rem;
    border: 1px solid var(--aion-border);
    background-color: var(--aion-bg-secondary);
    color: var(--aion-text-muted);
    border-radius: 0.25rem;
    cursor: pointer;
    transition: all 0.15s;
    text-decoration: none;
}

.job-toggle:hover,
.job-toggle.active {
    border-color: var(--aion-accent);
    background-color: rgba(243, 156, 18, 0.15);
    color: var(--aion-accent);
}

/* 빈 상태 메시지 */
.empty-state {
    text-align: center;
    padding: 3rem 1rem;
    color: var(--aion-text-muted);
}

.empty-state .empty-icon {
    font-size: 3rem;
    margin-bottom: 1rem;
    opacity: 0.4;
}

/* 반응형 */
@media (max-width: 768px) {
    .table-responsive { overflow-x: auto; }
    .filter-panel .row > div { margin-bottom: 0.5rem; }
}
```

### Step 4: `utils.js` 작성 (PRD 10.4절)

```javascript
// Aion2Info 숫자 포맷팅 유틸리티 (PRD 10.4절)

/**
 * DPS 포맷: 천 단위 쉼표 + 만 단위 축약
 * 예: 5200000 → "520만"  /  365000 → "365,000"
 */
function formatDps(value) {
    if (value === null || value === undefined) return '-';
    if (value >= 10000) {
        const man = Math.floor(value / 10000);
        const remainder = value % 10000;
        if (remainder === 0) return man.toLocaleString() + '만';
        return (value / 10000).toFixed(1) + '만';
    }
    return value.toLocaleString();
}

/**
 * 피해량 포맷: 억/만 단위 축약
 * 예: 2400000000 → "24억"  /  45000000 → "4.5천만"
 */
function formatDamage(value) {
    if (value === null || value === undefined) return '-';
    if (value >= 100000000) {
        const eok = value / 100000000;
        return eok % 1 === 0 ? eok + '억' : eok.toFixed(1) + '억';
    }
    if (value >= 10000) {
        const man = value / 10000;
        return man % 1 === 0 ? man.toLocaleString() + '만' : man.toFixed(0) + '만';
    }
    return value.toLocaleString();
}

/**
 * 전투 시간 포맷: 초 → "X분 Y초" 또는 "Y초"
 * 예: 183.5 → "3분 3초"  /  45 → "45초"
 */
function formatTime(seconds) {
    if (seconds === null || seconds === undefined) return '-';
    const totalSec = Math.floor(seconds);
    const min = Math.floor(totalSec / 60);
    const sec = totalSec % 60;
    if (min > 0) return min + '분 ' + sec + '초';
    return sec + '초';
}

/**
 * 비율 포맷: "35.5%"
 */
function formatPercent(value) {
    if (value === null || value === undefined) return '-';
    return value.toFixed(1) + '%';
}
```

### Step 5: 빌드 확인

```bash
dotnet build src/Aion2Info.Web/Aion2Info.Web.csproj
```

기대 결과: `Build succeeded. 0 Error(s)`

### Step 6: 커밋

```bash
git add src/Aion2Info.Web/Pages/Shared/_Layout.cshtml \
        src/Aion2Info.Web/wwwroot/css/site.css \
        src/Aion2Info.Web/wwwroot/js/utils.js
git commit -m "feat: 공통 레이아웃 및 FFLogs 다크 테마 CSS + JS 유틸 추가"
```

---

## Task 2: 홈 페이지 — 최근 기록 + 주간 Top DPS

**Files:**
- 수정/생성: `src/Aion2Info.Web/Pages/Index.cshtml`
- 수정/생성: `src/Aion2Info.Web/Pages/Index.cshtml.cs`

### Step 1: `Index.cshtml.cs` (PageModel) 작성

```csharp
// Pages/Index.cshtml.cs
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Aion2Info.Web.Data;
using Aion2Info.Web.Models;

namespace Aion2Info.Web.Pages;

public class IndexModel : PageModel
{
    private readonly AppDbContext _db;

    public IndexModel(AppDbContext db)
    {
        _db = db;
    }

    // 최근 업로드 10건 (CombatSession + 파티 DPS 집계)
    public List<RecentRecordViewModel> RecentRecords { get; set; } = new();

    // 주간 Top DPS 5건 (PlayerRecord + Character + CombatSession)
    public List<TopDpsViewModel> WeeklyTopDps { get; set; } = new();

    public async Task OnGetAsync()
    {
        // 최근 업로드 10건: CombatSession 기준
        RecentRecords = await _db.CombatSessions
            .OrderByDescending(s => s.Timestamp)
            .Take(10)
            .Select(s => new RecentRecordViewModel
            {
                SessionId     = s.Id,
                Target        = s.Target,
                DungeonName   = s.DungeonName ?? "필드",
                TotalPartyDps = s.ElapsedSeconds > 0
                    ? (long)(s.TotalPartyDamage / s.ElapsedSeconds)
                    : 0,
                ElapsedSeconds = s.ElapsedSeconds,
                Timestamp      = s.Timestamp,
            })
            .ToListAsync();

        // 주간 Top DPS: 이번 주 월요일 00:00 UTC 이후 PlayerRecord
        var weekStart = DateTime.UtcNow.Date.AddDays(-(int)DateTime.UtcNow.DayOfWeek + 1);
        WeeklyTopDps = await _db.PlayerRecords
            .Include(pr => pr.Character)
            .Include(pr => pr.CombatSession)
            .Where(pr => pr.CombatSession.Timestamp >= weekStart
                      && pr.CombatSession.ElapsedSeconds >= 1)
            .OrderByDescending(pr => pr.Dps)
            .Take(5)
            .Select(pr => new TopDpsViewModel
            {
                SessionId     = pr.CombatSessionId,
                CharacterName = pr.Character.Name,
                JobCode       = pr.Character.JobCode,
                JobName       = pr.Character.JobName,
                ServerId      = pr.Character.ServerId,
                ServerName    = pr.Character.ServerName,
                Dps           = pr.Dps,
                Target        = pr.CombatSession.Target,
                Timestamp     = pr.CombatSession.Timestamp,
            })
            .ToListAsync();
    }
}

// ViewModel (동일 파일 하단에 정의)
public class RecentRecordViewModel
{
    public int SessionId       { get; set; }
    public string Target       { get; set; } = "";
    public string DungeonName  { get; set; } = "";
    public long TotalPartyDps  { get; set; }
    public double ElapsedSeconds { get; set; }
    public DateTime Timestamp  { get; set; }
}

public class TopDpsViewModel
{
    public int SessionId      { get; set; }
    public string CharacterName { get; set; } = "";
    public int JobCode        { get; set; }
    public string JobName     { get; set; } = "";
    public int ServerId       { get; set; }
    public string ServerName  { get; set; } = "";
    public long Dps           { get; set; }
    public string Target      { get; set; } = "";
    public DateTime Timestamp { get; set; }
}
```

> **주의:** `CombatSession`에 `DungeonName` 컬럼이 없으면 `DungeonId`로 매핑하거나, 기존 엔티티를 확인 후 사용 가능한 필드로 대체한다. Sprint 1에서 정의된 `CombatSession` 엔티티 (`src/Aion2Info.Web/Models/CombatSession.cs`)를 먼저 확인할 것.

### Step 2: `Index.cshtml` Razor 뷰 작성

```html
@page
@model IndexModel
@{
    ViewData["Title"] = "홈";
}

<!-- 히어로 섹션 -->
<div class="row mb-4">
    <div class="col-12">
        <div class="card">
            <div class="card-body text-center py-4">
                <h1 class="aion-brand mb-2" style="font-size: 2rem;">Aion2Info</h1>
                <p class="text-muted mb-3">Aion2 전투 기록 분석 및 랭킹</p>
                <form class="d-flex justify-content-center" method="get" action="/characters">
                    <input class="form-control aion-search me-2" style="max-width: 360px;"
                           type="search" name="q" placeholder="캐릭터 이름 검색..." />
                    <button class="btn btn-warning" type="submit">검색</button>
                </form>
            </div>
        </div>
    </div>
</div>

<div class="row g-4">
    <!-- 주간 Top DPS -->
    <div class="col-12 col-lg-5">
        <div class="card h-100">
            <div class="card-header">주간 Top DPS</div>
            <div class="card-body p-0">
                @if (Model.WeeklyTopDps.Count == 0)
                {
                    <div class="empty-state">
                        <div class="empty-icon">&#x1F4CA;</div>
                        <p>이번 주 기록이 없습니다.</p>
                    </div>
                }
                else
                {
                    <div class="list-group list-group-flush">
                        @for (int i = 0; i < Model.WeeklyTopDps.Count; i++)
                        {
                            var item = Model.WeeklyTopDps[i];
                            <a href="/records/@item.SessionId"
                               class="list-group-item list-group-item-action d-flex align-items-center gap-3 py-3"
                               style="background: transparent; border-color: var(--aion-border);">
                                <span class="rank-badge @(i < 3 ? $"rank-{i+1}" : "rank-other")">@(i + 1)</span>
                                <div class="flex-grow-1 overflow-hidden">
                                    <div class="fw-semibold text-truncate">
                                        <span class="job-@item.JobCode">@item.CharacterName</span>
                                        <small class="text-muted ms-1">(@item.ServerName)</small>
                                    </div>
                                    <small class="text-muted">@item.Target</small>
                                </div>
                                <div class="text-end">
                                    <div class="job-@item.JobCode fw-bold" data-dps="@item.Dps">@item.Dps.ToString("N0")</div>
                                    <small class="text-muted">DPS</small>
                                </div>
                            </a>
                        }
                    </div>
                }
            </div>
        </div>
    </div>

    <!-- 최근 업로드 -->
    <div class="col-12 col-lg-7">
        <div class="card h-100">
            <div class="card-header d-flex justify-content-between align-items-center">
                <span>최근 업로드</span>
                <a href="/rankings" class="btn btn-sm btn-outline-warning">전체 랭킹 보기</a>
            </div>
            <div class="card-body p-0">
                @if (Model.RecentRecords.Count == 0)
                {
                    <div class="empty-state">
                        <div class="empty-icon">&#x1F5C2;&#xFE0F;</div>
                        <p>아직 업로드된 전투 기록이 없습니다.</p>
                    </div>
                }
                else
                {
                    <div class="table-responsive">
                        <table class="table table-hover mb-0">
                            <thead>
                                <tr>
                                    <th>보스</th>
                                    <th>던전</th>
                                    <th class="text-end">파티 DPS</th>
                                    <th class="text-end">전투 시간</th>
                                    <th class="text-end">날짜</th>
                                </tr>
                            </thead>
                            <tbody>
                                @foreach (var r in Model.RecentRecords)
                                {
                                    <tr onclick="location.href='/records/@r.SessionId'" style="cursor:pointer">
                                        <td class="fw-semibold">@r.Target</td>
                                        <td class="text-muted">@r.DungeonName</td>
                                        <td class="text-end" data-dps="@r.TotalPartyDps">@r.TotalPartyDps.ToString("N0")</td>
                                        <td class="text-end text-muted">@TimeSpan.FromSeconds(r.ElapsedSeconds).ToString(@"m\분\ s\초")</td>
                                        <td class="text-end text-muted">@r.Timestamp.ToString("MM/dd HH:mm")</td>
                                    </tr>
                                }
                            </tbody>
                        </table>
                    </div>
                }
            </div>
        </div>
    </div>
</div>

@section Scripts {
<script>
// 숫자 포맷팅 적용 (utils.js 로드 후)
document.querySelectorAll('[data-dps]').forEach(el => {
    const val = parseInt(el.dataset.dps);
    if (!isNaN(val)) el.textContent = formatDps(val);
});
</script>
}
```

### Step 3: 빌드 + 실행 확인

```bash
dotnet build src/Aion2Info.Web/Aion2Info.Web.csproj
dotnet run --project src/Aion2Info.Web/Aion2Info.Web.csproj
```

브라우저에서 `http://localhost:5000/` 접속 → 빈 상태 메시지가 올바르게 표시되는지 확인.

### Step 4: 커밋

```bash
git add src/Aion2Info.Web/Pages/Index.cshtml \
        src/Aion2Info.Web/Pages/Index.cshtml.cs
git commit -m "feat: 홈 페이지 구현 — 최근 업로드 10건 + 주간 Top DPS 5건"
```

---

## Task 3: GET /api/rankings 엔드포인트

**Files:**
- 생성: `src/Aion2Info.Web/Dtos/RankingQueryDto.cs`
- 생성: `src/Aion2Info.Web/Dtos/RankingItemDto.cs`
- 생성: `src/Aion2Info.Web/Services/RankingService.cs`
- 생성: `src/Aion2Info.Web/Endpoints/RankingsEndpoints.cs`
- 수정: `src/Aion2Info.Web/Program.cs`

### Step 1: DTO 클래스 작성

`src/Aion2Info.Web/Dtos/RankingQueryDto.cs`:
```csharp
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
```

### Step 2: `RankingService.cs` 작성

```csharp
// src/Aion2Info.Web/Services/RankingService.cs
using Microsoft.EntityFrameworkCore;
using Aion2Info.Web.Data;
using Aion2Info.Web.Dtos;

namespace Aion2Info.Web.Services;

public class RankingService
{
    private readonly AppDbContext _db;

    public RankingService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<RankingResponseDto> GetRankingsAsync(RankingQueryDto query)
    {
        // pageSize 상한 적용 (PRD 5.2절: 최대 100)
        query.PageSize = Math.Clamp(query.PageSize, 1, 100);
        query.Page     = Math.Max(1, query.Page);

        // 기간 필터 기준 날짜 계산 (UTC)
        DateTime? since = query.Period switch
        {
            "daily"   => DateTime.UtcNow.Date,
            "weekly"  => DateTime.UtcNow.Date.AddDays(-(int)DateTime.UtcNow.DayOfWeek + 1),
            "monthly" => new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1, 0, 0, 0, DateTimeKind.Utc),
            _         => (DateTime?)null,
        };

        // 기본 쿼리: PlayerRecord + Character + CombatSession JOIN
        var q = _db.PlayerRecords
            .Include(pr => pr.Character)
            .Include(pr => pr.CombatSession)
            .Where(pr => pr.CombatSession.ElapsedSeconds >= 1) // 즉사 전투 제외
            .AsQueryable();

        // 필터 적용
        if (query.DungeonId.HasValue)
            q = q.Where(pr => pr.CombatSession.DungeonId == query.DungeonId);
        if (!string.IsNullOrWhiteSpace(query.Target))
            q = q.Where(pr => pr.CombatSession.Target == query.Target);
        if (query.JobCode.HasValue)
            q = q.Where(pr => pr.Character.JobCode == query.JobCode);
        if (query.ServerId.HasValue)
            q = q.Where(pr => pr.Character.ServerId == query.ServerId);
        if (since.HasValue)
            q = q.Where(pr => pr.CombatSession.Timestamp >= since.Value);

        // 정렬 적용
        q = query.Metric switch
        {
            "totalDamage" => q.OrderByDescending(pr => pr.TotalDamage),
            "critRate"    => q.OrderByDescending(pr => pr.CritRate),
            _             => q.OrderByDescending(pr => pr.Dps), // 기본: dps
        };

        var total = await q.CountAsync();

        var items = await q
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync();

        // rank 번호 = (page-1)*pageSize + 순서
        int rankOffset = (query.Page - 1) * query.PageSize;

        var result = items.Select((pr, index) => new RankingItemDto
        {
            Rank          = rankOffset + index + 1,
            SessionId     = pr.CombatSessionId,
            CharacterName = pr.Character.Name,
            ServerId      = pr.Character.ServerId,
            ServerName    = pr.Character.ServerName,
            JobCode       = pr.Character.JobCode,
            JobName       = pr.Character.JobName,
            CombatScore   = pr.Character.CombatScore,
            CombatPower   = pr.Character.CombatPower,
            Dps           = pr.Dps,
            TotalDamage   = pr.TotalDamage,
            DamagePercent = pr.DamagePercent,
            CritRate      = pr.CritRate,
            ElapsedSeconds = pr.CombatSession.ElapsedSeconds,
            Target        = pr.CombatSession.Target,
            DungeonName   = pr.CombatSession.DungeonName ?? "필드",
            Timestamp     = pr.CombatSession.Timestamp,
        }).ToList();

        return new RankingResponseDto
        {
            Total    = total,
            Page     = query.Page,
            PageSize = query.PageSize,
            Items    = result,
        };
    }
}
```

> **주의:** `PlayerRecord`에 `TotalDamage`, `DamagePercent`, `CritRate` 컬럼이 없으면 Sprint 1의 `PlayerRecord` 모델을 확인하고 실제 컬럼명으로 조정한다. `CombatSession.DungeonName`도 마찬가지로 실제 엔티티 필드를 확인할 것.

### Step 3: `RankingsEndpoints.cs` 작성

```csharp
// src/Aion2Info.Web/Endpoints/RankingsEndpoints.cs
using Aion2Info.Web.Dtos;
using Aion2Info.Web.Services;

namespace Aion2Info.Web.Endpoints;

public static class RankingsEndpoints
{
    public static WebApplication MapRankingsEndpoints(this WebApplication app)
    {
        app.MapGet("/api/rankings", async (
            int? dungeonId,
            string? target,
            int? jobCode,
            int? serverId,
            string? metric,
            string? period,
            int? page,
            int? pageSize,
            RankingService rankingService) =>
        {
            var query = new RankingQueryDto
            {
                DungeonId = dungeonId,
                Target    = target,
                JobCode   = jobCode,
                ServerId  = serverId,
                Metric    = metric  ?? "dps",
                Period    = period  ?? "all",
                Page      = page     ?? 1,
                PageSize  = pageSize ?? 50,
            };

            var result = await rankingService.GetRankingsAsync(query);
            return Results.Ok(result);
        })
        .WithName("GetRankings")
        .WithTags("Rankings");

        return app;
    }
}
```

### Step 4: `Program.cs`에 서비스 + 엔드포인트 등록

`Program.cs` 에서 기존 `MapRecordsEndpoints()` 호출 아래에 추가:

```csharp
// 서비스 등록 (builder.Build() 이전)
builder.Services.AddScoped<RankingService>();

// 엔드포인트 등록 (app.Run() 이전)
app.MapRankingsEndpoints();
```

### Step 5: 빌드 확인

```bash
dotnet build src/Aion2Info.Web/Aion2Info.Web.csproj
```

기대 결과: `Build succeeded. 0 Error(s)`

### Step 6: API 동작 검증 (dotnet run 후)

```bash
# 서버 실행
dotnet run --project src/Aion2Info.Web/Aion2Info.Web.csproj &

# 기본 랭킹 조회 (빈 DB이므로 total: 0 예상)
curl -s "http://localhost:5000/api/rankings" | python -m json.tool

# 기간 필터 + 직업 필터
curl -s "http://localhost:5000/api/rankings?period=weekly&jobCode=0&pageSize=10" | python -m json.tool
```

기대 결과:
```json
{
  "total": 0,
  "page": 1,
  "pageSize": 10,
  "items": []
}
```

### Step 7: 커밋

```bash
git add src/Aion2Info.Web/Dtos/RankingQueryDto.cs \
        src/Aion2Info.Web/Services/RankingService.cs \
        src/Aion2Info.Web/Endpoints/RankingsEndpoints.cs \
        src/Aion2Info.Web/Program.cs
git commit -m "feat: GET /api/rankings 엔드포인트 + RankingService 구현 (PRD 5.2절)"
```

---

## Task 4: 랭킹 페이지 — 필터 패널 + 랭킹 테이블

**Files:**
- 생성: `src/Aion2Info.Web/Pages/Rankings/Index.cshtml`
- 생성: `src/Aion2Info.Web/Pages/Rankings/Index.cshtml.cs`

### Step 1: `Rankings/Index.cshtml.cs` (PageModel) 작성

```csharp
// src/Aion2Info.Web/Pages/Rankings/Index.cshtml.cs
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Aion2Info.Web.Data;
using Aion2Info.Web.Dtos;
using Aion2Info.Web.Services;

namespace Aion2Info.Web.Pages.Rankings;

public class IndexModel : PageModel
{
    private readonly RankingService _rankingService;
    private readonly AppDbContext _db;

    public IndexModel(RankingService rankingService, AppDbContext db)
    {
        _rankingService = rankingService;
        _db = db;
    }

    // 필터 파라미터 (쿼리스트링 바인딩)
    [BindProperty(SupportsGet = true)] public int?    DungeonId { get; set; }
    [BindProperty(SupportsGet = true)] public string? Target    { get; set; }
    [BindProperty(SupportsGet = true)] public int?    JobCode   { get; set; }
    [BindProperty(SupportsGet = true)] public int?    ServerId  { get; set; }
    [BindProperty(SupportsGet = true)] public string  Metric    { get; set; } = "dps";
    [BindProperty(SupportsGet = true)] public string  Period    { get; set; } = "all";
    [BindProperty(SupportsGet = true)] public int     Page      { get; set; } = 1;

    // 결과
    public RankingResponseDto Rankings { get; set; } = new();

    // 필터 드롭다운용 데이터
    public List<(int Id, string Name)> Dungeons    { get; set; } = new();
    public List<string>                BossTargets  { get; set; } = new();
    public List<(int Id, string Name)> Servers      { get; set; } = new();

    // 직업 목록 (직업 토글 버튼용)
    public static readonly (int Code, string Name)[] Jobs =
    {
        (0, "검성"), (1, "궁성"), (2, "마도성"), (3, "살성"),
        (4, "정령성"), (5, "성직자"), (6, "성악사"), (7, "투사"),
    };

    public int TotalPages => Rankings.PageSize > 0
        ? (int)Math.Ceiling((double)Rankings.Total / Rankings.PageSize)
        : 1;

    public async Task OnGetAsync()
    {
        // 필터 드롭다운 데이터 로드 (고유 던전 목록)
        Dungeons = await _db.CombatSessions
            .Where(s => s.DungeonId != null)
            .Select(s => new { s.DungeonId, s.DungeonName })
            .Distinct()
            .OrderBy(x => x.DungeonName)
            .Select(x => ValueTuple.Create(x.DungeonId!.Value, x.DungeonName ?? "알 수 없음"))
            .ToListAsync();

        // 선택된 던전의 보스 목록
        if (DungeonId.HasValue)
        {
            BossTargets = await _db.CombatSessions
                .Where(s => s.DungeonId == DungeonId)
                .Select(s => s.Target)
                .Distinct()
                .OrderBy(t => t)
                .ToListAsync();
        }

        // 서버 목록
        Servers = await _db.Characters
            .Select(c => new { c.ServerId, c.ServerName })
            .Distinct()
            .OrderBy(x => x.ServerName)
            .Select(x => ValueTuple.Create(x.ServerId, x.ServerName))
            .ToListAsync();

        // 랭킹 데이터 조회
        var query = new RankingQueryDto
        {
            DungeonId = DungeonId,
            Target    = Target,
            JobCode   = JobCode,
            ServerId  = ServerId,
            Metric    = Metric,
            Period    = Period,
            Page      = Page,
            PageSize  = 50,
        };

        Rankings = await _rankingService.GetRankingsAsync(query);
    }
}
```

### Step 2: `Rankings/Index.cshtml` Razor 뷰 작성

```html
@page
@model Aion2Info.Web.Pages.Rankings.IndexModel
@{
    ViewData["Title"] = "랭킹";
}

<h4 class="mb-3" style="color: var(--aion-accent);">전투 기록 랭킹</h4>

<!-- 필터 패널 -->
<div class="filter-panel mb-3">
    <form method="get" id="filterForm">
        <div class="row g-2 align-items-end">
            <!-- 던전 선택 -->
            <div class="col-12 col-sm-6 col-md-3 col-lg-2">
                <label class="form-label small text-muted mb-1">던전</label>
                <select name="dungeonId" class="form-select form-select-sm" id="dungeonSelect">
                    <option value="">전체 던전</option>
                    @foreach (var d in Model.Dungeons)
                    {
                        <option value="@d.Id" @(Model.DungeonId == d.Id ? "selected" : "")>@d.Name</option>
                    }
                </select>
            </div>
            <!-- 보스 선택 (던전 선택 시 활성화) -->
            <div class="col-12 col-sm-6 col-md-3 col-lg-2">
                <label class="form-label small text-muted mb-1">보스</label>
                <select name="target" class="form-select form-select-sm" id="bossSelect">
                    <option value="">전체 보스</option>
                    @foreach (var t in Model.BossTargets)
                    {
                        <option value="@t" @(Model.Target == t ? "selected" : "")>@t</option>
                    }
                </select>
            </div>
            <!-- 서버 선택 -->
            <div class="col-12 col-sm-6 col-md-2 col-lg-2">
                <label class="form-label small text-muted mb-1">서버</label>
                <select name="serverId" class="form-select form-select-sm">
                    <option value="">전체 서버</option>
                    @foreach (var s in Model.Servers)
                    {
                        <option value="@s.Id" @(Model.ServerId == s.Id ? "selected" : "")>@s.Name</option>
                    }
                </select>
            </div>
            <!-- 정렬 기준 -->
            <div class="col-12 col-sm-6 col-md-2 col-lg-2">
                <label class="form-label small text-muted mb-1">정렬 기준</label>
                <select name="metric" class="form-select form-select-sm">
                    <option value="dps"         @(Model.Metric == "dps"         ? "selected" : "")>DPS</option>
                    <option value="totalDamage" @(Model.Metric == "totalDamage" ? "selected" : "")>총 피해량</option>
                    <option value="critRate"    @(Model.Metric == "critRate"    ? "selected" : "")>치명타율</option>
                </select>
            </div>
            <!-- 검색 버튼 -->
            <div class="col-12 col-sm-auto">
                <button type="submit" class="btn btn-warning btn-sm w-100">적용</button>
            </div>
            @if (Model.DungeonId.HasValue || Model.Target != null || Model.JobCode.HasValue || Model.ServerId.HasValue || Model.Period != "all" || Model.Metric != "dps")
            {
                <div class="col-12 col-sm-auto">
                    <a href="/rankings" class="btn btn-outline-secondary btn-sm w-100">초기화</a>
                </div>
            }
        </div>

        <!-- 기간 필터 탭 -->
        <div class="mt-2 d-flex gap-1 flex-wrap">
            @foreach (var (key, label) in new[] { ("all","전체"), ("daily","일간"), ("weekly","주간"), ("monthly","월간") })
            {
                <a href="@Url.Page("/Rankings/Index", new { dungeonId = Model.DungeonId, target = Model.Target, jobCode = Model.JobCode, serverId = Model.ServerId, metric = Model.Metric, period = key })"
                   class="period-tabs nav-link @(Model.Period == key ? "active" : "")">
                    @label
                </a>
            }
        </div>

        <!-- 직업 토글 -->
        <div class="mt-2 d-flex gap-1 flex-wrap">
            <span class="small text-muted me-1 align-self-center">직업:</span>
            <a href="@Url.Page("/Rankings/Index", new { dungeonId = Model.DungeonId, target = Model.Target, serverId = Model.ServerId, metric = Model.Metric, period = Model.Period })"
               class="job-toggle @(Model.JobCode == null ? "active" : "")">전체</a>
            @foreach (var job in IndexModel.Jobs)
            {
                <a href="@Url.Page("/Rankings/Index", new { dungeonId = Model.DungeonId, target = Model.Target, jobCode = job.Code, serverId = Model.ServerId, metric = Model.Metric, period = Model.Period })"
                   class="job-toggle job-@job.Code @(Model.JobCode == job.Code ? "active" : "")">
                    @job.Name
                </a>
            }
        </div>
    </form>
</div>

<!-- 랭킹 결과 요약 -->
<div class="d-flex justify-content-between align-items-center mb-2">
    <small class="text-muted">
        총 <strong class="text-light">@Model.Rankings.Total.ToString("N0")</strong>건
        @if (Model.TotalPages > 1)
        {
            <span>(@Model.Page / @Model.TotalPages 페이지)</span>
        }
    </small>
</div>

<!-- 랭킹 테이블 -->
<div class="card">
    <div class="card-body p-0">
        @if (Model.Rankings.Items.Count == 0)
        {
            <div class="empty-state">
                <div class="empty-icon">&#x1F4CB;</div>
                <p>조건에 맞는 기록이 없습니다.</p>
            </div>
        }
        else
        {
            <div class="table-responsive">
                <table class="table table-hover mb-0">
                    <thead>
                        <tr>
                            <th style="width: 50px;">#</th>
                            <th>캐릭터</th>
                            <th>서버</th>
                            <th>직업</th>
                            <th class="text-end">전투력</th>
                            <th class="text-end">DPS</th>
                            <th class="text-end">피해량</th>
                            <th class="text-end">기여율</th>
                            <th class="text-end">치명타</th>
                            <th class="text-end">시간</th>
                            <th class="text-end">날짜</th>
                        </tr>
                    </thead>
                    <tbody>
                        @foreach (var item in Model.Rankings.Items)
                        {
                            <tr onclick="location.href='/records/@item.SessionId'" title="@item.Target — @item.DungeonName">
                                <td>
                                    <span class="rank-badge @(item.Rank <= 3 ? $"rank-{item.Rank}" : "rank-other")">
                                        @item.Rank
                                    </span>
                                </td>
                                <td class="fw-semibold job-@item.JobCode">@item.CharacterName</td>
                                <td class="text-muted small">@item.ServerName</td>
                                <td class="job-@item.JobCode small">@item.JobName</td>
                                <td class="text-end small">@item.CombatPower.ToString("N0")</td>
                                <td class="text-end fw-semibold" data-dps="@item.Dps">@item.Dps.ToString("N0")</td>
                                <td class="text-end small" data-damage="@item.TotalDamage">@item.TotalDamage.ToString("N0")</td>
                                <td class="text-end small">@item.DamagePercent.ToString("F1")%</td>
                                <td class="text-end small">@item.CritRate.ToString("F1")%</td>
                                <td class="text-end small text-muted">@TimeSpan.FromSeconds(item.ElapsedSeconds).ToString(@"m\분\ s\초")</td>
                                <td class="text-end small text-muted">@item.Timestamp.ToString("MM/dd")</td>
                            </tr>
                        }
                    </tbody>
                </table>
            </div>
        }
    </div>
</div>

<!-- 페이지네이션 -->
@if (Model.TotalPages > 1)
{
    <nav class="mt-3" aria-label="랭킹 페이지네이션">
        <ul class="pagination pagination-sm justify-content-center flex-wrap">
            @if (Model.Page > 1)
            {
                <li class="page-item">
                    <a class="page-link" href="@Url.Page("/Rankings/Index", new { dungeonId = Model.DungeonId, target = Model.Target, jobCode = Model.JobCode, serverId = Model.ServerId, metric = Model.Metric, period = Model.Period, page = Model.Page - 1 })">
                        &laquo;
                    </a>
                </li>
            }
            @{
                int startPage = Math.Max(1, Model.Page - 3);
                int endPage   = Math.Min(Model.TotalPages, Model.Page + 3);
            }
            @for (int p = startPage; p <= endPage; p++)
            {
                <li class="page-item @(p == Model.Page ? "active" : "")">
                    <a class="page-link" href="@Url.Page("/Rankings/Index", new { dungeonId = Model.DungeonId, target = Model.Target, jobCode = Model.JobCode, serverId = Model.ServerId, metric = Model.Metric, period = Model.Period, page = p })">
                        @p
                    </a>
                </li>
            }
            @if (Model.Page < Model.TotalPages)
            {
                <li class="page-item">
                    <a class="page-link" href="@Url.Page("/Rankings/Index", new { dungeonId = Model.DungeonId, target = Model.Target, jobCode = Model.JobCode, serverId = Model.ServerId, metric = Model.Metric, period = Model.Period, page = Model.Page + 1 })">
                        &raquo;
                    </a>
                </li>
            }
        </ul>
    </nav>
}

@section Scripts {
<script>
// 숫자 포맷팅 적용
document.querySelectorAll('[data-dps]').forEach(el => {
    const val = parseInt(el.dataset.dps);
    if (!isNaN(val)) el.textContent = formatDps(val);
});
document.querySelectorAll('[data-damage]').forEach(el => {
    const val = parseInt(el.dataset.damage);
    if (!isNaN(val)) el.textContent = formatDamage(val);
});

// 던전 변경 시 페이지 재로드 (보스 목록 갱신)
document.getElementById('dungeonSelect').addEventListener('change', function () {
    document.getElementById('filterForm').submit();
});
</script>
}
```

### Step 3: Pages 폴더에 Rankings 디렉토리 생성 확인

```bash
ls src/Aion2Info.Web/Pages/Rankings/ 2>/dev/null || echo "Rankings 폴더 생성 필요"
```

Rankings 폴더가 없으면:
```bash
mkdir -p src/Aion2Info.Web/Pages/Rankings
```

### Step 4: 빌드 확인

```bash
dotnet build src/Aion2Info.Web/Aion2Info.Web.csproj
```

기대 결과: `Build succeeded. 0 Error(s)`

### Step 5: 통합 테스트 실행 (기존 테스트 회귀 확인)

```bash
dotnet test tests/Aion2Info.Tests/Aion2Info.Tests.csproj --verbosity normal
```

기대 결과: 기존 Sprint 2 테스트 전체 통과.

### Step 6: 커밋

```bash
git add src/Aion2Info.Web/Pages/Rankings/
git commit -m "feat: 랭킹 페이지 구현 — 필터 패널 + 랭킹 테이블 + 페이지네이션"
```

---

## 완료 기준 (Definition of Done)

- ⬜ `dotnet build` 성공 (0 Error)
- ⬜ 기존 xUnit 테스트 전체 통과 (`dotnet test`)
- ⬜ `http://localhost:5000/` — 홈 페이지 렌더링 (빈 상태 메시지 또는 데이터 표시)
- ⬜ `http://localhost:5000/rankings` — 랭킹 페이지 렌더링 (필터 패널 + 빈 테이블)
- ⬜ `GET /api/rankings` — 200 응답, 올바른 JSON 스키마 반환
- ⬜ `GET /api/rankings?period=weekly&jobCode=0` — 필터 파라미터 적용 동작 확인
- ⬜ 네비게이션 바에서 홈 / 랭킹 / 던전 링크 표시
- ⬜ 다크 테마 색상이 site.css 기준으로 올바르게 적용됨
- ⬜ 직업별 색상 클래스 (`job-0` ~ `job-7`) CSS에 정의됨
- ⬜ 랭킹 테이블 행 클릭 시 `/records/{id}` 이동 동작 (JS `onclick` 확인)
- ⬜ 기간 탭 / 직업 토글 클릭 시 URL 쿼리스트링 반영
- ⬜ 페이지네이션 UI 정상 렌더링 (데이터 50건 초과 시)
- ⬜ 브라우저 콘솔 에러 없음

---

## 예상 산출물

| 파일 | 설명 |
|------|------|
| `Pages/Shared/_Layout.cshtml` | 네비게이션 바, 검색 바, 푸터 포함 공통 레이아웃 |
| `wwwroot/css/site.css` | FFLogs 다크 테마 + 직업별 색상 CSS |
| `wwwroot/js/utils.js` | `formatDps`, `formatDamage`, `formatTime`, `formatPercent` |
| `Pages/Index.cshtml` + `.cs` | 홈 페이지 (최근 10건 + 주간 Top 5) |
| `Dtos/RankingQueryDto.cs` | 랭킹 쿼리/응답 DTO 3종 |
| `Services/RankingService.cs` | 랭킹 쿼리 비즈니스 로직 |
| `Endpoints/RankingsEndpoints.cs` | GET /api/rankings Minimal API |
| `Pages/Rankings/Index.cshtml` + `.cs` | 랭킹 페이지 (필터 + 테이블 + 페이지네이션) |

---

## 의존성 및 리스크

| 리스크 | 내용 | 대응 방안 |
|--------|------|-----------|
| 엔티티 필드 불일치 | Sprint 1 `PlayerRecord`, `CombatSession` 실제 컬럼명이 이 문서와 다를 수 있음 | 각 Task 시작 전 모델 파일 확인 후 필드명 조정 |
| `DungeonName` 미존재 | `CombatSession`에 `DungeonName`이 없고 `DungeonId`만 있을 수 있음 | DungeonId → 하드코딩 맵 또는 별도 Dungeons 테이블 추후 도입 전까지 null 처리 |
| Razor Pages 라우팅 | `Pages/Rankings/Index.cshtml`의 `@page` 라우트가 `/rankings`와 충돌 가능 | `@page "/rankings"` 명시적 라우트 지정 |
| Bootstrap CDN 의존성 | 오프라인 환경에서 CDN 로드 실패 | 필요 시 `wwwroot/lib/bootstrap/`에 로컬 복사 |

---

## Playwright MCP 검증 시나리오

Sprint 3 완료 후 `sprint-close` 에이전트가 아래 시나리오를 실행한다.

**홈 페이지:**
```
1. browser_navigate → http://localhost:5000/
2. browser_snapshot → 네비게이션 바, 검색 바, 빈 상태(또는 최근 업로드 목록) 확인
3. browser_console_messages(level: "error") → 에러 없음 확인
```

**랭킹 페이지:**
```
1. browser_navigate → http://localhost:5000/rankings
2. browser_snapshot → 필터 패널(던전/기간/직업 토글) + 랭킹 테이블 영역 확인
3. browser_click → 기간 탭 "주간" 클릭
4. browser_snapshot → URL에 period=weekly 반영 확인
5. browser_click → 직업 "검성" 토글 클릭
6. browser_snapshot → URL에 jobCode=0 반영 확인
7. browser_console_messages(level: "error") → 에러 없음
8. browser_network_requests → /api/rankings 호출 200 확인
```
