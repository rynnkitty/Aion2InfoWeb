# Sprint 1: 프로젝트 구조 + 데이터 모델

> **For Claude:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task.

**Goal:** ASP.NET Core 솔루션 골격을 세우고, EF Core 엔티티 모델 7개 테이블과 DTO를 정의하여 데이터 계층의 기반을 완성한다.

**Architecture:** ASP.NET Core 8.0 Minimal API + Razor Pages 프로젝트에 EF Core SQLite를 연결한다. 코드 퍼스트 방식으로 엔티티를 정의하고, Fluent API로 인덱스/관계/유니크 제약을 설정한 뒤 초기 마이그레이션을 생성한다.

**Tech Stack:** .NET 8.0, ASP.NET Core, Entity Framework Core, SQLite, xUnit

---

## 스프린트 메타 정보

| 항목 | 내용 |
|------|------|
| 스프린트 번호 | Sprint 1 |
| 기간 | 2026-04-01 ~ 2026-04-07 (1주) |
| Phase | Phase 1: 프로젝트 기반 + 데이터 수집 API |
| 우선순위 | Must Have (전체) |
| 브랜치 | `sprint1` |

## 스프린트 목표

1. `Aion2Info.sln` 솔루션과 `src/Aion2Info.Web` 프로젝트 생성 및 PRD 디렉토리 구조 반영
2. EF Core 엔티티 모델 7개 테이블 정의 + AppDbContext + Fluent API 인덱스/관계 설정
3. 초기 마이그레이션 생성 및 SQLite DB 생성 확인
4. DTO 클래스 정의 (업로드 요청/응답) + 검증 어트리뷰트 적용
5. `Program.cs` 기본 설정 (Kestrel, SQLite, WAL 모드)

## 포함/제외 범위

**포함:**
- 솔루션/프로젝트 스캐폴딩
- 7개 엔티티 모델 클래스
- AppDbContext + Fluent API 설정
- 초기 EF Core 마이그레이션
- DTO 클래스 (업로드 요청/응답)
- Program.cs 기본 설정

**제외:**
- API 엔드포인트 구현 (Sprint 2)
- 전투 기록 병합 로직 (Sprint 2)
- 단위 테스트 (Sprint 2)
- 프론트엔드 페이지 (Phase 2)

---

## Task 1: 솔루션 및 프로젝트 생성

**예상 소요:** 15분

**Files:**
- Create: `Aion2Info.sln`
- Create: `src/Aion2Info.Web/Aion2Info.Web.csproj`

**Step 1: 솔루션 생성**

```bash
cd D:/99.실험실/Aion2InfoWeb
dotnet new sln -n Aion2Info
```

Expected: `Aion2Info.sln` 파일 생성

**Step 2: 웹 프로젝트 생성**

```bash
mkdir -p src/Aion2Info.Web
cd src/Aion2Info.Web
dotnet new web
```

Expected: `src/Aion2Info.Web/` 하위에 `Aion2Info.Web.csproj`, `Program.cs` 등 생성

**Step 3: 솔루션에 프로젝트 추가**

```bash
cd D:/99.실험실/Aion2InfoWeb
dotnet sln Aion2Info.sln add src/Aion2Info.Web/Aion2Info.Web.csproj
```

Expected: 솔루션에 프로젝트 참조 등록

**Step 4: NuGet 패키지 추가**

```bash
cd src/Aion2Info.Web
dotnet add package Microsoft.EntityFrameworkCore.Sqlite
dotnet add package Microsoft.EntityFrameworkCore.Design
```

Expected: `.csproj`에 PackageReference 2개 추가

**Step 5: 커밋**

```bash
git add Aion2Info.sln src/Aion2Info.Web/
git commit -m "feat: 솔루션 및 웹 프로젝트 스캐폴딩"
```

---

## Task 2: PRD 디렉토리 구조 반영

**예상 소요:** 5분

**Files:**
- Create: `src/Aion2Info.Web/Models/` (빈 디렉토리 → .gitkeep)
- Create: `src/Aion2Info.Web/Dtos/`
- Create: `src/Aion2Info.Web/Services/`
- Create: `src/Aion2Info.Web/Endpoints/`
- Create: `src/Aion2Info.Web/Pages/`
- Create: `src/Aion2Info.Web/Data/`
- Create: `src/Aion2Info.Web/wwwroot/css/`
- Create: `src/Aion2Info.Web/wwwroot/js/`
- Create: `src/Aion2Info.Web/wwwroot/images/`

