# Sprint 2: 업로드 API + 병합 로직

> **For Claude:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task.

**Goal:** `POST /api/records` 엔드포인트를 완성하고, PRD 8절 기준의 동일 전투 병합 로직(`CombatMergeService`)을 구현하여 클라이언트에서 실제 전투 데이터를 업로드할 수 있는 상태를 만든다.

**Architecture:** Sprint 1에서 완성된 EF Core 모델과 DTO를 활용한다. Minimal API 엔드포인트(`Endpoints/RecordsEndpoints.cs`)가 요청을 수신하고, `CombatMergeService`에 병합 판단을 위임한다. 서비스는 DB에서 후보 세션을 조회하고 (±30초 + 동일 타겟 + 파티원 겹침) 병합 여부를 결정한 뒤, 신규 저장 또는 병합 처리를 수행한다. xUnit 통합 테스트는 인메모리 SQLite를 사용하여 실제 DB 동작을 검증한다.

**Tech Stack:** .NET 8.0, ASP.NET Core 8.0 Minimal API, Entity Framework Core 8.0, SQLite (WAL), xUnit 2.x, Microsoft.AspNetCore.Mvc.Testing

---

## 스프린트 메타 정보

| 항목 | 내용 |
|------|------|
| 스프린트 번호 | Sprint 2 |
| 기간 | 2026-04-08 ~ 2026-04-14 (1주) |
| Phase | Phase 1: 프로젝트 기반 + 데이터 수집 API |
| 우선순위 | Must Have (Task 1, 2) / Should Have (Task 3) |
| 브랜치 | `sprint2` |
| 선행 조건 | Sprint 1 완료 — 엔티티 모델, DTO, 마이그레이션 완성 |

## 스프린트 목표

1. `POST /api/records` Minimal API 엔드포인트 구현 (요청 파싱, 검증, Character upsert, 신규 세션 저장)
2. `CombatMergeService` — 동일 전투 판별 및 병합 처리 로직 구현
3. 중복 업로드 방지 (같은 업로더 재업로드 시 409 Conflict)
4. xUnit 테스트 프로젝트 생성 + 통합/단위 테스트 작성

---

## 구현 범위

### 포함 항목
- `POST /api/records` 엔드포인트 전체 (신규 저장, 병합, 중복 거부)
- `CombatMergeService` (병합 판별 + 처리)
- Character upsert (`(Name, ServerId)` 기준 없으면 생성, 있으면 `LastSeenAt`/`CombatPower` 갱신)
- `tests/Aion2Info.Tests` xUnit 프로젝트 생성 + 테스트 작성
- `Program.cs`에 Razor Pages + 유효성 검사 미들웨어 등록

### 제외 항목
- GET 계열 API (`/api/rankings`, `/api/records/{id}` 등) — Sprint 3-4 범위
- Razor Pages UI — Sprint 3-4 범위
- CORS 설정 — Sprint 4 (배포 준비) 범위

---

## 의존성 및 전제 조건

| 항목 | 상태 | 비고 |
|------|------|------|
| EF Core 엔티티 7종 (`CombatSession`, `Character`, `PlayerRecord`, `SkillRecord`, `BuffRecord`, `BossDebuffRecord`, `TimelineEntry`) | ✅ 완료 | Sprint 1 산출물 |
| `AppDbContext` + Fluent API 인덱스/관계 | ✅ 완료 | Sprint 1 산출물 |
| `CombatRecordUploadDto` + 검증 어트리뷰트 | ✅ 완료 | Sprint 1 산출물 |
| `CombatRecordResponseDto` | ✅ 완료 | Sprint 1 산출물 |
| `Program.cs` SQLite WAL 설정 | ✅ 완료 | Sprint 1 산출물 |
| `Microsoft.AspNetCore.Mvc.Testing` NuGet | ⬜ 미설치 | Task 3에서 추가 |

---

## 작업 분해 (Task Breakdown)

### Task 1: POST /api/records 엔드포인트 구현 [Must Have]

**파일:**
- 생성: `src/Aion2Info.Web/Endpoints/RecordsEndpoints.cs`
- 수정: `src/Aion2Info.Web/Program.cs`

**예상 소요:** 3~4시간

#### Step 1: Program.cs에 Razor Pages + 유효성 검사 서비스 등록

`src/Aion2Info.Web/Program.cs`에 아래 내용을 추가한다.

```csharp
builder.Services.AddRazorPages();
builder.Services.AddEndpointsApiExplorer();

// CombatMergeService DI 등록 (Task 2에서 구현)
// builder.Services.AddScoped<CombatMergeService>();
```

`app.MapGet("/", ...)` 아래에 엔드포인트 매핑 호출을 추가한다.

```csharp
app.MapRazorPages();
app.MapRecordsEndpoints();
```

**확인:** `dotnet build` 성공.

#### Step 2: RecordsEndpoints.cs 파일 생성 — 엔드포인트 등록

`src/Aion2Info.Web/Endpoints/RecordsEndpoints.cs`를 생성한다. Minimal API 확장 메서드 패턴을 사용한다.

```csharp
using Microsoft.AspNetCore.Mvc;
using Aion2Info.Web.Data;
using Aion2Info.Web.Dtos;
using Aion2Info.Web.Models;
using Aion2Info.Web.Services;
using Microsoft.EntityFrameworkCore;

namespace Aion2Info.Web.Endpoints;

public static class RecordsEndpoints
{
    public static void MapRecordsEndpoints(this WebApplication app)
    {
        app.MapPost("/api/records", UploadRecord)
           .WithName("UploadRecord")
           .Accepts<CombatRecordUploadDto>("application/json")
           .Produces<CombatRecordResponseDto>(200)
           .Produces(400)
           .Produces(409);
    }

    private static async Task<IResult> UploadRecord(
        [FromBody] CombatRecordUploadDto dto,
        AppDbContext db,
        CombatMergeService mergeService,
        CancellationToken ct)
    {
        // 구현은 Step 3~5에서 채움
        throw new NotImplementedException();
    }
}
```

