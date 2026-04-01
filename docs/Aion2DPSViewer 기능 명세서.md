# Aion2DPSViewer 기능 명세서

> **목적:** 통계 사이트(ASP.NET) PRD 및 API 설계 참고용  
> **작성일:** 2026-03-31  
> **버전:** 1.0

---

## 목차

1. [프로젝트 개요](#1-프로젝트-개요)
2. [패킷 수집 파이프라인](#2-패킷-수집-파이프라인)
3. [캐릭터 데이터 명세](#3-캐릭터-데이터-명세)
4. [전투 기록 데이터 명세](#4-전투-기록-데이터-명세)
5. [스킬 데이터 명세](#5-스킬-데이터-명세)
6. [버프/디버프 데이터 명세](#6-버프디버프-데이터-명세)
7. [전투 세션 생명주기](#7-전투-세션-생명주기)
8. [DPS 계산 로직](#8-dps-계산-로직)
9. [데이터 저장 포맷](#9-데이터-저장-포맷)
10. [API 설계 참고 데이터 구조](#10-api-설계-참고-데이터-구조)

---

## 1. 프로젝트 개요

**Aion2DPSViewer**는 MMORPG *아이온2* 클라이언트가 서버와 주고받는 네트워크 패킷을 실시간으로 캡처하여 파티 DPS(초당 피해량) 정보를 오버레이로 표시하는 PC 클라이언트 프로그램이다.

### 기술 스택

| 컴포넌트 | 기술 |
|---|---|
| 런타임 | .NET Framework 4.8 |
| UI | WinForms + WebView2 (HTML/CSS/JS 오버레이) |
| 패킷 캡처 | Npcap + SharpPcap + PacketDotNet |
| 패킷 압축 해제 | LZ4 |
| JS 연산 엔진 | Jint (전투력 점수 계산식 실행) |

### 전체 데이터 흐름

```
게임 클라이언트 ↔ 게임 서버 (TCP)
        ↓
  [Npcap 미러링]
        ↓
  PacketSniffer
        ↓
  TcpReassembler  (TCP 세그먼트 재조합)
        ↓
  StreamProcessor  (LZ4 압축 해제, Varint 디코딩)
        ↓
  PacketDispatcher  (패킷 타입별 라우팅)
        ↓
  DpsMeter  (피해 누적, DPS 계산)
        ↓
  CombatRecordStore  (세션 저장 → JSON)
        ↓
  WebBridge → WebView2 → 오버레이 HTML
```

---

## 2. 패킷 수집 파이프라인

### 2.1 처리하는 패킷 타입

| 패킷 태그 (hex) | 설명 |
|---|---|
| `04 38` | 즉시 피해 (Direct Damage) |
| `05 38` | 지속 피해 / 도트 (Damage over Time) |
| `42 38` / `43 38` | 전투 스탯 |
| `33 8D` | 엔티티 제거 (퇴장/사망) |
| `40 38` | 몬스터 스폰 + 정보 |
| `51 36` | 자신(Self) 플레이어 정보 |
| `44 36` | 타 플레이어 정보 |
| `06 00 36` (magic) | 파티 관리 패킷 |

### 2.2 파티 패킷 서브타입

| 서브타입 | 설명 |
|---|---|
| `01 97` | 파티 목록 초기화 |
| `02 97` | 파티 정보 업데이트 |
| `04 97` | 던전 퇴장 |
| `07 97` | 파티 요청 |
| `0B 97` | 파티 수락 |
| `1D 97` | 파티원 탈퇴 |

### 2.3 피해 패킷 파싱 상세

피해 패킷(`04 38`)의 바이트 구조:

```
[varint: message_len]        패킷 전체 길이
[byte: 0x04]
[byte: 0x38]                 피해 패킷 마커
[varint: target_id]          피해를 받은 엔티티 ID
[varint: category_flags]     비트 0-3: 피해 카테고리 (4-7 = 일반 피해)
[varint: skip]               예약 필드
[varint: actor_id]           피해를 준 엔티티 ID
[4 bytes: skill_code_raw]    스킬 코드 (SkillDatabase 조회 필요)
[varint: damage_type]        피해 유형 (물리/마법 등)
[byte: hit_flags]            피해 수식어 비트마스크
[varint: base_damage]        기본 피해량
[optional: multi_hit_data]   멀티히트 추가 피해
[optional: heal_marker]      힐 포함 여부
[varint: heal_amount]        힐량
```

### 2.4 피해 플래그(hit_flags) 비트 정의

| 비트 | 상수값 | 의미 |
|---|---|---|
| bit 0 | `0x0001` | 백어택 (뒤에서 공격) |
| bit 1-2 | `0x0002-0x0006` | 방어/차단/패리 |
| bit 3 | `0x0008` | 퍼펙트 히트 |
| bit 4 | `0x0010` | 강타 (Hard Hit) |
| bit 8 | `0x0100` | 치명타 (Critical Hit) |

---

## 3. 캐릭터 데이터 명세

### 3.1 직업(Job) 코드 매핑

| JobCode | 직업명 | 비고 |
|---|---|---|
| `0` | 검성 | Warrior |
| `1` | 궁성 | Archer |
| `2` | 마도성 | Sorcerer |
| `3` | 살성 | Assassin |
| `4` | 수호성 | Guardian |
| `5` | 정령성 | Ranger |
| `6` | 치유성 | Cleric |
| `7` | 호법성 | Mage |
| `-1` | 미확인 | 파티 패킷 미수신 시 |

### 3.2 서버(Server) ID 매핑

#### NPC 서버 (PvE)

| ServerId | 서버명 |
|---|---|
| 2001 | 이스라펠 |
| 2002 | 지켈 |
| 2003 | 트리니엘 |
| ... | ... |
| 2021 | (기타 NPC 서버) |

#### PvP 서버

| ServerId | 서버명 |
|---|---|
| 1001 | 시엘 |
| 1002 | 네자칸 |
| 1003 | 바이젤 |
| ... | ... |
| 1021 | (기타 PvP 서버) |

### 3.3 PartyMember (파티 패킷에서 수집)

파티 패킷 수신 시 확정되는 필드. 전투 기록에서 플레이어를 식별하는 기준 데이터.

| 필드 | 타입 | 설명 |
|---|---|---|
| `CharacterId` | `uint` | 게임 내 캐릭터 고유 ID |
| `ServerId` | `int` | 서버 코드 (1001-2021) |
| `ServerName` | `string` | 서버명 (ServerMap 참조) |
| `Nickname` | `string` | 캐릭터 닉네임 |
| `JobCode` | `int` | 직업 코드 (0-7) |
| `JobName` | `string` | 직업명 |
| `Level` | `int` | 캐릭터 레벨 |
| `CombatPower` | `int` | 전투력 수치 |

### 3.4 ActorStats (전투 중 실시간 누적 데이터)

전투가 시작되고 피해 패킷을 처리하면서 엔진이 내부적으로 누적하는 구조체.

| 필드 | 타입 | 설명 |
|---|---|---|
| `EntityId` | `int` | 현재 세션의 엔티티 ID (매 로그인마다 변동) |
| `Name` | `string` | 캐릭터명 |
| `WhitelistKey` | `string` | `"{Name}:{ServerId}"` 형식의 캐릭터 식별 키 |
| `IsPlayer` | `bool` | 플레이어(true) vs NPC/소환수(false) |
| `ServerId` | `int` | 서버 ID |
| `JobCode` | `int` | 직업 코드 |
| `CombatScore` | `int` | Plaync API로 조회한 전투력 점수 |
| `CombatPower` | `int` | 파티 패킷에서 수집한 전투력 |
| `TotalDamage` | `long` | 전투 총 피해량 (누적) |
| `HitCount` | `int` | 총 적중 횟수 |
| `CritCount` | `int` | 치명타 적중 횟수 |
| `HealTotal` | `long` | 총 힐량 (누적) |
| `FirstHit` | `DateTime` | 첫 번째 피해 시각 (전투 시작 기준) |
| `LastHit` | `DateTime` | 마지막 피해 시각 |
| `Skills` | `Dictionary<int, SkillDamage>` | 스킬별 피해 통계 |

> **식별 키 설계 노트:** `EntityId`는 세션마다 달라지므로 캐릭터 식별에 사용 불가. API 설계 시 `WhitelistKey` (`"{Name}:{ServerId}"`) 또는 `(Name, ServerId)` 복합 키를 사용해야 한다.

### 3.5 CombatScore (Plaync API 연동 데이터)

Plaync API에서 별도로 조회하여 캐릭터에 붙이는 외부 데이터.

| 필드 | 타입 | 설명 |
|---|---|---|
| `Score` | `int` | 계산된 전투력 점수 |
| `CombatPower` | `int` | Plaync 프로필의 전투력 |
| `ClassName` | `string` | 직업명 |
| `DpSkills` | `List<DpSkillInfo>` | 습득한 DP 스킬 목록 |
| `SkillIcons` | `Dictionary<int, string>` | 스킬 ID → 아이콘 URL |
| `HasJonggul` | `bool` | 특정 칭호 보유 여부 |
| `HasNaked` | `bool` | 특정 칭호 보유 여부 |

---

## 4. 전투 기록 데이터 명세

### 4.1 CombatRecord (전투 세션 전체 기록)

하나의 전투 세션(던전 1보스 처치 등)에 해당하는 최상위 기록 단위.

| 필드 | 타입 | 설명 |
|---|---|---|
| `Id` | `string` | 8자리 hex 고유 세션 ID |
| `Timestamp` | `DateTime` | 전투 시작 시각 (UTC) |
| `ElapsedSeconds` | `double` | 전투 지속 시간 (게임 서버 기준 초) |
| `TotalPartyDamage` | `long` | 파티 전체 누적 피해량 |
| `Target` | `string` | 공격 대상(보스) 이름 |
| `TargetMaxHp` | `long` | 보스 최대 HP |
| `Players` | `List<ActorDps>` | 플레이어별 DPS 요약 |
| `Timeline` | `List<TimelineEntry>?` | 초 단위 DPS 타임라인 |
| `HitLog` | `List<HitLogEntry>?` | 개별 타격 로그 전체 |
| `BossDebuffs` | `List<BuffUptimeEntry>?` | 보스에게 적용된 디버프 현황 |
| `DungeonId` | `int?` | 던전 ID (던전 전투 시) |

### 4.2 ActorDps (플레이어 1인 DPS 요약)

`CombatRecord.Players` 및 실시간 스냅샷에서 사용되는 플레이어 1인의 통계.

#### 캐릭터 식별 정보

| 필드 | 타입 | 설명 |
|---|---|---|
| `EntityId` | `int` | 세션 내 엔티티 ID |
| `Name` | `string` | 캐릭터명 |
| `JobCode` | `int` | 직업 코드 (0-7, -1=미확인) |
| `ServerId` | `int` | 서버 ID |
| `CombatScore` | `int` | Plaync 기반 전투력 점수 |
| `CombatPower` | `int` | 파티 패킷 전투력 |

#### 피해 통계

| 필드 | 타입 | 설명 |
|---|---|---|
| `TotalDamage` | `long` | 전투 총 피해량 |
| `Dps` | `long` | 게임 시간 기준 DPS (`TotalDamage / ElapsedSeconds`) |
| `PartyDps` | `long` | 파티 전체 DPS (참고용) |
| `WallDps` | `long` | 실제 경과 시간 기준 DPS |
| `DamagePercent` | `double` | 파티 피해 기여율 (%) |
| `BossHpPercent` | `double` | 현재 보스 HP 비율 (%) |
| `CritRate` | `double` | 치명타율 (%) |

#### 힐 통계

| 필드 | 타입 | 설명 |
|---|---|---|
| `HealTotal` | `long` | 전투 중 총 힐량 |

#### 메타 정보

| 필드 | 타입 | 설명 |
|---|---|---|
| `IsUploader` | `bool` | 이 기록을 업로드한 플레이어 여부 |
| `TopSkills` | `List<SkillDps>?` | 피해 상위 스킬 목록 (최대 5개) |
| `BuffUptime` | `List<BuffUptimeEntry>?` | 활성 버프 업타임 목록 |

### 4.3 HitLogEntry (개별 타격 로그)

전투 중 발생한 모든 개별 타격을 기록. 재생 및 심층 분석에 사용.

| 필드 | 타입 | 설명 |
|---|---|---|
| `T` | `double` | 전투 시작으로부터 경과 시간 (초) |
| `EntityId` | `int` | 공격자 엔티티 ID |
| `SkillName` | `string` | 스킬명 |
| `SkillIcon` | `string?` | 스킬 아이콘 URL |
| `SkillType` | `string?` | 스킬 유형 (`DMG`, `HEAL`, `CC` 등) |
| `Damage` | `int` | 피해량 (0이면 회피) |
| `Flags` | `uint` | 히트 플래그 비트마스크 (§2.4 참조) |

### 4.4 TimelineEntry (초별 DPS 타임라인)

전투를 1초 단위로 슬라이싱한 DPS 기록. 그래프 렌더링에 사용.

| 필드 | 타입 | 설명 |
|---|---|---|
| `T` | `int` | 전투 시작으로부터 N번째 초 |
| `Players` | `List<TimelinePlayer>` | 해당 초의 플레이어별 피해 |

**TimelinePlayer:**

| 필드 | 타입 | 설명 |
|---|---|---|
| `EntityId` | `int` | 엔티티 ID |
| `Damage` | `long` | 해당 1초 동안의 피해량 |
| `Dps` | `long` | 해당 시점 누적 DPS |

---

## 5. 스킬 데이터 명세

### 5.1 SkillDamage (스킬별 피해 통계 - 내부 누적용)

`ActorStats.Skills` 딕셔너리의 값. 스킬 코드를 키로 사용.

| 필드 | 타입 | 설명 |
|---|---|---|
| `SkillCode` | `int` | 스킬 코드 (게임 내부 ID) |
| `SkillName` | `string` | 스킬명 |
| `Specs` | `int[]?` | 특화 코드 배열 (1-5, §5.3 참조) |
| `TotalDamage` | `long` | 스킬 누적 총 피해량 |
| `HitCount` | `int` | 총 적중 횟수 |
| `NormalCount` | `int` | 일반 히트 횟수 |
| `CritCount` | `int` | 치명타 횟수 |
| `BackCount` | `int` | 백어택 횟수 |
| `HardHitCount` | `int` | 강타 횟수 |
| `PerfectCount` | `int` | 퍼펙트 히트 횟수 |
| `MultiHitCount` | `int` | 멀티히트 횟수 |
| `BlockCount` | `int` | 차단당한 횟수 |
| `EvadeCount` | `int` | 회피당한 횟수 (Damage = 0) |
| `MinDamage` | `long` | 최소 피해량 |
| `MaxDamage` | `long` | 최대 피해량 |

### 5.2 SkillDps (스킬 DPS 출력용)

`ActorDps.TopSkills`에 사용되는 계산 완료된 스킬 통계. API 응답에 직접 포함될 구조.

| 필드 | 타입 | 설명 |
|---|---|---|
| `Name` | `string` | 스킬명 |
| `IconUrl` | `string` | 아이콘 URL |
| `SkillType` | `string?` | 스킬 유형 (`DMG`, `HEAL`, `CC`) |
| `Specs` | `int[]?` | 특화 코드 배열 |
| `TotalDamage` | `long` | 스킬 총 피해량 |
| `Percent` | `double` | 캐릭터 총 피해 대비 스킬 기여율 (%) |
| `Dps` | `long` | 게임 시간 기준 스킬 DPS |
| `PartyDps` | `long` | 파티 DPS 기준 스킬 기여 DPS |
| `WallDps` | `long` | 실제 시간 기준 스킬 DPS |
| `HitCount` | `int` | 총 적중 횟수 |
| `NormalCount` | `int` | 일반 히트 횟수 |
| `CritCount` | `int` | 치명타 횟수 |
| `BackCount` | `int` | 백어택 횟수 |
| `HardHitCount` | `int` | 강타 횟수 |
| `PerfectCount` | `int` | 퍼펙트 히트 횟수 |
| `MultiHitCount` | `int` | 멀티히트 횟수 |
| `BlockCount` | `int` | 차단당한 횟수 |
| `EvadeCount` | `int` | 회피당한 횟수 |
| `MinDamage` | `long` | 최소 피해량 |
| `MaxDamage` | `long` | 최대 피해량 |
| `AvgDamage` | `long` | 평균 피해량 (`TotalDamage / HitCount`) |

### 5.3 스킬 코드 구조

스킬 코드는 게임의 내부 정수 ID로 다음 규칙을 따른다.

#### 범위 정의

| 범위 | 설명 |
|---|---|
| `11,000,000 – 20,000,000` | DPS 스킬 (공격 주체) |
| `1,000,000 – 10,000,000` | CC / 보조 스킬 |
| `100,000 – 200,000` | 기본 공격 |
| `29,000,000 – 30,000,000` | 특수 스킬 |

#### 특화(Specialization) 인코딩

스킬 특화 선택이 스킬 코드 내 오프셋으로 인코딩된다.

```
기본 스킬 코드: 12,000,000
특화 적용 예시: 12,001,234 → specs = [1, 2, 3, 4]
```

- 기본 코드(divide by 10000 * 10000)로 스킬을 정규화
- 나머지 오프셋에서 4자리 특화 코드 추출
- 스킬 DB 조회 시 기본 코드로 매핑

### 5.4 skills_db.json 스키마

```json
{
  "12000001": {
    "name": "스킬명",
    "icon": "assets/icons/skill_12000001.png",
    "type": "DMG",
    "job": "검성"
  }
}
```

| 필드 | 타입 | 설명 |
|---|---|---|
| key | `string` | 스킬 코드 (정규화된 기본 코드) |
| `name` | `string` | 스킬명 (한국어) |
| `icon` | `string` | 아이콘 리소스 경로 |
| `type` | `string` | `DMG` / `HEAL` / `CC` |
| `job` | `string` | 해당 직업명 |

---

## 6. 버프/디버프 데이터 명세

### 6.1 BuffUptimeEntry

플레이어 버프 또는 보스 디버프의 업타임 통계.

| 필드 | 타입 | 설명 |
|---|---|---|
| `BuffId` | `int` | 버프/디버프 코드 |
| `Name` | `string` | 버프명 |
| `IconUrl` | `string` | 아이콘 URL |
| `UptimeSeconds` | `double` | 실제 지속 시간 (초) |
| `UptimePercent` | `double` | 전투 시간 대비 업타임 비율 (%) |
| `CasterId` | `int` | 시전자 엔티티 ID |

### 6.2 buffs_ko.json 스키마

```json
{
  "10100": {
    "name": "버프명",
    "desc": "버프 설명"
  }
}
```

---

## 7. 전투 세션 생명주기

### 7.1 상태 전이

```
[대기 상태]
    │
    │ 보스에게 첫 피해 발생
    ▼
[전투 활성 상태]  ──── 200ms 틱마다 DPS 계산 & 스냅샷 발행
    │
    │ 3초간 피해 없음 OR 대상 사망
    ▼
[전투 종료 → CombatRecord 저장]
    │
    │ 초기화
    ▼
[대기 상태]
```

### 7.2 엔티티 처리 규칙

- **소환수:** `_summons` 딕셔너리로 소환수 엔티티 ID → 주인 엔티티 ID 매핑. 소환수 피해는 주인에게 귀속.
- **파티원 식별:** 화이트리스트(`"{Name}:{ServerId}"`)에 등록된 파티원은 전투 초기화 후에도 유지.
- **엔티티명 캐시:** LRU 캐시 (최대 20개). 자신(Self) 엔티티는 영구 유지.

### 7.3 보스 HP 보정 (이모리온 보스)

일부 보스는 패킷 HP와 실제 HP 간 스케일 차이가 존재한다.

| 패킷 HP | 실제 HP |
|---|---|
| 22.2M | 32.2M |
| 60.75M | 85.1M |

UI 및 저장 시 보정된 HP 백분율을 사용.

---

## 8. DPS 계산 로직

### 8.1 기본 DPS 지표

```
DPS = TotalDamage / ElapsedSeconds
WallDPS = TotalDamage / WallElapsedSeconds
DamagePercent = PlayerDamage / TotalPartyDamage × 100
CritRate = CritCount / HitCount × 100
AvgDamage = TotalDamage / HitCount
```

### 8.2 시간 기준 구분

| 지표 | 시간 기준 | 설명 |
|---|---|---|
| `Dps` | `ElapsedSeconds` | 게임 서버 리포트 기준 DPS |
| `WallDps` | `WallElapsedSeconds` | 실제 경과 시간 기준 DPS |

- `ElapsedSeconds`: 게임 서버가 패킷에 포함하는 전투 경과 시간
- `WallElapsedSeconds`: 클라이언트 로컬 타이머 기준 실제 경과 시간
- 랙/지연이 있을 경우 두 값이 달라질 수 있음

### 8.3 틱 타이머 (200ms 간격)

DpsMeter는 200ms마다 다음을 수행:

1. 경과 시간 계산
2. 전체 파티 피해량 합산
3. 보스 HP 백분율 갱신
4. 플레이어별 DPS 계산
5. 상위 5개 스킬 SkillDps 생성
6. 버프 업타임 계산
7. TimelineEntry 생성 (1초 단위 슬라이싱)
8. DpsSnapshot 이벤트 발행 → WebBridge → 오버레이 갱신

---

## 9. 데이터 저장 포맷

### 9.1 저장 위치

```
%APPDATA%\Aion2Info\
├── app_settings.json           # 사용자 설정
├── window_state.json           # 창 위치/크기
├── combat_records.json         # 전투 기록 배열
├── calc_js_cache.js            # 전투력 계산 스크립트 캐시
├── formula_cache.json          # 전투력 계산식 캐시
├── skill_priorities_cache.json # DP 스킬 우선순위 캐시
└── error.log                   # 오류 로그
```

### 9.2 combat_records.json 구조

```json
[
  {
    "id": "a1b2c3d4",
    "timestamp": "2026-03-31T12:00:00Z",
    "elapsedSeconds": 183.5,
    "totalPartyDamage": 2400000000,
    "target": "카타람 군주",
    "targetMaxHp": 3200000000,
    "dungeonId": 310011,
    "players": [ /* ActorDps 배열 */ ],
    "timeline": [ /* TimelineEntry 배열 */ ],
    "hitLog": [ /* HitLogEntry 배열 */ ],
    "bossDebuffs": [ /* BuffUptimeEntry 배열 */ ]
  }
]
```

### 9.3 WebBridge 실시간 JSON 이벤트

WebView2로 전송하는 실시간 업데이트 이벤트:

```json
{
  "type": "dps-update",
  "data": {
    "elapsedSeconds": 123.45,
    "wallElapsedSeconds": 125.60,
    "totalPartyDamage": 1500000000,
    "target": {
      "name": "카타람 군주",
      "maxHp": 3200000000,
      "currentHp": 1600000000,
      "totalDamageReceived": 1600000000,
      "isBoss": true,
      "debuffs": []
    },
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
        "partyDps": 12166000,
        "wallDps": 3580000,
        "damagePercent": 30.0,
        "bossHpPercent": 50.0,
        "critRate": 35.5,
        "healTotal": 0,
        "isUploader": true,
        "topSkills": [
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
            "minDamage": 2400000,
            "maxDamage": 4100000,
            "avgDamage": 2857142
          }
        ],
        "buffUptime": []
      }
    ]
  }
}
```

---

## 10. API 설계 참고 데이터 구조

통계 사이트 ASP.NET API 설계 시 참고할 엔드포인트 및 데이터 구조 제안.

### 10.1 업로드 API

**`POST /api/records`**

클라이언트가 전투 종료 후 `CombatRecord`를 서버로 전송. `IsUploader: true`인 플레이어의 클라이언트가 전송.

```json
{
  "id": "a1b2c3d4",
  "timestamp": "2026-03-31T12:00:00Z",
  "elapsedSeconds": 183.5,
  "totalPartyDamage": 2400000000,
  "target": "카타람 군주",
  "targetMaxHp": 3200000000,
  "dungeonId": 310011,
  "players": [ /* ActorDps 배열 */ ],
  "timeline": [ /* TimelineEntry 배열, 선택적 */ ],
  "hitLog": [ /* HitLogEntry 배열, 선택적 */ ],
  "bossDebuffs": [ /* BuffUptimeEntry 배열 */ ]
}
```

### 10.2 랭킹 API

**`GET /api/rankings`**

쿼리 파라미터:

| 파라미터 | 타입 | 설명 |
|---|---|---|
| `dungeonId` | `int?` | 던전 필터 |
| `jobCode` | `int?` | 직업 필터 (0-7) |
| `serverId` | `int?` | 서버 필터 |
| `metric` | `string` | `dps` \| `totalDamage` \| `critRate` |
| `period` | `string` | `daily` \| `weekly` \| `all` |
| `page` | `int` | 페이지 번호 |
| `pageSize` | `int` | 페이지 크기 |

응답 예시:

```json
{
  "total": 1024,
  "page": 1,
  "items": [
    {
      "rank": 1,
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
      "recordId": "a1b2c3d4",
      "timestamp": "2026-03-31T12:00:00Z"
    }
  ]
}
```

### 10.3 캐릭터 통계 API

**`GET /api/characters/{name}/{serverId}/stats`**

응답:

```json
{
  "name": "플레이어명",
  "serverId": 2001,
  "serverName": "이스라펠",
  "jobCode": 0,
  "jobName": "검성",
  "totalRecords": 47,
  "avgDps": 4100000,
  "maxDps": 5200000,
  "avgCritRate": 36.5,
  "avgDamagePercent": 31.2,
  "favoriteSkills": [ /* SkillDps 배열 */ ],
  "recentRecords": [ /* CombatRecord 요약 배열 */ ]
}
```

### 10.4 전투 기록 상세 API

**`GET /api/records/{id}`**

전체 `CombatRecord` 반환 (Timeline, HitLog 포함).

**`GET /api/records/{id}/timeline`**

Timeline만 반환. 그래프 렌더링용.

**`GET /api/records/{id}/skills`**

플레이어별 스킬 상세 통계 반환.

### 10.5 던전별 통계 API

**`GET /api/dungeons/{dungeonId}/stats`**

```json
{
  "dungeonId": 310011,
  "dungeonName": "던전명",
  "totalRuns": 842,
  "avgClearTime": 187.3,
  "avgPartyDps": 11500000,
  "topRecords": [ /* 상위 CombatRecord 요약 */ ],
  "jobDistribution": {
    "0": 0.22,
    "1": 0.15,
    "2": 0.18
  }
}
```

---

## 부록: 주요 파일 위치

| 파일 / 경로 | 설명 |
|---|---|
| `Dps/DpsMeter.cs` | DPS 계산 엔진 핵심 |
| `Dps/ActorStats.cs` | 플레이어 실시간 누적 데이터 모델 |
| `Dps/ActorDps.cs` | 플레이어 DPS 스냅샷 모델 |
| `Dps/SkillDamage.cs` | 스킬별 피해 통계 모델 |
| `Dps/SkillDps.cs` | 스킬 DPS 출력 모델 |
| `Dps/CombatRecord.cs` | 전투 세션 전체 기록 모델 |
| `Dps/HitLogEntry.cs` | 개별 타격 로그 모델 |
| `Dps/TimelineEntry.cs` | 초별 DPS 타임라인 모델 |
| `Dps/BuffUptimeEntry.cs` | 버프 업타임 모델 |
| `Dps/CombatRecordStore.cs` | 기록 저장/로드 레이어 |
| `Dps/SkillDatabase.cs` | 스킬/몬스터/버프 DB |
| `Packet/PacketDispatcher.cs` | 패킷 파싱 핵심 |
| `Packet/PartyStreamParser.cs` | 파티 패킷 파싱 |
| `Packet/ServerMap.cs` | 서버 ID ↔ 이름 매핑 |
| `Packet/DungeonMap.cs` | 던전 ID ↔ 이름 매핑 |
| `Resources/skills_db.json` | 스킬 메타데이터 DB |
| `Resources/buffs_ko.json` | 버프명 DB |
| `Resources/mobs.json` | 몬스터/보스 DB |

## 문서구성요약                                           
### 총 10개 섹션으로 구성했습니다:
1. 프로젝트 개요 — 기술 스택, 전체 데이터 흐름 다이어그램
2. 패킷 수집 파이프라인 — 처리하는 패킷 타입 목록, 피해 패킷 바이트 구조, 히트 플래그 비트 정의
3. 캐릭터 데이터 명세 — JobCode 매핑, ServerId 매핑, PartyMember / ActorStats / CombatScore 모든 필드 명세
4. 전투 기록 데이터 명세 — CombatRecord, ActorDps, HitLogEntry, TimelineEntry 전 필드
5. 스킬 데이터 명세 — SkillDamage, SkillDps, 스킬 코드 범위, 특화 인코딩 규칙
6. 버프/디버프 데이터 명세 — BuffUptimeEntry, buffs_ko.json 스키마
7. 전투 세션 생명주기 — 상태 전이도, 소환수/파티원 처리 규칙, 보스 HP 보정
8. DPS 계산 로직 — 계산식 전체, 게임 시간 vs 실제 시간 구분
9. 데이터 저장 포맷 — 로컬 JSON 구조, WebBridge 실시간 이벤트 포맷
10. API 설계 참고 — 업로드, 랭킹, 캐릭터 통계, 전투 상세, 던전 통계 엔드포인트 예시

## API 설계 핵심 주의사항: EntityId는 매 세션마다 달라지므로 캐릭터 식별 키는 반드시 "{Name}:{ServerId}" 복합 키를 사용해야 합니다. (§3.3에 명시)