**Step 1: 디렉토리 생성**

```bash
cd D:/99.실험실/Aion2InfoWeb/src/Aion2Info.Web
mkdir -p Models Dtos Services Endpoints Pages Data wwwroot/css wwwroot/js wwwroot/images
```

**Step 2: .gitkeep 파일 생성 (빈 디렉토리 추적)**

```bash
for dir in Models Dtos Services Endpoints Pages Data wwwroot/css wwwroot/js wwwroot/images; do
  touch "$dir/.gitkeep"
done
```

**Step 3: 커밋**

```bash
git add .
git commit -m "chore: PRD 2.1절 디렉토리 구조 반영"
```

---

## Task 3: EF Core 엔티티 모델 — CombatSession

**예상 소요:** 10분

**Files:**
- Create: `src/Aion2Info.Web/Models/CombatSession.cs`

**Step 1: CombatSession 엔티티 작성**

PRD 4.2절 기준. 네비게이션 프로퍼티 포함.

```csharp
namespace Aion2Info.Web.Models;

/// <summary>전투 세션 — 한 번의 전투를 대표하는 최상위 엔티티</summary>
public class CombatSession
{
    public int Id { get; set; }

    /// <summary>클라이언트가 생성한 원본 세션 ID</summary>
    public string ClientId { get; set; } = string.Empty;

    /// <summary>전투 시작 시각 (UTC, ISO 8601)</summary>
    public DateTime Timestamp { get; set; }

    /// <summary>전투 지속 시간 (초)</summary>
    public double ElapsedSeconds { get; set; }

    /// <summary>파티 전체 누적 피해량</summary>
    public long TotalPartyDamage { get; set; }

    /// <summary>공격 대상(보스) 이름</summary>
    public string Target { get; set; } = string.Empty;

    /// <summary>보스 최대 HP</summary>
    public long TargetMaxHp { get; set; }

    /// <summary>던전 ID (nullable)</summary>
    public int? DungeonId { get; set; }

    /// <summary>던전 이름 (nullable)</summary>
    public string? DungeonName { get; set; }

    /// <summary>서버 수신 시각</summary>
    public DateTime CreatedAt { get; set; }

    // 네비게이션 프로퍼티
    public ICollection<PlayerRecord> PlayerRecords { get; set; } = new List<PlayerRecord>();
    public ICollection<TimelineEntry> TimelineEntries { get; set; } = new List<TimelineEntry>();
    public ICollection<BossDebuffRecord> BossDebuffRecords { get; set; } = new List<BossDebuffRecord>();
}
```

**Step 2: 커밋**

```bash
git add src/Aion2Info.Web/Models/CombatSession.cs
git commit -m "feat: CombatSession 엔티티 모델 정의"
```

---

## Task 4: EF Core 엔티티 모델 — Character

**예상 소요:** 5분

**Files:**
- Create: `src/Aion2Info.Web/Models/Character.cs`

**Step 1: Character 엔티티 작성**

PRD 4.3절 기준. 유니크 제약 `(Name, ServerId)`는 Fluent API에서 설정.

```csharp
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
```

**Step 2: 커밋**

```bash
git add src/Aion2Info.Web/Models/Character.cs
git commit -m "feat: Character 엔티티 모델 정의"
```

---

## Task 5: EF Core 엔티티 모델 — PlayerRecord

**예상 소요:** 10분

**Files:**
- Create: `src/Aion2Info.Web/Models/PlayerRecord.cs`

**Step 1: PlayerRecord 엔티티 작성**

PRD 4.4절 기준. CombatSession, Character 외래키 포함.