**확인:** `dotnet build` — `NotImplementedException`으로 빌드만 통과하면 됨.

#### Step 3: 수동 유효성 검사 헬퍼 구현

Minimal API는 `[ApiController]`의 자동 ModelState 검사가 없으므로 직접 검증한다.

`RecordsEndpoints.cs`의 `UploadRecord` 메서드 상단에 추가:

```csharp
// 수동 유효성 검사
var validationResults = new List<System.ComponentModel.DataAnnotations.ValidationResult>();
var validationContext = new System.ComponentModel.DataAnnotations.ValidationContext(dto);
if (!System.ComponentModel.DataAnnotations.Validator.TryValidateObject(dto, validationContext, validationResults, true))
{
    var errors = validationResults.Select(r => r.ErrorMessage).ToList();
    return Results.BadRequest(new { error = string.Join("; ", errors) });
}

// Players 최소 1명 검사
if (dto.Players == null || dto.Players.Count == 0)
{
    return Results.BadRequest(new { error = "players 필드는 최소 1명 이상이어야 합니다." });
}
```

#### Step 4: Character upsert 로직 구현

`RecordsEndpoints.cs`에 private 메서드로 분리한다.

```csharp
private static async Task<Character> UpsertCharacterAsync(
    AppDbContext db,
    PlayerUploadDto player,
    DateTime sessionTimestamp,
    CancellationToken ct)
{
    var character = await db.Characters
        .FirstOrDefaultAsync(c => c.Name == player.Name && c.ServerId == player.ServerId, ct);

    if (character is null)
    {
        character = new Character
        {
            Name = player.Name,
            ServerId = player.ServerId,
            ServerName = player.ServerName,
            JobCode = player.JobCode,
            JobName = player.JobName,
            CombatPower = player.CombatPower,
            CombatScore = player.CombatScore,
            LastSeenAt = sessionTimestamp
        };
        db.Characters.Add(character);
    }
    else
    {
        // LastSeenAt과 CombatPower는 최신 값으로 갱신
        character.LastSeenAt = sessionTimestamp;
        character.CombatPower = player.CombatPower;
        character.CombatScore = player.CombatScore;
        character.ServerName = player.ServerName;
        character.JobName = player.JobName;
    }

    return character;
}
```

#### Step 5: DTO → 엔티티 매핑 + 신규 세션 저장 로직 구현

`UploadRecord` 메서드의 나머지 구현을 채운다.

```csharp
// CombatMergeService에 병합/중복 판단 위임
var mergeResult = await mergeService.ProcessUploadAsync(dto, db, ct);

if (mergeResult.IsDuplicate)
{
    return Results.Conflict(new { error = "동일 업로더의 중복 업로드입니다." });
}

if (mergeResult.IsMerged)
{
    return Results.Ok(new CombatRecordResponseDto
    {
        SessionId = mergeResult.SessionId,
        Merged = true
    });
}

// 신규 세션 — Character upsert 수행
var session = new CombatSession
{
    ClientId = dto.Id,
    Timestamp = dto.Timestamp,
    ElapsedSeconds = dto.ElapsedSeconds,
    TotalPartyDamage = dto.TotalPartyDamage,
    Target = dto.Target,
    TargetMaxHp = dto.TargetMaxHp,
    DungeonId = dto.DungeonId,
    DungeonName = dto.DungeonName,
    CreatedAt = DateTime.UtcNow
};
db.CombatSessions.Add(session);
await db.SaveChangesAsync(ct); // Id 확보

foreach (var playerDto in dto.Players)
{
    var character = await UpsertCharacterAsync(db, playerDto, dto.Timestamp, ct);
    await db.SaveChangesAsync(ct); // Character Id 확보

    var playerRecord = new PlayerRecord
    {
        CombatSessionId = session.Id,
        CharacterId = character.Id,
        TotalDamage = playerDto.TotalDamage,
        Dps = playerDto.Dps,
        WallDps = playerDto.WallDps,
        DamagePercent = playerDto.DamagePercent,
        CritRate = playerDto.CritRate,
        HealTotal = playerDto.HealTotal,
        IsUploader = playerDto.IsUploader,
        CombatPower = playerDto.CombatPower,
        CombatScore = playerDto.CombatScore
    };
    db.PlayerRecords.Add(playerRecord);
    await db.SaveChangesAsync(ct);

    // 스킬 기록
    if (playerDto.TopSkills is not null)
    {
        foreach (var skill in playerDto.TopSkills)
        {
            db.SkillRecords.Add(new SkillRecord
            {
                PlayerRecordId = playerRecord.Id,
                SkillName = skill.SkillName,
                SkillIconUrl = skill.SkillIconUrl,
                SkillType = skill.SkillType,
                Specs = skill.Specs,
                TotalDamage = skill.TotalDamage,
                Percent = skill.Percent,
                Dps = skill.Dps,
                HitCount = skill.HitCount,
                CritCount = skill.CritCount,
                BackCount = skill.BackCount,
                HardHitCount = skill.HardHitCount,
                PerfectCount = skill.PerfectCount,
                MultiHitCount = skill.MultiHitCount,
                BlockCount = skill.BlockCount,
                EvadeCount = skill.EvadeCount,
                MinDamage = skill.MinDamage,
                MaxDamage = skill.MaxDamage,
                AvgDamage = skill.AvgDamage
            });
        }
    }

    // 버프 업타임
    if (playerDto.BuffUptime is not null)
    {
        foreach (var buff in playerDto.BuffUptime)
        {
            db.BuffRecords.Add(new BuffRecord
            {
                PlayerRecordId = playerRecord.Id,
                BuffId = buff.BuffId,
                Name = buff.Name,
                IconUrl = buff.IconUrl,
                UptimeSeconds = buff.UptimeSeconds,
                UptimePercent = buff.UptimePercent
            });
        }
    }
}

// 타임라인
if (dto.Timeline is not null)
{
    foreach (var entry in dto.Timeline)
    {
        db.TimelineEntries.Add(new TimelineEntry
        {
            CombatSessionId = session.Id,
            Second = entry.Second,
            PlayersJson = entry.PlayersJson
        });
    }
}

// 보스 디버프
if (dto.BossDebuffs is not null)
{
    foreach (var debuff in dto.BossDebuffs)
    {
        db.BossDebuffRecords.Add(new BossDebuffRecord
        {
            CombatSessionId = session.Id,
            BuffId = debuff.BuffId,
            Name = debuff.Name,
            IconUrl = debuff.IconUrl,
            UptimeSeconds = debuff.UptimeSeconds,
            UptimePercent = debuff.UptimePercent,
            CasterName = debuff.CasterName
        });
    }
}

await db.SaveChangesAsync(ct);

return Results.Ok(new CombatRecordResponseDto
{
    SessionId = session.Id,
    Merged = false
});
```

