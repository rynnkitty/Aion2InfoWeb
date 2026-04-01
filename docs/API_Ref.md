# Aion2Info API Reference

> **Base URL:** `https://{host}/api`  
> **Content-Type:** `application/json; charset=utf-8`  
> **버전:** 1.0  
> **작성일:** 2026-04-01  
> **대상:** Aion2DPSViewer 클라이언트 개발자

---

## 목차

1. [공통 사항](#1-공통-사항)
2. [POST /api/records — 전투 기록 업로드](#2-post-apirecords)
3. [GET /api/records/{sessionId} — 전투 기록 상세](#3-get-apirecordssessionid)
4. [GET /api/records/{sessionId}/timeline — 타임라인 조회](#4-get-apirecordssessionidtimeline)
5. [GET /api/rankings — 랭킹 조회](#5-get-apirankings)
6. [GET /api/characters/{name}/{serverId} — 캐릭터 통계](#6-get-apicharactersnameserverid)
7. [GET /api/dungeons/{dungeonId}/stats — 던전 통계](#7-get-apidungeonsdungeonidstats)
8. [GET /api/search — 캐릭터 검색](#8-get-apisearch)
9. [공통 데이터 타입 정의](#9-공통-데이터-타입-정의)
10. [에러 응답](#10-에러-응답)
11. [부록: 코드 매핑 테이블](#11-부록-코드-매핑-테이블)

---

## 1. 공통 사항

### 1.1 인증

인증 없음. 모든 엔드포인트에 인증 헤더 불필요.

### 1.2 요청 헤더

| 헤더 | 값 | 필수 | 비고 |
|------|-----|------|------|
| `Content-Type` | `application/json` | POST만 | |
| `X-Client-Version` | `1.0.0` | 권장 | 클라이언트 버전 (향후 호환성 관리용) |

### 1.3 공통 규칙

- 모든 날짜/시간은 **ISO 8601 UTC** 형식 (`2026-03-31T12:00:00Z`)
- 숫자 필드의 `null`은 `0`으로 처리
- 캐릭터 식별 키: **`(name, serverId)`** 복합 키 — `entityId`는 세션마다 변경되므로 식별에 사용 불가
- 요청 본문 최대 크기: **30MB**

---

## 2. POST /api/records

전투 종료 시 `CombatRecord`를 서버에 업로드한다. `IsUploader: true`인 플레이어의 클라이언트가 전투 종료 직후 자동으로 호출한다.

### 요청

```
POST /api/records
Content-Type: application/json
```

### 요청 본문

```jsonc
{
  // ── 전투 세션 기본 정보 ──
  "id":               "a1b2c3d4",                  // string, 필수. 클라이언트 생성 8자리 hex 세션 ID
  "timestamp":        "2026-03-31T12:00:00Z",      // string, 필수. 전투 시작 시각 (UTC ISO 8601)
  "elapsedSeconds":   183.5,                        // number, 필수. 게임 서버 기준 전투 지속 시간 (초)
  "totalPartyDamage": 2400000000,                   // long,   필수. 파티 전체 누적 피해량
  "target":           "카타람 군주",                  // string, 필수. 공격 대상(보스) 이름
  "targetMaxHp":      3200000000,                   // long,   필수. 보스 최대 HP
  "dungeonId":        310011,                       // int?,   선택. 던전 ID (필드 전투 시 null)
  "dungeonName":      "카타람 요새",                  // string?,선택. 던전 이름

  // ── 플레이어 목록 ──
  "players": [                                      // ActorDps[], 필수. 최소 1명
    { /* ActorDps 객체 — §2.1 참조 */ }
  ],

  // ── 타임라인 (선택) ──
  "timeline": [                                     // TimelineEntry[], 선택. 초 단위 DPS 타임라인
    { /* TimelineEntry 객체 — §2.2 참조 */ }
  ],

  // ── 보스 디버프 (선택) ──
  "bossDebuffs": [                                  // BuffUptimeEntry[], 선택.
    { /* BuffUptimeEntry 객체 — §2.3 참조 */ }
  ]

  // ── 서버 무시 필드 ──
  // "hitLog": [...]  ← 전송해도 무방하나, 서버에서 저장하지 않음
}
```

#### 2.1 ActorDps 객체 (players 배열 원소)

| 필드 | 타입 | 필수 | 설명 |
|------|------|------|------|
| `entityId` | `int` | O | 세션 내 엔티티 ID |
| `name` | `string` | O | 캐릭터 닉네임 |
| `jobCode` | `int` | O | 직업 코드 (0-7, -1=미확인). §11.1 참조 |
| `serverId` | `int` | O | 서버 ID. §11.2 참조 |
| `combatScore` | `int` | X | Plaync 기반 전투력 점수 (없으면 0) |
| `combatPower` | `int` | X | 파티 패킷 전투력 (없으면 0) |
| `totalDamage` | `long` | O | 전투 총 피해량 |
| `dps` | `long` | O | 게임 시간 기준 DPS |
| `partyDps` | `long` | X | 파티 전체 DPS (참고용) |
| `wallDps` | `long` | X | 실제 경과 시간 기준 DPS |
| `damagePercent` | `double` | O | 파티 피해 기여율 (%) |
| `bossHpPercent` | `double` | X | 전투 종료 시 보스 HP 비율 (%) |
| `critRate` | `double` | O | 치명타율 (%) |
| `healTotal` | `long` | X | 총 힐량 (없으면 0) |
| `isUploader` | `bool` | O | 이 기록을 업로드한 플레이어 여부 |
| `topSkills` | `SkillDps[]` | X | 피해 상위 스킬 목록 (최대 5개). §2.4 참조 |
| `buffUptime` | `BuffUptimeEntry[]` | X | 활성 버프 업타임 목록. §2.3 참조 |

#### 2.2 TimelineEntry 객체 (timeline 배열 원소)

| 필드 | 타입 | 필수 | 설명 |
|------|------|------|------|
| `t` | `int` | O | 전투 시작으로부터 N번째 초 |
| `players` | `TimelinePlayer[]` | O | 해당 초의 플레이어별 피해 |

**TimelinePlayer:**

| 필드 | 타입 | 필수 | 설명 |
|------|------|------|------|
| `entityId` | `int` | O | 엔티티 ID |
| `damage` | `long` | O | 해당 1초 동안의 피해량 |
| `dps` | `long` | O | 해당 시점 누적 DPS |

#### 2.3 BuffUptimeEntry 객체

`players[].buffUptime` 및 `bossDebuffs` 배열에서 공통으로 사용.

| 필드 | 타입 | 필수 | 설명 |
|------|------|------|------|
| `buffId` | `int` | O | 버프/디버프 코드 |
| `name` | `string` | O | 버프명 |
| `iconUrl` | `string` | X | 아이콘 URL |
| `uptimeSeconds` | `double` | O | 실제 지속 시간 (초) |
| `uptimePercent` | `double` | O | 전투 시간 대비 업타임 비율 (%) |
| `casterId` | `int` | X | 시전자 엔티티 ID (보스 디버프에서 사용) |

#### 2.4 SkillDps 객체 (topSkills 배열 원소)

| 필드 | 타입 | 필수 | 설명 |
|------|------|------|------|
| `name` | `string` | O | 스킬명 |
| `iconUrl` | `string` | X | 아이콘 URL |
| `skillType` | `string` | X | `"DMG"` / `"HEAL"` / `"CC"` |
| `specs` | `int[]` | X | 특화 코드 배열 |
| `totalDamage` | `long` | O | 스킬 총 피해량 |
| `percent` | `double` | O | 캐릭터 총 피해 대비 기여율 (%) |
| `dps` | `long` | O | 게임 시간 기준 스킬 DPS |
| `partyDps` | `long` | X | 파티 DPS 기준 스킬 기여 DPS |
| `wallDps` | `long` | X | 실제 시간 기준 스킬 DPS |
| `hitCount` | `int` | O | 총 적중 횟수 |
| `normalCount` | `int` | X | 일반 히트 횟수 |
| `critCount` | `int` | O | 치명타 횟수 |
| `backCount` | `int` | X | 백어택 횟수 |
| `hardHitCount` | `int` | X | 강타 횟수 |
| `perfectCount` | `int` | X | 퍼펙트 히트 횟수 |
| `multiHitCount` | `int` | X | 멀티히트 횟수 |
| `blockCount` | `int` | X | 차단당한 횟수 |
| `evadeCount` | `int` | X | 회피당한 횟수 |
| `minDamage` | `long` | X | 최소 피해량 |
| `maxDamage` | `long` | X | 최대 피해량 |
| `avgDamage` | `long` | X | 평균 피해량 |

### 응답

#### 성공 — 신규 세션 생성

```
HTTP/1.1 200 OK
```

```json
{
  "sessionId": 42,
  "merged": false
}
```

#### 성공 — 기존 세션에 병합

동일 전투를 다른 파티원이 이미 업로드한 경우. 병합 판별 기준:
- `|기존.timestamp - 신규.timestamp| ≤ 30초`
- `기존.target == 신규.target`
- 파티원 `(name, serverId)` 1명 이상 일치

```
HTTP/1.1 200 OK
```

```json
{
  "sessionId": 42,
  "merged": true
}
```

#### 에러

| 상태 코드 | 상황 | 응답 본문 |
|-----------|------|-----------|
| `400 Bad Request` | 필수 필드 누락, 타입 오류 | `{ "error": "players 필드는 필수입니다" }` |
| `400 Bad Request` | players 배열이 비어있음 | `{ "error": "최소 1명의 플레이어가 필요합니다" }` |
| `409 Conflict` | 같은 세션에 같은 업로더가 재업로드 | `{ "error": "동일 업로더의 중복 업로드입니다", "sessionId": 42 }` |

### 업로드 전체 예시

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
      "name": "검성유저",
      "jobCode": 0,
      "serverId": 2001,
      "combatScore": 87500,
      "combatPower": 45000,
      "totalDamage": 720000000,
      "dps": 3923705,
      "partyDps": 13079017,
      "wallDps": 3850000,
      "damagePercent": 30.0,
      "bossHpPercent": 0.0,
      "critRate": 35.5,
      "healTotal": 0,
      "isUploader": true,
      "topSkills": [
        {
          "name": "파멸의 일격",
          "iconUrl": "assets/icons/skill_12000001.png",
          "skillType": "DMG",
          "specs": [1, 2, 3],
          "totalDamage": 192240000,
          "percent": 26.7,
          "dps": 1047629,
          "partyDps": 3492097,
          "wallDps": 1027000,
          "hitCount": 42,
          "normalCount": 24,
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
          "name": "전투의 기운",
          "iconUrl": "assets/icons/buff_10100.png",
          "uptimeSeconds": 150.0,
          "uptimePercent": 81.7
        }
      ]
    },
    {
      "entityId": 789012,
      "name": "치유유저",
      "jobCode": 6,
      "serverId": 2001,
      "combatScore": 72000,
      "combatPower": 38000,
      "totalDamage": 180000000,
      "dps": 980926,
      "partyDps": 13079017,
      "wallDps": 960000,
      "damagePercent": 7.5,
      "bossHpPercent": 0.0,
      "critRate": 22.1,
      "healTotal": 450000000,
      "isUploader": false,
      "topSkills": [],
      "buffUptime": []
    }
  ],
  "timeline": [
    {
      "t": 0,
      "players": [
        { "entityId": 123456, "damage": 0, "dps": 0 },
        { "entityId": 789012, "damage": 0, "dps": 0 }
      ]
    },
    {
      "t": 1,
      "players": [
        { "entityId": 123456, "damage": 5200000, "dps": 5200000 },
        { "entityId": 789012, "damage": 1200000, "dps": 1200000 }
      ]
    },
    {
      "t": 2,
      "players": [
        { "entityId": 123456, "damage": 4800000, "dps": 5000000 },
        { "entityId": 789012, "damage": 900000, "dps": 1050000 }
      ]
    }
  ],
  "bossDebuffs": [
    {
      "buffId": 20500,
      "name": "방어력 감소",
      "iconUrl": "assets/icons/debuff_20500.png",
      "uptimeSeconds": 120.0,
      "uptimePercent": 65.4,
      "casterId": 123456
    }
  ]
}
```

---

## 3. GET /api/records/{sessionId}

전투 세션의 전체 상세 정보를 조회한다.

### 요청

```
GET /api/records/42
```

| 파라미터 | 위치 | 타입 | 필수 | 설명 |
|----------|------|------|------|------|
| `sessionId` | path | `int` | O | 서버가 부여한 세션 ID |

### 응답

```
HTTP/1.1 200 OK
```

```json
{
  "id": 42,
  "clientId": "a1b2c3d4",
  "timestamp": "2026-03-31T12:00:00Z",
  "elapsedSeconds": 183.5,
  "totalPartyDamage": 2400000000,
  "target": "카타람 군주",
  "targetMaxHp": 3200000000,
  "dungeonId": 310011,
  "dungeonName": "카타람 요새",
  "players": [
    {
      "characterName": "검성유저",
      "serverId": 2001,
      "serverName": "이스라펠",
      "jobCode": 0,
      "jobName": "검성",
      "combatPower": 45000,
      "combatScore": 87500,
      "totalDamage": 720000000,
      "dps": 3923705,
      "wallDps": 3850000,
      "damagePercent": 30.0,
      "critRate": 35.5,
      "healTotal": 0,
      "isUploader": true,
      "skills": [
        {
          "name": "파멸의 일격",
          "iconUrl": "assets/icons/skill_12000001.png",
          "skillType": "DMG",
          "specs": [1, 2, 3],
          "totalDamage": 192240000,
          "percent": 26.7,
          "dps": 1047629,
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
          "name": "전투의 기운",
          "iconUrl": "assets/icons/buff_10100.png",
          "uptimeSeconds": 150.0,
          "uptimePercent": 81.7
        }
      ]
    }
  ],
  "bossDebuffs": [
    {
      "buffId": 20500,
      "name": "방어력 감소",
      "iconUrl": "assets/icons/debuff_20500.png",
      "uptimeSeconds": 120.0,
      "uptimePercent": 65.4,
      "casterName": "검성유저"
    }
  ]
}
```

#### 에러

| 상태 코드 | 상황 |
|-----------|------|
| `404 Not Found` | 해당 sessionId가 존재하지 않음 |

---

## 4. GET /api/records/{sessionId}/timeline

DPS 타임라인 그래프 렌더링용 데이터를 조회한다.

### 요청

```
GET /api/records/42/timeline
```

| 파라미터 | 위치 | 타입 | 필수 | 설명 |
|----------|------|------|------|------|
| `sessionId` | path | `int` | O | 서버 세션 ID |

### 응답

```
HTTP/1.1 200 OK
```

```json
{
  "sessionId": 42,
  "elapsedSeconds": 183.5,
  "target": "카타람 군주",
  "players": [
    { "entityId": 123456, "name": "검성유저", "jobCode": 0 },
    { "entityId": 789012, "name": "치유유저", "jobCode": 6 }
  ],
  "timeline": [
    {
      "t": 0,
      "players": [
        { "entityId": 123456, "damage": 0, "dps": 0 },
        { "entityId": 789012, "damage": 0, "dps": 0 }
      ]
    },
    {
      "t": 1,
      "players": [
        { "entityId": 123456, "damage": 5200000, "dps": 5200000 },
        { "entityId": 789012, "damage": 1200000, "dps": 1200000 }
      ]
    }
  ]
}
```

#### 에러

| 상태 코드 | 상황 |
|-----------|------|
| `404 Not Found` | 해당 sessionId가 존재하지 않음 또는 타임라인 데이터 없음 |

---

## 5. GET /api/rankings

전투 기록 기반 랭킹을 조회한다. 각 전투 기록의 PlayerRecord가 독립적으로 랭킹에 진입한다.

### 요청

```
GET /api/rankings?dungeonId=310011&jobCode=0&period=weekly&page=1&pageSize=50
```

| 파라미터 | 위치 | 타입 | 필수 | 기본값 | 설명 |
|----------|------|------|------|--------|------|
| `dungeonId` | query | `int` | X | — | 던전 필터 |
| `target` | query | `string` | X | — | 보스 이름 필터 |
| `jobCode` | query | `int` | X | — | 직업 필터 (0-7) |
| `serverId` | query | `int` | X | — | 서버 필터 |
| `metric` | query | `string` | X | `dps` | 정렬 기준: `dps` \| `totalDamage` \| `critRate` |
| `period` | query | `string` | X | `all` | 기간: `all` \| `daily` \| `weekly` \| `monthly` |
| `page` | query | `int` | X | `1` | 페이지 번호 (1부터 시작) |
| `pageSize` | query | `int` | X | `50` | 페이지 크기 (최대 100) |

### 기간 필터 범위

| period | 범위 |
|--------|------|
| `daily` | 오늘 00:00 UTC ~ 현재 |
| `weekly` | 이번 주 월요일 00:00 UTC ~ 현재 |
| `monthly` | 이번 달 1일 00:00 UTC ~ 현재 |
| `all` | 전체 기간 |

### 응답

```
HTTP/1.1 200 OK
```

```json
{
  "total": 1024,
  "page": 1,
  "pageSize": 50,
  "items": [
    {
      "rank": 1,
      "sessionId": 42,
      "characterName": "검성유저",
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

## 6. GET /api/characters/{name}/{serverId}

캐릭터의 종합 통계와 최근 전투 기록을 조회한다.

### 요청

```
GET /api/characters/검성유저/2001
```

| 파라미터 | 위치 | 타입 | 필수 | 설명 |
|----------|------|------|------|------|
| `name` | path | `string` | O | 캐릭터 닉네임 (URL 인코딩 필요) |
| `serverId` | path | `int` | O | 서버 ID |

### 응답

```
HTTP/1.1 200 OK
```

```json
{
  "name": "검성유저",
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
      "name": "파멸의 일격",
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
      "critRate": 38.7,
      "elapsedSeconds": 183.5
    }
  ],
  "dpsHistory": [
    { "date": "2026-03-25", "avgDps": 3800000, "recordCount": 5 },
    { "date": "2026-03-26", "avgDps": 4100000, "recordCount": 3 }
  ]
}
```

#### 에러

| 상태 코드 | 상황 |
|-----------|------|
| `404 Not Found` | 해당 캐릭터가 존재하지 않음 |

---

## 7. GET /api/dungeons/{dungeonId}/stats

특정 던전의 종합 통계를 조회한다.

### 요청

```
GET /api/dungeons/310011/stats
```

| 파라미터 | 위치 | 타입 | 필수 | 설명 |
|----------|------|------|------|------|
| `dungeonId` | path | `int` | O | 던전 ID |

### 응답

```
HTTP/1.1 200 OK
```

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
    {
      "name": "카타람 군주",
      "recordCount": 842,
      "avgClearTime": 187.3,
      "avgPartyDps": 11500000
    }
  ]
}
```

#### 에러

| 상태 코드 | 상황 |
|-----------|------|
| `404 Not Found` | 해당 던전의 기록이 없음 |

---

## 8. GET /api/search

캐릭터 이름으로 검색한다. 자동완성 용도.

### 요청

```
GET /api/search?q=검성
```

| 파라미터 | 위치 | 타입 | 필수 | 설명 |
|----------|------|------|------|------|
| `q` | query | `string` | O | 검색어 (최소 2자) |
| `limit` | query | `int` | X | 결과 수 제한 (기본 10, 최대 20) |

### 응답

```
HTTP/1.1 200 OK
```

```json
{
  "characters": [
    {
      "name": "검성유저",
      "serverId": 2001,
      "serverName": "이스라펠",
      "jobCode": 0,
      "jobName": "검성",
      "combatPower": 48000,
      "totalRecords": 47
    },
    {
      "name": "검성마스터",
      "serverId": 1001,
      "serverName": "시엘",
      "jobCode": 0,
      "jobName": "검성",
      "combatPower": 52000,
      "totalRecords": 123
    }
  ]
}
```

#### 에러

| 상태 코드 | 상황 |
|-----------|------|
| `400 Bad Request` | 검색어가 2자 미만 |

---

## 9. 공통 데이터 타입 정의

### 9.1 타입 매핑 (.NET ↔ JSON)

| .NET 타입 | JSON 타입 | 범위 | 비고 |
|-----------|-----------|------|------|
| `int` | `number` | -2,147,483,648 ~ 2,147,483,647 | 일반 정수 |
| `long` | `number` | -9.2E+18 ~ 9.2E+18 | 피해량, DPS 등 큰 수치 |
| `double` | `number` | 부동소수점 | 비율(%), 시간(초) |
| `bool` | `boolean` | `true`/`false` | |
| `string` | `string` | | UTF-8 |
| `DateTime` | `string` | ISO 8601 | `"2026-03-31T12:00:00Z"` |
| `int?` | `number` \| `null` | | 선택 필드 |

### 9.2 null 처리 규칙

- 선택 필드가 `null`이면 JSON에서 **키 자체를 생략**해도 무방
- 숫자 타입의 `null`은 서버에서 `0`으로 처리
- 배열 타입의 `null`은 서버에서 빈 배열(`[]`)로 처리

---

## 10. 에러 응답

모든 에러 응답은 동일한 형식을 따른다.

```json
{
  "error": "사람이 읽을 수 있는 에러 메시지"
}
```

### HTTP 상태 코드 정리

| 코드 | 의미 | 사용 상황 |
|------|------|-----------|
| `200 OK` | 성공 | 모든 성공 응답 |
| `400 Bad Request` | 잘못된 요청 | 필수 필드 누락, 타입 오류, 검증 실패 |
| `404 Not Found` | 리소스 없음 | 존재하지 않는 세션/캐릭터/던전 |
| `409 Conflict` | 충돌 | 동일 업로더의 중복 업로드 |
| `500 Internal Server Error` | 서버 오류 | 예기치 않은 서버 내부 오류 |

---

## 11. 부록: 코드 매핑 테이블

### 11.1 직업 코드 (JobCode)

| 값 | 직업명 (한국어) | 영문 |
|----|----------------|------|
| `0` | 검성 | Warrior |
| `1` | 궁성 | Archer |
| `2` | 마도성 | Sorcerer |
| `3` | 살성 | Assassin |
| `4` | 수호성 | Guardian |
| `5` | 정령성 | Ranger |
| `6` | 치유성 | Cleric |
| `7` | 호법성 | Mage |
| `-1` | 미확인 | Unknown |

### 11.2 서버 ID (ServerId)

#### PvE 서버

| ServerId | 서버명 |
|----------|--------|
| `2001` | 이스라펠 |
| `2002` | 지켈 |
| `2003` | 트리니엘 |
| `2004` ~ `2021` | 기타 PvE 서버 |

#### PvP 서버

| ServerId | 서버명 |
|----------|--------|
| `1001` | 시엘 |
| `1002` | 네자칸 |
| `1003` | 바이젤 |
| `1004` ~ `1021` | 기타 PvP 서버 |

### 11.3 스킬 타입 (SkillType)

| 값 | 설명 |
|----|------|
| `"DMG"` | 공격 스킬 |
| `"HEAL"` | 힐 스킬 |
| `"CC"` | CC / 보조 스킬 |

### 11.4 피해 관련 참고 수치 범위

| 필드 | 일반적 범위 | 비고 |
|------|------------|------|
| `dps` | 100,000 ~ 10,000,000 | 직업/장비에 따라 큰 차이 |
| `totalDamage` | 1,000,000 ~ 5,000,000,000 | 전투 시간에 비례 |
| `critRate` | 0.0 ~ 100.0 | % 단위 |
| `damagePercent` | 0.0 ~ 100.0 | 파티 내 기여율 % |
| `elapsedSeconds` | 10.0 ~ 600.0 | 보스 전투 기준 |
| `combatPower` | 10,000 ~ 100,000 | 장비 수준 |
| `combatScore` | 30,000 ~ 150,000 | Plaync 기반 점수 |