```csharp
namespace Aion2Info.Web.Models;

/// <summary>플레이어별 전투 기록</summary>
public class PlayerRecord
{
    public int Id { get; set; }

    // 외래키
    public int CombatSessionId { get; set; }
    public CombatSession CombatSession { get; set; } = null!;

    public int CharacterId { get; set; }
    public Character Character { get; set; } = null!;

    /// <summary>총 피해량</summary>
    public long TotalDamage { get; set; }

    /// <summary>게임 시간 기준 DPS</summary>
    public long Dps { get; set; }

    /// <summary>실제 시간 기준 DPS</summary>
    public long WallDps { get; set; }

    /// <summary>파티 기여율 (%)</summary>
    public double DamagePercent { get; set; }

    /// <summary>치명타율 (%)</summary>
    public double CritRate { get; set; }

    /// <summary>총 힐량</summary>
    public long HealTotal { get; set; }

    /// <summary>업로더 여부</summary>
    public bool IsUploader { get; set; }

    /// <summary>전투 시점 전투력</summary>
    public int CombatPower { get; set; }

    /// <summary>전투 시점 전투력 점수</summary>
    public int CombatScore { get; set; }

    // 네비게이션 프로퍼티
    public ICollection<SkillRecord> SkillRecords { get; set; } = new List<SkillRecord>();
    public ICollection<BuffRecord> BuffRecords { get; set; } = new List<BuffRecord>();
}
```

**Step 2: 커밋**

```bash
git add src/Aion2Info.Web/Models/PlayerRecord.cs
git commit -m "feat: PlayerRecord 엔티티 모델 정의"
```

---

## Task 6: EF Core 엔티티 모델 — SkillRecord

**예상 소요:** 10분

**Files:**
- Create: `src/Aion2Info.Web/Models/SkillRecord.cs`

**Step 1: SkillRecord 엔티티 작성**

PRD 4.5절 기준. PlayerRecord 외래키 포함.

```csharp
namespace Aion2Info.Web.Models;

/// <summary>스킬별 통계</summary>
public class SkillRecord
{
    public int Id { get; set; }

    // 외래키
    public int PlayerRecordId { get; set; }
    public PlayerRecord PlayerRecord { get; set; } = null!;

    /// <summary>스킬명</summary>
    public string SkillName { get; set; } = string.Empty;

    /// <summary>아이콘 URL</summary>
    public string SkillIconUrl { get; set; } = string.Empty;

    /// <summary>스킬 타입: DMG / HEAL / CC (nullable)</summary>
    public string? SkillType { get; set; }

    /// <summary>특화 코드 JSON 배열 (nullable)</summary>
    public string? Specs { get; set; }

    /// <summary>스킬 총 피해량</summary>
    public long TotalDamage { get; set; }

    /// <summary>캐릭터 총 피해 대비 기여율 (%)</summary>
    public double Percent { get; set; }

    /// <summary>스킬 DPS</summary>
    public long Dps { get; set; }

    /// <summary>총 적중</summary>
    public int HitCount { get; set; }

    /// <summary>치명타</summary>
    public int CritCount { get; set; }

    /// <summary>백어택</summary>
    public int BackCount { get; set; }

    /// <summary>강타</summary>
    public int HardHitCount { get; set; }

    /// <summary>퍼펙트 히트</summary>
    public int PerfectCount { get; set; }

    /// <summary>멀티히트</summary>
    public int MultiHitCount { get; set; }

    /// <summary>차단</summary>
    public int BlockCount { get; set; }

    /// <summary>회피</summary>
    public int EvadeCount { get; set; }

    /// <summary>최소 피해</summary>
    public long MinDamage { get; set; }

    /// <summary>최대 피해</summary>
    public long MaxDamage { get; set; }

    /// <summary>평균 피해</summary>
    public long AvgDamage { get; set; }
}
```

**Step 2: 커밋**

```bash
git add src/Aion2Info.Web/Models/SkillRecord.cs
git commit -m "feat: SkillRecord 엔티티 모델 정의"
```

---

## Task 7: EF Core 엔티티 모델 — BuffRecord, BossDebuffRecord, TimelineEntry

**예상 소요:** 15분

**Files:**
- Create: `src/Aion2Info.Web/Models/BuffRecord.cs`
- Create: `src/Aion2Info.Web/Models/BossDebuffRecord.cs`
- Create: `src/Aion2Info.Web/Models/TimelineEntry.cs`

**Step 1: BuffRecord 엔티티 작성** (PRD 4.6절)

```csharp
namespace Aion2Info.Web.Models;

/// <summary>버프 업타임</summary>
public class BuffRecord
{
    public int Id { get; set; }

    // 외래키
    public int PlayerRecordId { get; set; }
    public PlayerRecord PlayerRecord { get; set; } = null!;

    /// <summary>버프 코드</summary>
    public int BuffId { get; set; }

    /// <summary>버프명</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>아이콘 URL</summary>
    public string IconUrl { get; set; } = string.Empty;

    /// <summary>지속 시간 (초)</summary>
    public double UptimeSeconds { get; set; }

    /// <summary>업타임 비율 (%)</summary>
    public double UptimePercent { get; set; }
}
```