**확인:** `dotnet build` 성공 (`CombatMergeService` 미구현이므로 스텁 클래스 먼저 생성 필요 — Task 2 Step 1 참조).

---

### Task 2: CombatMergeService 구현 [Must Have]

**파일:**
- 생성: `src/Aion2Info.Web/Services/CombatMergeService.cs`
- 생성: `src/Aion2Info.Web/Services/MergeResult.cs`
- 수정: `src/Aion2Info.Web/Program.cs` (DI 등록 주석 해제)

**예상 소요:** 4~5시간

#### Step 1: MergeResult 레코드 정의

`src/Aion2Info.Web/Services/MergeResult.cs`를 생성한다.

```csharp
namespace Aion2Info.Web.Services;

/// <summary>병합 처리 결과</summary>
public record MergeResult(
    int SessionId,
    bool IsMerged,
    bool IsDuplicate
);
```

#### Step 2: CombatMergeService 스텁 생성 (빌드 확인용)

`src/Aion2Info.Web/Services/CombatMergeService.cs`를 생성한다.

```csharp
using Aion2Info.Web.Data;
using Aion2Info.Web.Dtos;

namespace Aion2Info.Web.Services;

/// <summary>전투 기록 병합 로직 — PRD 8절 기준</summary>
public class CombatMergeService
{
    public Task<MergeResult> ProcessUploadAsync(
        CombatRecordUploadDto dto,
        AppDbContext db,
        CancellationToken ct)
    {
        // Step 3~5에서 구현
        throw new NotImplementedException();
    }
}
```

`Program.cs`의 DI 등록 주석을 해제한다.

```csharp
builder.Services.AddScoped<CombatMergeService>();
```

**확인:** `dotnet build` 성공.

#### Step 3: 동일 전투 후보 조회 — 타임스탬프 + 타겟 필터

PRD 8.1절 조건 1, 2를 구현한다.

```csharp
public async Task<MergeResult> ProcessUploadAsync(
    CombatRecordUploadDto dto,
    AppDbContext db,
    CancellationToken ct)
{
    var windowStart = dto.Timestamp.AddSeconds(-30);
    var windowEnd = dto.Timestamp.AddSeconds(30);

    // 조건 1 (타임스탬프 ±30초) + 조건 2 (동일 타겟) 만족하는 후보 세션 조회
    var candidates = await db.CombatSessions
        .Where(s => s.Target == dto.Target
                 && s.Timestamp >= windowStart
                 && s.Timestamp <= windowEnd)
        .Include(s => s.PlayerRecords)
            .ThenInclude(pr => pr.Character)
        .ToListAsync(ct);

    if (candidates.Count == 0)
    {
        // 신규 전투
        return new MergeResult(SessionId: 0, IsMerged: false, IsDuplicate: false);
    }

    // Step 4에서 파티원 겹침 검사
    // ...
}
```

#### Step 4: 파티원 겹침 검사 + 중복 업로드 판별

PRD 8.1절 조건 3과 PRD 8.3절을 구현한다.

```csharp
    // 업로더 식별 (IsUploader: true인 플레이어)
    var uploaderDto = dto.Players.FirstOrDefault(p => p.IsUploader);

    foreach (var candidate in candidates)
    {
        // 조건 3: 파티원 1명 이상 겹침 — (Name, ServerId) 기준
        var existingKeys = candidate.PlayerRecords
            .Select(pr => (pr.Character.Name, pr.Character.ServerId))
            .ToHashSet();

        var newKeys = dto.Players
            .Select(p => (p.Name, p.ServerId))
            .ToHashSet();

        bool hasOverlap = existingKeys.Overlaps(newKeys);
        if (!hasOverlap) continue;

        // 동일 전투로 판별됨 — PRD 8.3절: 같은 업로더 재업로드 체크
        if (uploaderDto is not null)
        {
            bool isDuplicate = candidate.PlayerRecords.Any(pr =>
                pr.IsUploader &&
                pr.Character.Name == uploaderDto.Name &&
                pr.Character.ServerId == uploaderDto.ServerId);

            if (isDuplicate)
            {
                return new MergeResult(
                    SessionId: candidate.Id,
                    IsMerged: false,
                    IsDuplicate: true);
            }
        }

        // Step 5에서 병합 처리
        await MergeIntoExistingSessionAsync(candidate, dto, db, ct);
        return new MergeResult(
            SessionId: candidate.Id,
            IsMerged: true,
            IsDuplicate: false);
    }

    // 겹치는 후보 없음 — 신규 전투
    return new MergeResult(SessionId: 0, IsMerged: false, IsDuplicate: false);
```

