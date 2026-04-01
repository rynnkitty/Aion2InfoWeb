# Aion2Info — 제품 요구사항 문서 (PRD)

> **프로젝트명:** Aion2Info  
> **작성일:** 2026-04-01  
> **버전:** 1.0  
> **참고 문서:** `docs/Aion2DPSViewer 기능 명세서.md` (클라이언트 사양서)

---

## 목차

1. [프로젝트 개요](#1-프로젝트-개요)
2. [기술 스택](#2-기술-스택)
3. [시스템 아키텍처](#3-시스템-아키텍처)
4. [데이터 모델](#4-데이터-모델)
5. [Web API 명세](#5-web-api-명세)
6. [웹 페이지 구성](#6-웹-페이지-구성)
7. [랭킹 시스템](#7-랭킹-시스템)
8. [전투 기록 병합 로직](#8-전투-기록-병합-로직)
9. [비기능 요구사항](#9-비기능-요구사항)
10. [UI/UX 가이드라인](#10-uiux-가이드라인)
11. [엣지 케이스 및 제약사항](#11-엣지-케이스-및-제약사항)
12. [향후 확장 고려사항](#12-향후-확장-고려사항)

---

## 1. 프로젝트 개요

### 1.1 목적

**Aion2Info**는 Aion2DPSViewer 클라이언트가 수집한 전투 데이터를 Web API를 통해 수집하고, 랭킹과 통계를 제공하는 ASP.NET 웹 사이트이다.

### 1.2 타겟 사용자

- **일반 유저:** 자기 DPS 확인, 서버/직업별 랭킹 열람
- **길드/레이드 리더:** 파티원 성과 분석, 파티 구성 최적화
- **하드코어 유저:** 스킬 로테이션 분석, DPS 타임라인 비교, 퍼포먼스 최적화

### 1.3 핵심 기능

| 기능 | 설명 |
|------|------|
| 전투 데이터 수집 | 클라이언트에서 전투 종료 시 자동 업로드 |
| 랭킹 시스템 | 던전별 > 직업별 > 서버별 전투 기록 랭킹 |
| 전투 기록 상세 | 플레이어별 DPS, 스킬 상세, 타임라인 그래프 |
| 캐릭터 통계 | 캐릭터별 DPS 추이, 평균/최고 기록, 스킬 사용 비율 |
| 던전 통계 | 던전별 평균 클리어 타임, 파티 DPS, 직업 분포 |

### 1.4 인증

인증 시스템 없음. 클라이언트에서 익명으로 데이터를 업로드하고, 웹은 조회 전용이다.

---

## 2. 기술 스택

| 컴포넌트 | 기술 |
|----------|------|
| 백엔드 | ASP.NET Core 8.0 (Minimal API + Razor Pages) |
| ORM | Entity Framework Core |
| 데이터베이스 | SQLite |
| 프론트엔드 | Razor Pages (SSR) + Bootstrap 5 + Chart.js |
| 배포 | Windows Server + IIS |

### 2.1 프로젝트 구조 (예상)

```
Aion2Info/
├── Aion2Info.sln
├── src/
│   └── Aion2Info.Web/
│       ├── Program.cs
│       ├── Data/
│       │   ├── AppDbContext.cs
│       │   └── Migrations/
│       ├── Models/             # EF Core 엔티티
│       ├── Dtos/               # API 요청/응답 DTO
│       ├── Services/           # 비즈니스 로직
│       ├── Endpoints/          # Minimal API 엔드포인트
│       ├── Pages/              # Razor Pages
│       │   ├── Index.cshtml
│       │   ├── Rankings/
│       │   ├── Records/
│       │   ├── Characters/
│       │   └── Dungeons/
│       └── wwwroot/
│           ├── css/
│           ├── js/
│           └── images/
└── tests/
    └── Aion2Info.Tests/
```

---

## 3. 시스템 아키텍처

### 3.1 전체 데이터 흐름

```
Aion2DPSViewer (PC 클라이언트)
    │
    │  전투 종료 시 자동 POST
    ▼
[ASP.NET Core Web API]
    │
    ├── 데이터 검증 & 정규화
    ├── 전투 기록 병합 (동일 전투 감지)
    ├── 랭킹 집계
    │
    ▼
[SQLite Database]
    │
    ▼
[Razor Pages (SSR)]  →  브라우저
```

### 3.2 업로드 흐름

1. 클라이언트가 전투 종료 시 `POST /api/records` 호출
2. 서버는 데이터 형식 검증 수행
3. 동일 전투 감지: (타임스탬프 ±30초, 같은 타겟, 겹치는 파티원)
4. 신규 전투 → 새 레코드 생성 / 기존 전투 → 누락된 플레이어 데이터 병합
5. 랭킹 테이블 갱신

---

## 4. 데이터 모델

### 4.1 ER 다이어그램

```
CombatSession (전투 세션)
  ├── 1:N → PlayerRecord (플레이어별 기록)
  │           ├── 1:N → SkillRecord (스킬별 통계)
  │           └── 1:N → BuffRecord (버프 업타임)
  ├── 1:N → TimelineEntry (초별 DPS)
  │           └── 1:N → TimelinePlayer (플레이어별 초별 피해)
  └── 1:N → BossDebuffRecord (보스 디버프)

Character (캐릭터 — 식별 키: Name + ServerId)
  └── 1:N → PlayerRecord
```

### 4.2 CombatSession (전투 세션)

| 컬럼 | 타입 | 설명 |
|------|------|------|
| `Id` | `INTEGER PK` | 자동 증가 ID |
| `ClientId` | `TEXT` | 클라이언트가 생성한 원본 세션 ID |
| `Timestamp` | `TEXT (ISO 8601)` | 전투 시작 시각 (UTC) |
| `ElapsedSeconds` | `REAL` | 전투 지속 시간 (초) |
| `TotalPartyDamage` | `INTEGER` | 파티 전체 누적 피해량 |
| `Target` | `TEXT` | 공격 대상(보스) 이름 |
| `TargetMaxHp` | `INTEGER` | 보스 최대 HP |
| `DungeonId` | `INTEGER NULL` | 던전 ID |
| `DungeonName` | `TEXT NULL` | 던전 이름 |
| `CreatedAt` | `TEXT` | 서버 수신 시각 |

**인덱스:**
- `IX_CombatSession_Timestamp` — 시간 기반 조회
- `IX_CombatSession_DungeonId` — 던전별 필터
- `IX_CombatSession_Target` — 보스별 필터

### 4.3 Character (캐릭터)

| 컬럼 | 타입 | 설명 |
|------|------|------|
| `Id` | `INTEGER PK` | 자동 증가 ID |
| `Name` | `TEXT` | 캐릭터 닉네임 |
| `ServerId` | `INTEGER` | 서버 ID |
| `ServerName` | `TEXT` | 서버명 |
| `JobCode` | `INTEGER` | 직업 코드 (0-7) |
| `JobName` | `TEXT` | 직업명 |
| `CombatPower` | `INTEGER` | 최근 전투력 |
| `CombatScore` | `INTEGER` | 최근 전투력 점수 |
| `LastSeenAt` | `TEXT` | 마지막 활동 시각 |

**유니크 제약:** `(Name, ServerId)`

### 4.4 PlayerRecord (플레이어별 전투 기록)

| 컬럼 | 타입 | 설명 |
|------|------|------|
| `Id` | `INTEGER PK` | 자동 증가 ID |
| `CombatSessionId` | `INTEGER FK` | 전투 세션 참조 |
| `CharacterId` | `INTEGER FK` | 캐릭터 참조 |
| `TotalDamage` | `INTEGER` | 총 피해량 |
| `Dps` | `INTEGER` | 게임 시간 기준 DPS |
| `WallDps` | `INTEGER` | 실제 시간 기준 DPS |
| `DamagePercent` | `REAL` | 파티 기여율 (%) |
| `CritRate` | `REAL` | 치명타율 (%) |
| `HealTotal` | `INTEGER` | 총 힐량 |
| `IsUploader` | `INTEGER` | 업로더 여부 (0/1) |
| `CombatPower` | `INTEGER` | 전투 시점 전투력 |
| `CombatScore` | `INTEGER` | 전투 시점 전투력 점수 |

**인덱스:**
- `IX_PlayerRecord_CombatSessionId` — 세션별 조회
- `IX_PlayerRecord_CharacterId` — 캐릭터별 조회
- `IX_PlayerRecord_Dps` — 랭킹 정렬

### 4.5 SkillRecord (스킬별 통계)

| 컬럼 | 타입 | 설명 |
|------|------|------|
| `Id` | `INTEGER PK` | 자동 증가 ID |
| `PlayerRecordId` | `INTEGER FK` | 플레이어 기록 참조 |
| `SkillName` | `TEXT` | 스킬명 |
| `SkillIconUrl` | `TEXT` | 아이콘 URL |
| `SkillType` | `TEXT NULL` | `DMG` / `HEAL` / `CC` |
| `Specs` | `TEXT NULL` | 특화 코드 JSON 배열 |
| `TotalDamage` | `INTEGER` | 스킬 총 피해량 |
| `Percent` | `REAL` | 캐릭터 총 피해 대비 기여율 (%) |
| `Dps` | `INTEGER` | 스킬 DPS |
| `HitCount` | `INTEGER` | 총 적중 |
| `CritCount` | `INTEGER` | 치명타 |
| `BackCount` | `INTEGER` | 백어택 |
| `HardHitCount` | `INTEGER` | 강타 |
| `PerfectCount` | `INTEGER` | 퍼펙트 히트 |
| `MultiHitCount` | `INTEGER` | 멀티히트 |
| `BlockCount` | `INTEGER` | 차단 |
| `EvadeCount` | `INTEGER` | 회피 |
| `MinDamage` | `INTEGER` | 최소 피해 |
| `MaxDamage` | `INTEGER` | 최대 피해 |
| `AvgDamage` | `INTEGER` | 평균 피해 |

### 4.6 BuffRecord (버프 업타임)

| 컬럼 | 타입 | 설명 |
|------|------|------|
| `Id` | `INTEGER PK` | 자동 증가 ID |
| `PlayerRecordId` | `INTEGER FK` | 플레이어 기록 참조 |
| `BuffId` | `INTEGER` | 버프 코드 |
| `Name` | `TEXT` | 버프명 |
| `IconUrl` | `TEXT` | 아이콘 URL |
| `UptimeSeconds` | `REAL` | 지속 시간 (초) |
| `UptimePercent` | `REAL` | 업타임 비율 (%) |

### 4.7 BossDebuffRecord (보스 디버프)

| 컬럼 | 타입 | 설명 |
|------|------|------|
| `Id` | `INTEGER PK` | 자동 증가 ID |
| `CombatSessionId` | `INTEGER FK` | 전투 세션 참조 |
| `BuffId` | `INTEGER` | 디버프 코드 |
| `Name` | `TEXT` | 디버프명 |
| `IconUrl` | `TEXT` | 아이콘 URL |
| `UptimeSeconds` | `REAL` | 지속 시간 (초) |
| `UptimePercent` | `REAL` | 업타임 비율 (%) |
| `CasterName` | `TEXT NULL` | 시전자 이름 |

### 4.8 TimelineEntry (초별 DPS 타임라인)

| 컬럼 | 타입 | 설명 |
|------|------|------|
| `Id` | `INTEGER PK` | 자동 증가 ID |
| `CombatSessionId` | `INTEGER FK` | 전투 세션 참조 |
| `Second` | `INTEGER` | 전투 시작으로부터 N번째 초 |
| `PlayersJson` | `TEXT` | 해당 초의 플레이어별 피해 JSON |

> `PlayersJson` 구조: `[{"entityId": 123, "name": "플레이어명", "damage": 5000000, "dps": 3200000}]`
>
> Timeline은 초 단위로 1행씩 저장. 180초 전투 = 180행. 플레이어 상세는 JSON으로 압축 저장하여 컬럼 폭발을 방지한다.

---

## 5. Web API 명세

### 5.1 전투 기록 업로드

**`POST /api/records`**

클라이언트가 전투 종료 시 자동으로 호출한다.

**요청 본문:** 클라이언트 `CombatRecord` JSON (§9.2 of 클라이언트 사양서)

```json
{
  "id": "a1b2c3d4",
  "timestamp": "2026-03-31T12:00:00Z",
  "elapsedSeconds": 183.5,
  "totalPartyDamage": 2400000000,
  "target": "카타람 군주",
  "targetMaxHp": 3200000000,
  "dungeonId": 310011,
  "dungeonName": "카타람 요새",
  "players": [
    {
      "entityId": 123456,
      "name": "플레이어명",
      "jobCode": 0,
      "serverId": 2001,
      "combatScore": 87500,
      "combatPower": 45000,
      "totalDamage": 450000000,
      "dps": 3650000,
      "wallDps": 3580000,
      "damagePercent": 30.0,
      "critRate": 35.5,
      "healTotal": 0,
      "isUploader": true,
      "topSkills": [ /* SkillDps 배열 */ ],
      "buffUptime": [ /* BuffUptimeEntry 배열 */ ]
    }
  ],
  "timeline": [ /* TimelineEntry 배열 */ ],
  "bossDebuffs": [ /* BuffUptimeEntry 배열 */ ]
}
```

> **참고:** 클라이언트가 전송하는 `hitLog` 필드는 서버에서 무시한다 (저장하지 않음).

**응답:**

| 상태 | 본문 | 설명 |
|------|------|------|
| `200 OK` | `{ "sessionId": 42, "merged": false }` | 신규 세션 생성 |
| `200 OK` | `{ "sessionId": 42, "merged": true }` | 기존 세션에 병합 |
| `400 Bad Request` | `{ "error": "메시지" }` | 데이터 형식 오류 |
| `409 Conflict` | `{ "error": "동일 업로더의 중복 업로드" }` | 같은 세션에 같은 업로더가 재업로드 |

### 5.2 랭킹 조회

**`GET /api/rankings`**

| 파라미터 | 타입 | 필수 | 설명 |
|----------|------|------|------|
| `dungeonId` | `int` | N | 던전 필터 |
| `target` | `string` | N | 보스 이름 필터 |
| `jobCode` | `int` | N | 직업 필터 (0-7) |
| `serverId` | `int` | N | 서버 필터 |
| `metric` | `string` | N | 정렬 기준: `dps`(기본) / `totalDamage` / `critRate` |
| `period` | `string` | N | 기간: `all`(기본) / `daily` / `weekly` / `monthly` |
| `page` | `int` | N | 페이지 번호 (기본 1) |
| `pageSize` | `int` | N | 페이지 크기 (기본 50, 최대 100) |

**응답:**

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

### 5.3 전투 기록 상세

**`GET /api/records/{sessionId}`**

전체 전투 세션 정보 반환 (플레이어 목록, 스킬 통계 포함).

```json
{
  "id": 42,
  "timestamp": "2026-03-31T12:00:00Z",
  "elapsedSeconds": 183.5,
  "totalPartyDamage": 2400000000,
  "target": "카타람 군주",
  "targetMaxHp": 3200000000,
  "dungeonId": 310011,
  "dungeonName": "카타람 요새",
  "players": [
    {
      "characterName": "플레이어명",
      "serverId": 2001,
      "serverName": "이스라펠",
      "jobCode": 0,
      "jobName": "검성",
      "combatPower": 45000,
      "combatScore": 87500,
      "totalDamage": 450000000,
      "dps": 3650000,
      "wallDps": 3580000,
      "damagePercent": 30.0,
      "critRate": 35.5,
      "healTotal": 0,
      "isUploader": true,
      "skills": [
        {
          "name": "스킬명",
          "iconUrl": "assets/icons/...",
          "skillType": "DMG",
          "specs": [1, 2, 3],
          "totalDamage": 120000000,
          "percent": 26.7,
          "dps": 975000,
          "hitCount": 42,
          "critCount": 18,
          "backCount": 12,
          "hardHitCount": 5,
          "perfectCount": 3,
          "multiHitCount": 8,
          "blockCount": 1,
          "evadeCount": 0,
          "minDamage": 2400000,
          "maxDamage": 4100000,
          "avgDamage": 2857142
        }
      ],
      "buffUptime": [
        {
          "buffId": 10100,
          "name": "버프명",
          "iconUrl": "...",
          "uptimeSeconds": 150.0,
          "uptimePercent": 81.7
        }
      ]
    }
  ],
  "bossDebuffs": [ /* BossDebuffRecord 배열 */ ]
}
```

### 5.4 전투 타임라인

**`GET /api/records/{sessionId}/timeline`**

```json
{
  "sessionId": 42,
  "elapsedSeconds": 183.5,
  "players": [
    { "name": "플레이어명", "jobCode": 0 }
  ],
  "timeline": [
    {
      "second": 0,
      "players": [
        { "name": "플레이어명", "damage": 0, "dps": 0 }
      ]
    },
    {
      "second": 1,
      "players": [
        { "name": "플레이어명", "damage": 5200000, "dps": 5200000 }
      ]
    }
  ]
}
```

### 5.5 캐릭터 통계

**`GET /api/characters/{name}/{serverId}`**

```json
{
  "name": "플레이어명",
  "serverId": 2001,
  "serverName": "이스라펠",
  "jobCode": 0,
  "jobName": "검성",
  "combatPower": 48000,
  "combatScore": 91000,
  "totalRecords": 47,
  "stats": {
    "avgDps": 4100000,
    "maxDps": 5200000,
    "avgCritRate": 36.5,
    "avgDamagePercent": 31.2,
    "avgHealTotal": 0
  },
  "topSkills": [
    {
      "name": "스킬명",
      "totalUsage": 342,
      "avgDamagePercent": 28.3
    }
  ],
  "recentRecords": [
    {
      "sessionId": 42,
      "timestamp": "2026-03-31T12:00:00Z",
      "target": "카타람 군주",
      "dungeonName": "카타람 요새",
      "dps": 5200000,
      "damagePercent": 43.2,
      "elapsedSeconds": 183.5
    }
  ],
  "dpsHistory": [
    { "date": "2026-03-25", "avgDps": 3800000 },
    { "date": "2026-03-26", "avgDps": 4100000 }
  ]
}
```

### 5.6 던전 통계

**`GET /api/dungeons/{dungeonId}/stats`**

```json
{
  "dungeonId": 310011,
  "dungeonName": "카타람 요새",
  "totalRuns": 842,
  "avgClearTime": 187.3,
  "avgPartyDps": 11500000,
  "topRecords": [
    {
      "sessionId": 42,
      "timestamp": "2026-03-31T12:00:00Z",
      "elapsedSeconds": 153.2,
      "totalPartyDamage": 2800000000,
      "target": "카타람 군주"
    }
  ],
  "jobDistribution": {
    "검성": 0.22,
    "궁성": 0.15,
    "마도성": 0.18,
    "살성": 0.12,
    "수호성": 0.08,
    "정령성": 0.10,
    "치유성": 0.09,
    "호법성": 0.06
  },
  "bossList": [
    { "name": "카타람 군주", "recordCount": 842, "avgClearTime": 187.3 }
  ]
}
```

### 5.7 검색

**`GET /api/search?q={query}`**

캐릭터 이름 검색. 자동완성용.

```json
{
  "characters": [
    {
      "name": "플레이어명",
      "serverId": 2001,
      "serverName": "이스라펠",
      "jobCode": 0,
      "jobName": "검성"
    }
  ]
}
```

---

## 6. 웹 페이지 구성

### 6.1 페이지 맵

| 경로 | 페이지 | 설명 |
|------|--------|------|
| `/` | 홈 | 최근 기록, 주요 랭킹 하이라이트, 검색 |
| `/rankings` | 랭킹 | 던전별/직업별/서버별 필터 + 전투 기록 랭킹 목록 |
| `/records/{id}` | 전투 상세 | 플레이어 DPS 바, 스킬 상세, 타임라인 그래프, 버프/디버프 |
| `/characters/{name}/{serverId}` | 캐릭터 프로필 | DPS 추이 그래프, 전적, 스킬 통계, 최근 기록 |
| `/dungeons` | 던전 목록 | 던전별 통계 요약 카드 |
| `/dungeons/{dungeonId}` | 던전 상세 | 보스별 기록, 직업 분포, 평균 클리어 타임 |

### 6.2 홈 페이지 (`/`)

- **검색 바:** 캐릭터 이름 검색 (자동완성)
- **최근 업로드:** 최근 전투 기록 10건 (보스명, 파티 DPS, 시간)
- **주간 Top DPS:** 이번 주 최고 DPS 기록 5건
- **던전별 빠른 링크:** 주요 던전 카드

### 6.3 랭킹 페이지 (`/rankings`)

- **필터 패널** (상단):
  - 던전 선택 (드롭다운)
  - 보스 선택 (던전 선택 시 하위 보스 목록 노출)
  - 직업 필터 (아이콘 토글 버튼)
  - 서버 필터 (드롭다운)
  - 기간 필터 (`전체` / `일간` / `주간` / `월간`)
  - 정렬 기준 (`DPS` / `총 피해량` / `치명타율`)
- **랭킹 테이블:**
  - 순위 | 캐릭터명 | 서버 | 직업(아이콘) | 전투력 | DPS | 피해량 | 기여율 | 치명타율 | 전투 시간 | 날짜
  - 행 클릭 시 전투 상세 페이지로 이동
- **페이지네이션:** 50건 단위

### 6.4 전투 상세 페이지 (`/records/{id}`)

#### 상단 요약
- 보스명, 던전명, 전투 시간, 파티 전체 DPS, 날짜

#### DPS 바 차트
- 플레이어별 가로 바: 이름, 직업 아이콘, DPS, 기여율(%), 전투력
- FFLogs 스타일 색상 바 (직업별 고유 색상)

#### DPS 타임라인 그래프
- Chart.js 라인 차트
- X축: 전투 시간 (초), Y축: 누적 DPS
- 플레이어별 라인 (직업 색상)
- 호버 시 해당 시점 DPS 값 표시

#### 플레이어별 상세 탭
- 플레이어 클릭 시 하단에 상세 패널 표시
  - **스킬 테이블:** 스킬명(아이콘) | 피해량 | 기여율 | DPS | 적중 | 치명타 | 백어택 | 강타 | 퍼펙트 | 회피 | 최소/최대/평균
  - **버프 업타임:** 버프명(아이콘) | 지속시간 | 업타임% (게이지 바)

#### 보스 디버프
- 보스에 적용된 디버프 목록: 디버프명(아이콘) | 시전자 | 업타임%

### 6.5 캐릭터 프로필 페이지 (`/characters/{name}/{serverId}`)

#### 상단 프로필
- 캐릭터명, 서버, 직업(아이콘), 전투력, 전투력 점수
- 총 기록 수, 최고 DPS, 평균 DPS, 평균 치명타율

#### DPS 추이 그래프
- 일별 평균 DPS 라인 차트 (최근 30일)

#### 최근 전투 기록
- 테이블: 날짜 | 보스 | 던전 | DPS | 기여율 | 전투 시간
- 행 클릭 시 전투 상세로 이동

#### 많이 사용한 스킬
- 스킬별 전체 기록 통합 통계: 스킬명(아이콘) | 사용 빈도 | 평균 기여율

### 6.6 던전 페이지 (`/dungeons`, `/dungeons/{id}`)

#### 던전 목록
- 카드 레이아웃: 던전명 | 총 기록 수 | 평균 클리어 타임 | 평균 파티 DPS

#### 던전 상세
- 보스별 기록 통계
- 직업 분포 도넛 차트
- 빠른 클리어 Top 10 테이블

---

## 7. 랭킹 시스템

### 7.1 랭킹 기준

**전투별 개별 랭킹** — 각 전투 기록의 PlayerRecord가 독립적으로 랭킹에 진입한다.

- 기본 정렬: DPS (게임 시간 기준) 내림차순
- 동일 캐릭터가 여러 기록으로 다수 랭킹에 진입 가능
- 캐릭터별 "최고 기록" 뱃지 표시로 구분

### 7.2 필터 계층

```
전체
 └── 던전별 (dungeonId)
      └── 보스별 (target)
           └── 직업별 (jobCode)
                └── 서버별 (serverId)
```

### 7.3 기간 필터

| 기간 | 범위 |
|------|------|
| `daily` | 오늘 00:00 UTC ~ 현재 |
| `weekly` | 이번 주 월요일 00:00 UTC ~ 현재 |
| `monthly` | 이번 달 1일 00:00 UTC ~ 현재 |
| `all` | 전체 기간 |

### 7.4 랭킹 쿼리 최적화

SQLite에서의 성능을 위해 다음 복합 인덱스를 사용:

```sql
CREATE INDEX IX_Ranking_Main ON PlayerRecord (
  Dps DESC
) INCLUDE (CharacterId, CombatSessionId, TotalDamage, DamagePercent, CritRate);
```

기간 필터 적용 시 `CombatSession.Timestamp`와 JOIN하므로:

```sql
CREATE INDEX IX_CombatSession_DungeonId_Timestamp ON CombatSession (
  DungeonId, Timestamp DESC
);
```

---

## 8. 전투 기록 병합 로직

### 8.1 동일 전투 판별 기준

같은 파티의 여러 클라이언트가 동일 전투를 업로드할 수 있다. 다음 **모든 조건**을 만족하면 동일 전투로 판별:

1. **타임스탬프 근접:** `|기존.Timestamp - 신규.Timestamp| ≤ 30초`
2. **동일 타겟:** `기존.Target == 신규.Target`
3. **파티원 겹침:** 기존 세션의 플레이어와 신규 업로드의 플레이어 중 **1명 이상** `(Name, ServerId)` 일치

### 8.2 병합 처리

동일 전투로 판별된 경우:

1. 기존 세션에 없는 플레이어 → `PlayerRecord` 추가
2. 이미 존재하는 플레이어 → 기존 데이터 유지 (먼저 업로드된 것 우선)
3. `TotalPartyDamage`는 더 큰 값으로 갱신
4. Timeline 데이터는 먼저 업로드된 것 유지

### 8.3 중복 업로드 방지

동일 세션에서 같은 업로더(`IsUploader: true`인 플레이어의 `Name + ServerId`)가 재업로드하면 `409 Conflict` 반환.

---

## 9. 비기능 요구사항

### 9.1 성능

| 항목 | 목표 |
|------|------|
| API 업로드 응답 | < 500ms |
| 랭킹 페이지 로딩 | < 1초 |
| 전투 상세 페이지 로딩 | < 1.5초 |
| 동시 접속 | 100명 이상 |

### 9.2 데이터 보존

- 모든 데이터 영구 보존
- SQLite 파일 일일 백업 권장

### 9.3 보안

- 업로드 API: 기본 형식 검증 (필수 필드, 타입, 범위)
- SQL Injection: EF Core 파라미터화 쿼리 사용
- XSS: Razor 자동 인코딩
- CORS: 클라이언트 도메인만 허용 (업로드 API)

### 9.4 배포

- Windows Server + IIS
- ASP.NET Core 8.0 호스팅 번들 설치
- SQLite DB 파일은 `App_Data/` 폴더에 저장
- `web.config` 자동 생성 (dotnet publish)

---

## 10. UI/UX 가이드라인

### 10.1 디자인 방향

**FFLogs 스타일 다크 테마**

- 배경: 다크 그레이 (#1a1a2e ~ #16213e)
- 카드/테이블: 약간 밝은 다크 (#1e1e3a)
- 강조색: 골드/오렌지 (#f39c12)
- 텍스트: 밝은 회색 (#e0e0e0)

### 10.2 직업별 색상 코드

| 직업 | 코드 | 색상 | 용도 |
|------|------|------|------|
| 검성 (Warrior) | 0 | `#c79c6e` | DPS 바, 타임라인 라인 |
| 궁성 (Archer) | 1 | `#abd473` | |
| 마도성 (Sorcerer) | 2 | `#69ccf0` | |
| 살성 (Assassin) | 3 | `#fff569` | |
| 수호성 (Guardian) | 4 | `#f58cba` | |
| 정령성 (Ranger) | 5 | `#00ff96` | |
| 치유성 (Cleric) | 6 | `#ff7d0a` | |
| 호법성 (Mage) | 7 | `#9482c9` | |

### 10.3 반응형 디자인

- PC 우선 (1200px+ 최적화)
- 태블릿 (768px~1199px): 사이드 필터 → 상단 드롭다운으로 전환
- 모바일 (< 768px): 테이블 가로 스크롤, 카드 1열 배치

### 10.4 숫자 포맷팅

| 타입 | 포맷 | 예시 |
|------|------|------|
| DPS | 천 단위 쉼표 + 만 단위 축약 | `520만`, `3,650,000` |
| 피해량 | 억/만 단위 축약 | `24억`, `4.5억` |
| 비율 | 소수점 1자리 | `35.5%` |
| 시간 | `M분 S초` | `3분 4초` |

---

## 11. 엣지 케이스 및 제약사항

### 11.1 데이터 관련

| 케이스 | 처리 방식 |
|--------|-----------|
| `JobCode = -1` (미확인 직업) | "미확인"으로 표시, 직업 필터에서 별도 카테고리 |
| `DungeonId = null` (필드 전투) | "필드" 카테고리로 분류, 랭킹에서 별도 탭 |
| 0초 전투 (즉사) | `ElapsedSeconds < 1` 이면 랭킹에서 제외 |
| 극단적 DPS 값 | 상한선 검증: DPS > 100,000,000 이면 경고 로깅 |
| 파티원 0명 | 솔로 전투로 분류, 정상 저장 |
| 동일 닉네임 다른 서버 | `(Name, ServerId)` 복합 키로 구분 |
| 닉네임 변경 | 새로운 캐릭터로 취급 (이전 데이터와 연결 불가) |

### 11.2 업로드 관련

| 케이스 | 처리 방식 |
|--------|-----------|
| 네트워크 끊김 중 업로드 | 클라이언트 재시도, 서버는 멱등 처리 |
| 대용량 JSON (10MB+) | 요청 크기 제한 설정 (기본 30MB) |
| 동시 다발 업로드 (레이드 끝) | SQLite WAL 모드로 동시 쓰기 허용 |
| 오래된 데이터 업로드 | Timestamp 기반으로 정상 저장 (제한 없음) |

### 11.3 SQLite 제약

- 동시 쓰기: WAL 모드 사용으로 완화하되, 극단적 동시성(초당 100+ 쓰기)에서는 한계
- DB 파일 크기: 정기적 `VACUUM` 실행 권장
- 향후 사용자 증가 시 PostgreSQL 마이그레이션 고려

---

## 12. 향후 확장 고려사항

> 아래 항목들은 MVP에 포함하지 않으며, 향후 필요 시 추가한다.

| 항목 | 설명 |
|------|------|
| 사용자 인증 | 캐릭터 소유권 주장, 개인 대시보드 |
| API 키 | 클라이언트 식별 및 Rate Limiting |
| HitLog 저장 | 전투 재생(replay) 기능 |
| 파싸일 시스템 | FFLogs 스타일 파싸일(percentile) 랭킹 |
| 실시간 업데이트 | SignalR로 실시간 랭킹 갱신 |
| PostgreSQL 마이그레이션 | 대규모 데이터/동시성 처리 |
| 파티 비교 | 같은 던전의 파티 간 성과 비교 |
| 빌드 추천 | 스킬 특화 조합별 DPS 분석 |
| 다국어 지원 | 영어/일본어 등 |