**Step 2: BossDebuffRecord 엔티티 작성** (PRD 4.7절)

```csharp
namespace Aion2Info.Web.Models;

/// <summary>보스 디버프</summary>
public class BossDebuffRecord
{
    public int Id { get; set; }

    // 외래키
    public int CombatSessionId { get; set; }
    public CombatSession CombatSession { get; set; } = null!;

    /// <summary>디버프 코드</summary>
    public int BuffId { get; set; }

    /// <summary>디버프명</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>아이콘 URL</summary>
    public string IconUrl { get; set; } = string.Empty;

    /// <summary>지속 시간 (초)</summary>
    public double UptimeSeconds { get; set; }

    /// <summary>업타임 비율 (%)</summary>
    public double UptimePercent { get; set; }

    /// <summary>시전자 이름 (nullable)</summary>
    public string? CasterName { get; set; }
}
```

**Step 3: TimelineEntry 엔티티 작성** (PRD 4.8절)

```csharp
namespace Aion2Info.Web.Models;

/// <summary>초별 DPS 타임라인</summary>
public class TimelineEntry
{
    public int Id { get; set; }

    // 외래키
    public int CombatSessionId { get; set; }
    public CombatSession CombatSession { get; set; } = null!;

    /// <summary>전투 시작으로부터 N번째 초</summary>
    public int Second { get; set; }

    /// <summary>해당 초의 플레이어별 피해 JSON</summary>
    public string PlayersJson { get; set; } = "[]";
}
```

**Step 4: 커밋**

```bash
git add src/Aion2Info.Web/Models/BuffRecord.cs src/Aion2Info.Web/Models/BossDebuffRecord.cs src/Aion2Info.Web/Models/TimelineEntry.cs
git commit -m "feat: BuffRecord, BossDebuffRecord, TimelineEntry 엔티티 모델 정의"
```

---

## Task 8: AppDbContext + Fluent API 설정

**예상 소요:** 20분

**Files:**
- Create: `src/Aion2Info.Web/Data/AppDbContext.cs`

**Step 1: AppDbContext 작성**

Fluent API로 인덱스, 유니크 제약, 관계를 설정한다.

```csharp
using Microsoft.EntityFrameworkCore;
using Aion2Info.Web.Models;

namespace Aion2Info.Web.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<CombatSession> CombatSessions => Set<CombatSession>();
    public DbSet<Character> Characters => Set<Character>();
    public DbSet<PlayerRecord> PlayerRecords => Set<PlayerRecord>();
    public DbSet<SkillRecord> SkillRecords => Set<SkillRecord>();
    public DbSet<BuffRecord> BuffRecords => Set<BuffRecord>();
    public DbSet<BossDebuffRecord> BossDebuffRecords => Set<BossDebuffRecord>();
    public DbSet<TimelineEntry> TimelineEntries => Set<TimelineEntry>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // === CombatSession ===
        modelBuilder.Entity<CombatSession>(entity =>
        {
            entity.HasIndex(e => e.Timestamp).HasDatabaseName("IX_CombatSession_Timestamp");
            entity.HasIndex(e => e.DungeonId).HasDatabaseName("IX_CombatSession_DungeonId");
            entity.HasIndex(e => e.Target).HasDatabaseName("IX_CombatSession_Target");
        });

        // === Character ===
        modelBuilder.Entity<Character>(entity =>
        {
            entity.HasIndex(e => new { e.Name, e.ServerId })
                  .IsUnique()
                  .HasDatabaseName("IX_Character_Name_ServerId");
        });

        // === PlayerRecord ===
        modelBuilder.Entity<PlayerRecord>(entity =>
        {
            entity.HasIndex(e => e.CombatSessionId).HasDatabaseName("IX_PlayerRecord_CombatSessionId");
            entity.HasIndex(e => e.CharacterId).HasDatabaseName("IX_PlayerRecord_CharacterId");
            entity.HasIndex(e => e.Dps).HasDatabaseName("IX_PlayerRecord_Dps");

            entity.HasOne(e => e.CombatSession)
                  .WithMany(s => s.PlayerRecords)
                  .HasForeignKey(e => e.CombatSessionId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.Character)
                  .WithMany(c => c.PlayerRecords)
                  .HasForeignKey(e => e.CharacterId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        // === SkillRecord ===
        modelBuilder.Entity<SkillRecord>(entity =>
        {
            entity.HasOne(e => e.PlayerRecord)
                  .WithMany(p => p.SkillRecords)
                  .HasForeignKey(e => e.PlayerRecordId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        // === BuffRecord ===
        modelBuilder.Entity<BuffRecord>(entity =>
        {
            entity.HasOne(e => e.PlayerRecord)
                  .WithMany(p => p.BuffRecords)
                  .HasForeignKey(e => e.PlayerRecordId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        // === BossDebuffRecord ===
        modelBuilder.Entity<BossDebuffRecord>(entity =>
        {
            entity.HasOne(e => e.CombatSession)
                  .WithMany(s => s.BossDebuffRecords)
                  .HasForeignKey(e => e.CombatSessionId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        // === TimelineEntry ===
        modelBuilder.Entity<TimelineEntry>(entity =>
        {
            entity.HasOne(e => e.CombatSession)
                  .WithMany(s => s.TimelineEntries)
                  .HasForeignKey(e => e.CombatSessionId)
                  .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
```