#### Step 5: 병합 처리 메서드 구현

PRD 8.2절 규칙을 구현한다.

```csharp
private static async Task MergeIntoExistingSessionAsync(
    CombatSession existing,
    CombatRecordUploadDto dto,
    AppDbContext db,
    CancellationToken ct)
{
    // 규칙 3: TotalPartyDamage — 더 큰 값으로 갱신
    if (dto.TotalPartyDamage > existing.TotalPartyDamage)
    {
        existing.TotalPartyDamage = dto.TotalPartyDamage;
    }

    // 기존 플레이어 키 집합 (Name + ServerId)
    var existingPlayerKeys = existing.PlayerRecords
        .Select(pr => (pr.Character.Name, pr.Character.ServerId))
        .ToHashSet();

    foreach (var playerDto in dto.Players)
    {
        var key = (playerDto.Name, playerDto.ServerId);

        // 규칙 2: 이미 존재하는 플레이어 → 기존 데이터 유지 (먼저 업로드된 것 우선)
        if (existingPlayerKeys.Contains(key)) continue;

        // 규칙 1: 기존 세션에 없는 플레이어 → PlayerRecord 추가
        var character = await db.Characters
            .FirstOrDefaultAsync(c => c.Name == playerDto.Name && c.ServerId == playerDto.ServerId, ct);

        if (character is null)
        {
            character = new Models.Character
            {
                Name = playerDto.Name,
                ServerId = playerDto.ServerId,
                ServerName = playerDto.ServerName,
                JobCode = playerDto.JobCode,
                JobName = playerDto.JobName,
                CombatPower = playerDto.CombatPower,
                CombatScore = playerDto.CombatScore,
                LastSeenAt = dto.Timestamp
            };
            db.Characters.Add(character);
            await db.SaveChangesAsync(ct);
        }

        var newRecord = new Models.PlayerRecord
        {
            CombatSessionId = existing.Id,
            CharacterId = character.Id,
            TotalDamage = playerDto.TotalDamage,
            Dps = playerDto.Dps,
            WallDps = playerDto.WallDps,
            DamagePercent = playerDto.DamagePercent,
            CritRate = playerDto.CritRate,
            HealTotal = playerDto.HealTotal,
            IsUploader = playerDto.IsUploader,
            CombatPower = playerDto.CombatPower,
            CombatScore = playerDto.CombatScore
        };
        db.PlayerRecords.Add(newRecord);
        await db.SaveChangesAsync(ct);

        // 스킬/버프 데이터도 함께 추가
        if (playerDto.TopSkills is not null)
        {
            foreach (var skill in playerDto.TopSkills)
            {
                db.SkillRecords.Add(new Models.SkillRecord
                {
                    PlayerRecordId = newRecord.Id,
                    SkillName = skill.SkillName,
                    SkillIconUrl = skill.SkillIconUrl,
                    SkillType = skill.SkillType,
                    Specs = skill.Specs,
                    TotalDamage = skill.TotalDamage,
                    Percent = skill.Percent,
                    Dps = skill.Dps,
                    HitCount = skill.HitCount,
                    CritCount = skill.CritCount,
                    BackCount = skill.BackCount,
                    HardHitCount = skill.HardHitCount,
                    PerfectCount = skill.PerfectCount,
                    MultiHitCount = skill.MultiHitCount,
                    BlockCount = skill.BlockCount,
                    EvadeCount = skill.EvadeCount,
                    MinDamage = skill.MinDamage,
                    MaxDamage = skill.MaxDamage,
                    AvgDamage = skill.AvgDamage
                });
            }
        }

        if (playerDto.BuffUptime is not null)
        {
            foreach (var buff in playerDto.BuffUptime)
            {
                db.BuffRecords.Add(new Models.BuffRecord
                {
                    PlayerRecordId = newRecord.Id,
                    BuffId = buff.BuffId,
                    Name = buff.Name,
                    IconUrl = buff.IconUrl,
                    UptimeSeconds = buff.UptimeSeconds,
                    UptimePercent = buff.UptimePercent
                });
            }
        }
    }

    // 규칙 4: Timeline — 선착순 유지 (기존에 Timeline이 없는 경우에만 추가)
    bool hasExistingTimeline = await db.TimelineEntries
        .AnyAsync(t => t.CombatSessionId == existing.Id, ct);

    if (!hasExistingTimeline && dto.Timeline is not null)
    {
        foreach (var entry in dto.Timeline)
        {
            db.TimelineEntries.Add(new Models.TimelineEntry
            {
                CombatSessionId = existing.Id,
                Second = entry.Second,
                PlayersJson = entry.PlayersJson
            });
        }
    }

    await db.SaveChangesAsync(ct);
}
```

**확인:** `dotnet build` 성공.

---

### Task 3: 테스트 프로젝트 생성 + 통합/단위 테스트 작성 [Should Have]

**파일:**
- 생성: `tests/Aion2Info.Tests/Aion2Info.Tests.csproj`
- 생성: `tests/Aion2Info.Tests/RecordsApiIntegrationTests.cs`
- 생성: `tests/Aion2Info.Tests/CombatMergeServiceTests.cs`
- 생성: `tests/Aion2Info.Tests/Helpers/TestDbHelper.cs`
- 수정: `Aion2Info.sln` (프로젝트 참조 추가)

**예상 소요:** 3~4시간

#### Step 1: 테스트 프로젝트 생성 및 솔루션 등록

```bash
cd D:/99.실험실/Aion2InfoWeb
dotnet new xunit -n Aion2Info.Tests -o tests/Aion2Info.Tests
dotnet sln add tests/Aion2Info.Tests/Aion2Info.Tests.csproj
dotnet add tests/Aion2Info.Tests/Aion2Info.Tests.csproj reference src/Aion2Info.Web/Aion2Info.Web.csproj
```

NuGet 패키지 추가:

```bash
cd tests/Aion2Info.Tests
dotnet add package Microsoft.AspNetCore.Mvc.Testing
dotnet add package Microsoft.EntityFrameworkCore.InMemory
```

**확인:** `dotnet build` 성공.

#### Step 2: TestDbHelper 생성 — 인메모리 SQLite DbContext 팩토리

`tests/Aion2Info.Tests/Helpers/TestDbHelper.cs`를 생성한다.

```csharp
using Aion2Info.Web.Data;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Aion2Info.Tests.Helpers;

/// <summary>테스트용 인메모리 SQLite DbContext 생성 헬퍼</summary>
public static class TestDbHelper
{
    /// <summary>
    /// 테스트별로 격리된 인메모리 SQLite DB를 생성하고 마이그레이션을 적용한다.
    /// SqliteConnection을 함께 반환하므로 테스트 종료 시 Dispose해야 한다.
    /// </summary>
    public static (AppDbContext db, SqliteConnection connection) CreateInMemoryDb()
    {
        var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;

        var db = new AppDbContext(options);
        db.Database.EnsureCreated();
        return (db, connection);
    }
}
```

#### Step 3: CombatMergeService 단위 테스트 작성

`tests/Aion2Info.Tests/CombatMergeServiceTests.cs`를 생성한다.

테스트 시나리오:
1. 신규 전투 — 후보 없음 → `IsMerged: false`, `IsDuplicate: false`
2. 병합 — 타임스탬프 ±30초 + 동일 타겟 + 파티원 겹침 → `IsMerged: true`
3. 타임스탬프 31초 차이 → 신규 전투 (병합 안 됨)
4. 파티원 겹침 없음 → 신규 전투 (병합 안 됨)
5. 같은 업로더 재업로드 → `IsDuplicate: true`