**Step 2: 커밋**

```bash
git add src/Aion2Info.Web/Data/AppDbContext.cs
git commit -m "feat: AppDbContext + Fluent API 인덱스/관계 설정"
```

---

## Task 9: Program.cs 기본 설정

**예상 소요:** 10분

**Files:**
- Modify: `src/Aion2Info.Web/Program.cs`

**Step 1: Program.cs 작성**

Kestrel 요청 크기 제한, SQLite 연결, WAL 모드 활성화를 포함한다.

```csharp
using Microsoft.EntityFrameworkCore;
using Aion2Info.Web.Data;

var builder = WebApplication.CreateBuilder(args);

// Kestrel 요청 크기 제한 (30MB — 대형 전투 데이터 허용)
builder.WebHost.ConfigureKestrel(options =>
{
    options.Limits.MaxRequestBodySize = 30_000_000;
});

// SQLite 연결
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? "Data Source=aion2info.db";

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(connectionString));

var app = builder.Build();

// SQLite WAL 모드 활성화
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();
    await db.Database.ExecuteSqlRawAsync("PRAGMA journal_mode=WAL;");
}

app.MapGet("/", () => "Aion2Info API is running.");

app.Run();
```

**Step 2: appsettings.json에 연결 문자열 추가**

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Data Source=aion2info.db"
  },
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  }
}
```

**Step 3: 빌드 확인**

```bash
cd D:/99.실험실/Aion2InfoWeb
dotnet build Aion2Info.sln
```

Expected: `Build succeeded. 0 Warning(s) 0 Error(s)`

**Step 4: 커밋**

```bash
git add src/Aion2Info.Web/Program.cs src/Aion2Info.Web/appsettings.json
git commit -m "feat: Program.cs 기본 설정 (Kestrel, SQLite, WAL 모드)"
```

---

## Task 10: 초기 마이그레이션 생성

**예상 소요:** 5분

**Files:**
- Create: `src/Aion2Info.Web/Data/Migrations/` (EF Core 자동 생성)

**Step 1: dotnet-ef 도구 설치 확인**

```bash
dotnet tool install --global dotnet-ef
```

(이미 설치되어 있으면 무시)

**Step 2: 초기 마이그레이션 생성**

```bash
cd D:/99.실험실/Aion2InfoWeb/src/Aion2Info.Web
dotnet ef migrations add InitialCreate --output-dir Data/Migrations
```

Expected: `Data/Migrations/` 하위에 `*_InitialCreate.cs` 파일 생성

**Step 3: 마이그레이션 적용 테스트**

```bash
dotnet ef database update
```

Expected: `aion2info.db` 파일 생성, 7개 테이블 확인

**Step 4: 커밋**

```bash
git add src/Aion2Info.Web/Data/Migrations/
git commit -m "feat: InitialCreate 마이그레이션 생성"
```

---

## Task 11: DTO 클래스 정의 — CombatRecordUploadDto

**예상 소요:** 15분

**Files:**
- Create: `src/Aion2Info.Web/Dtos/CombatRecordUploadDto.cs`

**Step 1: 업로드 요청 DTO 작성**

PRD 5.1절 요청 본문 구조 기준. 중첩 DTO 포함.

```csharp
using System.ComponentModel.DataAnnotations;