```csharp
using Aion2Info.Tests.Helpers;
using Aion2Info.Web.Dtos;
using Aion2Info.Web.Models;
using Aion2Info.Web.Services;

namespace Aion2Info.Tests;

public class CombatMergeServiceTests : IDisposable
{
    private readonly Aion2Info.Web.Data.AppDbContext _db;
    private readonly Microsoft.Data.Sqlite.SqliteConnection _connection;
    private readonly CombatMergeService _service;

    public CombatMergeServiceTests()
    {
        (_db, _connection) = TestDbHelper.CreateInMemoryDb();
        _service = new CombatMergeService();
    }

    public void Dispose()
    {
        _db.Dispose();
        _connection.Dispose();
    }

    private static CombatRecordUploadDto CreateDto(
        DateTime timestamp,
        string target = "카타람 군주",
        string uploaderName = "플레이어A",
        int uploaderId = 2001,
        bool isUploader = true)
    {
        return new CombatRecordUploadDto
        {
            Id = Guid.NewGuid().ToString(),
            Timestamp = timestamp,
            ElapsedSeconds = 183.5,
            TotalPartyDamage = 2_400_000_000L,
            Target = target,
            TargetMaxHp = 3_200_000_000L,
            DungeonId = 310011,
            DungeonName = "카타람 요새",
            Players = new List<PlayerUploadDto>
            {
                new()
                {
                    EntityId = 1,
                    Name = uploaderName,
                    ServerId = uploaderId,
                    ServerName = "이스라펠",
                    JobCode = 0,
                    JobName = "검성",
                    CombatPower = 45000,
                    CombatScore = 87500,
                    TotalDamage = 450_000_000L,
                    Dps = 3_650_000L,
                    WallDps = 3_580_000L,
                    DamagePercent = 30.0,
                    CritRate = 35.5,
                    IsUploader = isUploader
                }
            }
        };
    }

    [Fact]
    public async Task ProcessUploadAsync_NoExistingSession_ReturnsNewSession()
    {
        // Arrange
        var dto = CreateDto(DateTime.UtcNow);

        // Act
        var result = await _service.ProcessUploadAsync(dto, _db, CancellationToken.None);

        // Assert
        Assert.False(result.IsMerged);
        Assert.False(result.IsDuplicate);
        Assert.Equal(0, result.SessionId);
    }

    [Fact]
    public async Task ProcessUploadAsync_SameTargetWithin30Seconds_WithOverlappingPlayer_ReturnsMerged()
    {
        // Arrange — 기존 세션 DB에 직접 삽입
        var baseTime = new DateTime(2026, 4, 10, 12, 0, 0, DateTimeKind.Utc);
        var existingCharacter = new Character
        {
            Name = "플레이어A", ServerId = 2001, ServerName = "이스라펠",
            JobCode = 0, JobName = "검성", CombatPower = 45000, CombatScore = 87500,
            LastSeenAt = baseTime
        };
        _db.Characters.Add(existingCharacter);
        await _db.SaveChangesAsync();

        var existingSession = new CombatSession
        {
            ClientId = "existing-id",
            Timestamp = baseTime,
            ElapsedSeconds = 183.5,
            TotalPartyDamage = 2_000_000_000L,
            Target = "카타람 군주",
            TargetMaxHp = 3_200_000_000L,
            DungeonId = 310011,
            DungeonName = "카타람 요새",
            CreatedAt = DateTime.UtcNow
        };
        _db.CombatSessions.Add(existingSession);
        await _db.SaveChangesAsync();

        _db.PlayerRecords.Add(new PlayerRecord
        {
            CombatSessionId = existingSession.Id,
            CharacterId = existingCharacter.Id,
            TotalDamage = 450_000_000L, Dps = 3_650_000L, WallDps = 3_580_000L,
            DamagePercent = 30.0, CritRate = 35.5, IsUploader = true,
            CombatPower = 45000, CombatScore = 87500
        });
        await _db.SaveChangesAsync();

        // 신규 업로드: baseTime +15초, 같은 타겟, 플레이어A 겹침
        var dto = CreateDto(baseTime.AddSeconds(15), uploaderName: "플레이어B", uploaderId: 2001);
        // 플레이어B는 기존에 없으므로 병합 대상. 그러나 플레이어A(겹침)가 있어야 병합됨
        dto.Players.Add(new PlayerUploadDto
        {
            EntityId = 2, Name = "플레이어A", ServerId = 2001,
            ServerName = "이스라펠", JobCode = 0, JobName = "검성",
            CombatPower = 45000, CombatScore = 87500,
            TotalDamage = 450_000_000L, Dps = 3_650_000L, WallDps = 3_580_000L,
            DamagePercent = 30.0, CritRate = 35.5, IsUploader = false
        });

        // Act
        var result = await _service.ProcessUploadAsync(dto, _db, CancellationToken.None);

        // Assert
        Assert.True(result.IsMerged);
        Assert.False(result.IsDuplicate);
        Assert.Equal(existingSession.Id, result.SessionId);
    }

    [Fact]
    public async Task ProcessUploadAsync_TimestampDiff31Seconds_ReturnsNewSession()
    {
        // Arrange
        var baseTime = new DateTime(2026, 4, 10, 12, 0, 0, DateTimeKind.Utc);
        var existingCharacter = new Character
        {
            Name = "플레이어A", ServerId = 2001, ServerName = "이스라펠",
            JobCode = 0, JobName = "검성", CombatPower = 45000, CombatScore = 87500,
            LastSeenAt = baseTime
        };
        _db.Characters.Add(existingCharacter);
        var existingSession = new CombatSession
        {
            ClientId = "existing-id", Timestamp = baseTime, ElapsedSeconds = 183.5,
            TotalPartyDamage = 2_000_000_000L, Target = "카타람 군주",
            TargetMaxHp = 3_200_000_000L, CreatedAt = DateTime.UtcNow
        };
        _db.CombatSessions.Add(existingSession);
        await _db.SaveChangesAsync();
        _db.PlayerRecords.Add(new PlayerRecord
        {
            CombatSessionId = existingSession.Id, CharacterId = existingCharacter.Id,
            Dps = 0, WallDps = 0, IsUploader = true, CombatPower = 45000, CombatScore = 87500
        });
        await _db.SaveChangesAsync();

        // 31초 차이 — 병합 범위 밖
        var dto = CreateDto(baseTime.AddSeconds(31));

        // Act
        var result = await _service.ProcessUploadAsync(dto, _db, CancellationToken.None);

        // Assert
        Assert.False(result.IsMerged);
        Assert.False(result.IsDuplicate);
    }

    [Fact]
    public async Task ProcessUploadAsync_NoPartyOverlap_ReturnsNewSession()
    {
        // Arrange
        var baseTime = new DateTime(2026, 4, 10, 12, 0, 0, DateTimeKind.Utc);
        var existingCharacter = new Character
        {
            Name = "플레이어A", ServerId = 2001, ServerName = "이스라펠",
            JobCode = 0, JobName = "검성", CombatPower = 45000, CombatScore = 87500,
            LastSeenAt = baseTime
        };
        _db.Characters.Add(existingCharacter);
        var existingSession = new CombatSession
        {
            ClientId = "existing-id", Timestamp = baseTime, ElapsedSeconds = 183.5,
            TotalPartyDamage = 2_000_000_000L, Target = "카타람 군주",
            TargetMaxHp = 3_200_000_000L, CreatedAt = DateTime.UtcNow
        };
        _db.CombatSessions.Add(existingSession);
        await _db.SaveChangesAsync();
        _db.PlayerRecords.Add(new PlayerRecord
        {
            CombatSessionId = existingSession.Id, CharacterId = existingCharacter.Id,
            Dps = 0, WallDps = 0, IsUploader = true, CombatPower = 45000, CombatScore = 87500
        });
        await _db.SaveChangesAsync();

        // 완전히 다른 플레이어 — 겹침 없음
        var dto = CreateDto(baseTime.AddSeconds(5), uploaderName: "완전다른플레이어", uploaderId = 9999);

        // Act
        var result = await _service.ProcessUploadAsync(dto, _db, CancellationToken.None);

        // Assert
        Assert.False(result.IsMerged);
        Assert.False(result.IsDuplicate);
    }

    [Fact]
    public async Task ProcessUploadAsync_SameUploaderReupload_ReturnsDuplicate()
    {
        // Arrange
        var baseTime = new DateTime(2026, 4, 10, 12, 0, 0, DateTimeKind.Utc);
        var existingCharacter = new Character
        {
            Name = "플레이어A", ServerId = 2001, ServerName = "이스라펠",
            JobCode = 0, JobName = "검성", CombatPower = 45000, CombatScore = 87500,
            LastSeenAt = baseTime
        };
        _db.Characters.Add(existingCharacter);
        var existingSession = new CombatSession
        {
            ClientId = "existing-id", Timestamp = baseTime, ElapsedSeconds = 183.5,
            TotalPartyDamage = 2_000_000_000L, Target = "카타람 군주",
            TargetMaxHp = 3_200_000_000L, CreatedAt = DateTime.UtcNow
        };
        _db.CombatSessions.Add(existingSession);
        await _db.SaveChangesAsync();
        _db.PlayerRecords.Add(new PlayerRecord
        {
            CombatSessionId = existingSession.Id, CharacterId = existingCharacter.Id,
            Dps = 0, WallDps = 0,
            IsUploader = true,  // 업로더로 표시된 기존 레코드
            CombatPower = 45000, CombatScore = 87500
        });
        await _db.SaveChangesAsync();

        // 같은 업로더(플레이어A, 2001)가 재업로드
        var dto = CreateDto(baseTime.AddSeconds(5), uploaderName: "플레이어A", uploaderId: 2001, isUploader: true);

        // Act
        var result = await _service.ProcessUploadAsync(dto, _db, CancellationToken.None);

        // Assert
        Assert.True(result.IsDuplicate);
        Assert.False(result.IsMerged);
    }
}
```

#### Step 4: 통합 테스트 작성

`tests/Aion2Info.Tests/RecordsApiIntegrationTests.cs`를 생성한다.

`Microsoft.AspNetCore.Mvc.Testing`의 `WebApplicationFactory`를 사용하여 실제 HTTP 파이프라인을 테스트한다. 테스트용 DB는 인메모리 SQLite로 교체한다.

```csharp
using System.Net;
using System.Net.Http.Json;
using Aion2Info.Web.Data;
using Aion2Info.Web.Dtos;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Aion2Info.Tests;

public class RecordsApiIntegrationTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public RecordsApiIntegrationTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                // 기존 AppDbContext 등록을 제거하고 인메모리 SQLite로 교체
                var descriptor = services.SingleOrDefault(
                    d => d.ServiceType == typeof(DbContextOptions<AppDbContext>));
                if (descriptor is not null) services.Remove(descriptor);

                services.AddDbContext<AppDbContext>(options =>
                    options.UseSqlite($"DataSource=:memory:;Cache=Shared;Mode=Memory"));
            });
        });
    }

    private HttpClient CreateClientWithFreshDb()
    {
        // 각 테스트마다 새 팩토리 인스턴스 사용
        var factory = _factory.WithWebHostBuilder(builder =>
        {
            var dbName = $"test_{Guid.NewGuid():N}";
            builder.ConfigureServices(services =>
            {
                var descriptor = services.SingleOrDefault(
                    d => d.ServiceType == typeof(DbContextOptions<AppDbContext>));
                if (descriptor is not null) services.Remove(descriptor);

                services.AddDbContext<AppDbContext>(options =>
                    options.UseSqlite($"DataSource={dbName};Mode=Memory;Cache=Shared"));
            });
        });

        var client = factory.CreateClient();

        // EnsureCreated로 스키마 초기화
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Database.EnsureCreated();

        return client;
    }

    private static CombatRecordUploadDto CreateValidDto(
        string? id = null,
        DateTime? timestamp = null,
        string target = "카타람 군주",
        string uploaderName = "플레이어A",
        int serverId = 2001,
        bool isUploader = true)
    {
        return new CombatRecordUploadDto
        {
            Id = id ?? Guid.NewGuid().ToString(),
            Timestamp = timestamp ?? DateTime.UtcNow,
            ElapsedSeconds = 183.5,
            TotalPartyDamage = 2_400_000_000L,
            Target = target,
            TargetMaxHp = 3_200_000_000L,
            DungeonId = 310011,
            DungeonName = "카타람 요새",
            Players = new List<PlayerUploadDto>
            {
                new()
                {
                    EntityId = 1, Name = uploaderName, ServerId = serverId,
                    ServerName = "이스라펠", JobCode = 0, JobName = "검성",
                    CombatPower = 45000, CombatScore = 87500,
                    TotalDamage = 450_000_000L, Dps = 3_650_000L, WallDps = 3_580_000L,
                    DamagePercent = 30.0, CritRate = 35.5, IsUploader = isUploader
                }
            }
        };
    }

    [Fact]
    public async Task POST_ApiRecords_ValidPayload_Returns200WithSessionId()
    {
        var client = CreateClientWithFreshDb();
        var dto = CreateValidDto();

        var response = await client.PostAsJsonAsync("/api/records", dto);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<CombatRecordResponseDto>();
        Assert.NotNull(result);
        Assert.True(result!.SessionId > 0);
        Assert.False(result.Merged);
    }

    [Fact]
    public async Task POST_ApiRecords_MissingTarget_Returns400()
    {
        var client = CreateClientWithFreshDb();
        var dto = CreateValidDto();
        dto.Target = ""; // 필수 필드 비움

        var response = await client.PostAsJsonAsync("/api/records", dto);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task POST_ApiRecords_SecondUploadSameUploader_Returns409()
    {
        var client = CreateClientWithFreshDb();
        var baseTime = new DateTime(2026, 4, 10, 12, 0, 0, DateTimeKind.Utc);

        // 첫 번째 업로드
        var dto1 = CreateValidDto(timestamp: baseTime);
        var r1 = await client.PostAsJsonAsync("/api/records", dto1);
        Assert.Equal(HttpStatusCode.OK, r1.StatusCode);

        // 같은 업로더 재업로드 (15초 후, 동일 타겟, 파티원 겹침)
        var dto2 = CreateValidDto(timestamp: baseTime.AddSeconds(15));
        var r2 = await client.PostAsJsonAsync("/api/records", dto2);

        Assert.Equal(HttpStatusCode.Conflict, r2.StatusCode);
    }
}
```