namespace Aion2Info.Web.Dtos;

/// <summary>전투 기록 업로드 요청 본문</summary>
public class CombatRecordUploadDto
{
    /// <summary>클라이언트 세션 ID</summary>
    [Required]
    public string Id { get; set; } = string.Empty;

    /// <summary>전투 시작 시각 (ISO 8601)</summary>
    [Required]
    public DateTime Timestamp { get; set; }

    /// <summary>전투 지속 시간 (초)</summary>
    [Range(0.1, 7200)]
    public double ElapsedSeconds { get; set; }

    /// <summary>파티 전체 누적 피해량</summary>
    [Range(0, long.MaxValue)]
    public long TotalPartyDamage { get; set; }

    /// <summary>보스 이름</summary>
    [Required]
    public string Target { get; set; } = string.Empty;

    /// <summary>보스 최대 HP</summary>
    [Range(0, long.MaxValue)]
    public long TargetMaxHp { get; set; }

    /// <summary>던전 ID (nullable)</summary>
    public int? DungeonId { get; set; }

    /// <summary>던전 이름 (nullable)</summary>
    public string? DungeonName { get; set; }

    /// <summary>플레이어 목록</summary>
    [Required]
    [MinLength(1)]
    public List<PlayerUploadDto> Players { get; set; } = new();

    /// <summary>타임라인 (nullable)</summary>
    public List<TimelineUploadDto>? Timeline { get; set; }

    /// <summary>보스 디버프 목록 (nullable)</summary>
    public List<BossDebuffUploadDto>? BossDebuffs { get; set; }
}

/// <summary>플레이어 업로드 DTO</summary>
public class PlayerUploadDto
{
    [Required]
    public int EntityId { get; set; }

    [Required]
    public string Name { get; set; } = string.Empty;

    [Range(0, 7)]
    public int JobCode { get; set; }

    [Required]
    public int ServerId { get; set; }

    public int CombatScore { get; set; }
    public int CombatPower { get; set; }

    [Range(0, long.MaxValue)]
    public long TotalDamage { get; set; }

    [Range(0, long.MaxValue)]
    public long Dps { get; set; }

    [Range(0, long.MaxValue)]
    public long WallDps { get; set; }

    [Range(0, 100)]
    public double DamagePercent { get; set; }

    [Range(0, 100)]
    public double CritRate { get; set; }

    [Range(0, long.MaxValue)]
    public long HealTotal { get; set; }

    public bool IsUploader { get; set; }

    /// <summary>스킬 통계 목록</summary>
    public List<SkillUploadDto>? TopSkills { get; set; }

    /// <summary>버프 업타임 목록</summary>
    public List<BuffUploadDto>? BuffUptime { get; set; }
}

/// <summary>스킬 업로드 DTO</summary>
public class SkillUploadDto
{
    [Required]
    public string SkillName { get; set; } = string.Empty;

    public string SkillIconUrl { get; set; } = string.Empty;
    public string? SkillType { get; set; }
    public string? Specs { get; set; }

    public long TotalDamage { get; set; }
    public double Percent { get; set; }
    public long Dps { get; set; }
    public int HitCount { get; set; }
    public int CritCount { get; set; }
    public int BackCount { get; set; }
    public int HardHitCount { get; set; }
    public int PerfectCount { get; set; }
    public int MultiHitCount { get; set; }
    public int BlockCount { get; set; }
    public int EvadeCount { get; set; }
    public long MinDamage { get; set; }
    public long MaxDamage { get; set; }
    public long AvgDamage { get; set; }
}

/// <summary>버프 업로드 DTO</summary>
public class BuffUploadDto
{
    public int BuffId { get; set; }

    [Required]
    public string Name { get; set; } = string.Empty;

    public string IconUrl { get; set; } = string.Empty;
    public double UptimeSeconds { get; set; }
    public double UptimePercent { get; set; }
}

/// <summary>타임라인 업로드 DTO</summary>
public class TimelineUploadDto
{
    public int Second { get; set; }
    public string PlayersJson { get; set; } = "[]";
}