**참고:** `Program` 클래스를 테스트에서 참조하려면 `src/Aion2Info.Web/Program.cs` 맨 끝에 `public partial class Program { }` 을 추가해야 한다.

#### Step 5: 테스트 전체 실행 확인

```bash
cd D:/99.실험실/Aion2InfoWeb
dotnet test tests/Aion2Info.Tests/Aion2Info.Tests.csproj -v normal
```

예상 출력:
```
Test run for Aion2Info.Tests.dll
...
Passed!  - Failed: 0, Passed: N, Skipped: 0
```

---

## 리스크 및 대응 방안

| 리스크 | 가능성 | 대응 방안 |
|--------|--------|-----------|
| EF Core Include + 병합 판별 시 N+1 쿼리 | 중간 | `ThenInclude(pr => pr.Character)` 미리 로드하여 방지 |
| 동시 다발 업로드 시 같은 세션이 중복 생성 | 낮음 | SQLite WAL 모드는 단일 write lock이므로 실제 경쟁 조건 발생 가능성 낮음. 추후 트랜잭션 격리로 보완 |
| `WebApplicationFactory` 인메모리 DB 격리 실패 | 낮음 | 각 테스트마다 유니크한 DB 이름(`Guid`) 사용 |
| `Program` 클래스 접근성 문제 (통합 테스트) | 중간 | `public partial class Program { }` 추가로 해결 |
| EF Core SQLite — `EnsureCreated` vs `Migrate` 테스트 충돌 | 낮음 | 테스트 DB는 `EnsureCreated`, 운영 DB는 `Migrate()` 분리 |

---

## 완료 기준 (Definition of Done)

- ⬜ `dotnet build` 성공, 컴파일 에러 없음
- ⬜ `dotnet ef database update` 로 SQLite DB 생성 가능 (신규 환경 기준)
- ⬜ `POST /api/records` 에 PRD 5.1절 형식의 JSON 전송 시 200 OK 응답
- ⬜ 응답 본문: `{ "sessionId": N, "merged": false }`
- ⬜ 동일 전투 조건 충족하는 2번째 업로드 시 `merged: true` 응답
- ⬜ 같은 업로더 재업로드 시 `409 Conflict` 응답
- ⬜ 필수 필드 누락 시 `400 Bad Request` 응답
- ⬜ `dotnet test` — 단위 테스트 전체 통과 (0 failed)
- ⬜ DB에 CombatSession, PlayerRecord, Character 레코드 정상 저장 확인

---

## 예상 산출물

| 파일 | 설명 |
|------|------|
| `src/Aion2Info.Web/Endpoints/RecordsEndpoints.cs` | POST /api/records 엔드포인트 |
| `src/Aion2Info.Web/Services/CombatMergeService.cs` | 병합 판별 + 처리 서비스 |
| `src/Aion2Info.Web/Services/MergeResult.cs` | 병합 결과 레코드 |
| `src/Aion2Info.Web/Program.cs` | CombatMergeService DI 등록 + 엔드포인트 매핑 추가 |
| `tests/Aion2Info.Tests/Aion2Info.Tests.csproj` | xUnit 테스트 프로젝트 |
| `tests/Aion2Info.Tests/Helpers/TestDbHelper.cs` | 인메모리 SQLite 팩토리 |
| `tests/Aion2Info.Tests/CombatMergeServiceTests.cs` | 병합 로직 단위 테스트 5종 |
| `tests/Aion2Info.Tests/RecordsApiIntegrationTests.cs` | 업로드 API 통합 테스트 3종 |

---

## API 검증 (수동)

서버 실행 후 아래 curl 명령으로 직접 검증한다.

```bash
# 서버 실행
cd D:/99.실험실/Aion2InfoWeb/src/Aion2Info.Web
dotnet run

# 신규 업로드 테스트
curl -X POST http://localhost:5000/api/records \
  -H "Content-Type: application/json" \
  -d '{
    "id": "test-001",
    "timestamp": "2026-04-10T12:00:00Z",
    "elapsedSeconds": 183.5,
    "totalPartyDamage": 2400000000,
    "target": "카타람 군주",
    "targetMaxHp": 3200000000,
    "dungeonId": 310011,
    "dungeonName": "카타람 요새",
    "players": [{
      "entityId": 1,
      "name": "플레이어A",
      "jobCode": 0,
      "serverId": 2001,
      "serverName": "이스라펠",
      "jobName": "검성",
      "combatScore": 87500,
      "combatPower": 45000,
      "totalDamage": 450000000,
      "dps": 3650000,
      "wallDps": 3580000,
      "damagePercent": 30.0,
      "critRate": 35.5,
      "healTotal": 0,
      "isUploader": true
    }]
  }'
# 예상 응답: {"sessionId":1,"merged":false}

# 병합 테스트 (15초 후, 다른 플레이어이지만 플레이어A 포함)
# 중복 테스트 (같은 업로더 재전송)
```

---

## 검증 결과

- [검증 보고서 (dotnet test 결과 + 코드 리뷰)](sprint2/verification-report.md)