/// <summary>보스 디버프 업로드 DTO</summary>
public class BossDebuffUploadDto
{
    public int BuffId { get; set; }

    [Required]
    public string Name { get; set; } = string.Empty;

    public string IconUrl { get; set; } = string.Empty;
    public double UptimeSeconds { get; set; }
    public double UptimePercent { get; set; }
    public string? CasterName { get; set; }
}
```

**Step 2: 커밋**

```bash
git add src/Aion2Info.Web/Dtos/CombatRecordUploadDto.cs
git commit -m "feat: CombatRecordUploadDto 및 하위 DTO 정의"
```

---

## Task 12: DTO 클래스 정의 — CombatRecordResponseDto

**예상 소요:** 5분

**Files:**
- Create: `src/Aion2Info.Web/Dtos/CombatRecordResponseDto.cs`

**Step 1: 응답 DTO 작성**

```csharp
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
```

**Step 2: 커밋**

```bash
git add src/Aion2Info.Web/Dtos/CombatRecordResponseDto.cs
git commit -m "feat: CombatRecordResponseDto 및 ErrorResponseDto 정의"
```

---

## Task 13: 최종 빌드 검증 및 정리

**예상 소요:** 5분

**Step 1: 전체 솔루션 빌드**

```bash
cd D:/99.실험실/Aion2InfoWeb
dotnet build Aion2Info.sln
```

Expected: `Build succeeded. 0 Warning(s) 0 Error(s)`

**Step 2: .gitignore 확인**

`aion2info.db` 등 로컬 DB 파일이 커밋되지 않도록 `.gitignore`에 추가:

```
# SQLite DB
*.db
*.db-shm
*.db-wal

# .NET
bin/
obj/
```

**Step 3: 최종 커밋**

```bash
git add .gitignore
git commit -m "chore: .gitignore 추가 (SQLite DB, bin/obj 제외)"
```

---

## 완료 기준 (Definition of Done)

- ⬜ `dotnet build Aion2Info.sln` 성공, 컴파일 에러 없음
- ⬜ `dotnet ef database update` 로 SQLite DB 생성 가능 (7개 테이블)
- ⬜ PRD 2.1절 디렉토리 구조 일치 (Models, Dtos, Services, Endpoints, Pages, Data)
- ⬜ 7개 엔티티 모델 클래스 존재 (CombatSession, Character, PlayerRecord, SkillRecord, BuffRecord, BossDebuffRecord, TimelineEntry)
- ⬜ AppDbContext에 Fluent API로 인덱스 6개 + 유니크 제약 1개 설정
- ⬜ DTO 클래스에 `[Required]`, `[Range]`, `[MinLength]` 검증 어트리뷰트 적용
- ⬜ Program.cs: Kestrel 30MB 제한, SQLite 연결, WAL 모드 활성화
- ⬜ 초기 마이그레이션(InitialCreate) 생성 완료

## 의존성 및 리스크

| 리스크 | 영향 | 대응 |
|--------|------|------|
| .NET 8 SDK 미설치 | 전체 블로커 | `dotnet --version`으로 사전 확인, 없으면 설치 안내 |
| dotnet-ef 글로벌 도구 미설치 | 마이그레이션 생성 불가 | `dotnet tool install --global dotnet-ef` 실행 |
| SQLite 파일 권한 이슈 (Windows) | DB 생성 실패 | 프로젝트 루트에 쓰기 권한 확인 |
| PRD 데이터 모델 변경 가능성 | 마이그레이션 재작업 | 초기 단계이므로 마이그레이션 리셋으로 대응 가능 |

## 예상 산출물

| 산출물 | 경로 |
|--------|------|
| 솔루션 파일 | `Aion2Info.sln` |
| 웹 프로젝트 | `src/Aion2Info.Web/` |
| 엔티티 모델 (7개) | `src/Aion2Info.Web/Models/*.cs` |
| AppDbContext | `src/Aion2Info.Web/Data/AppDbContext.cs` |
| 초기 마이그레이션 | `src/Aion2Info.Web/Data/Migrations/` |
| DTO 클래스 | `src/Aion2Info.Web/Dtos/*.cs` |
| Program.cs | `src/Aion2Info.Web/Program.cs` |

---

## 검증 결과

- [검증 보고서](sprint1/verification-report.md)
- [배포 체크리스트](../../deploy.md)
