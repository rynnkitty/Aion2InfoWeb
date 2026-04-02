# 프로젝트 로드맵 — Aion2Info

## 개요

- **목표:** Aion2DPSViewer 클라이언트가 수집한 전투 데이터를 Web API로 수집하고, FFLogs 스타일의 랭킹/통계 웹사이트를 제공한다.
- **전체 예상 기간:** 8주 (4 Phase, 각 Phase 2주 스프린트)
- **현재 진행 단계:** Phase 0 준비 완료 (PRD 작성 완료)
- **팀 규모 가정:** 소규모 2~3명 (풀스택 1~2명 + 프론트 1명)

## 진행 상태 범례

- ✅ 완료
- 🔄 진행 중
- 📋 예정
- ⏸️ 보류

---

## 프로젝트 현황 대시보드

| 항목 | 상태 |
|------|------|
| 전체 진행률 | 75% (Sprint 6/8 완료) |
| 현재 Phase | Phase 3 완료 (Sprint 6 완료) |
| 다음 마일스톤 | Sprint 7 — 성능 최적화 + 반응형 디자인 |
| 예상 MVP 완료 | Phase 3 종료 시점 (6주차) |

---

## 기술 아키텍처 결정 사항

| 결정 | 선택 | 이유 |
|------|------|------|
| 백엔드 프레임워크 | ASP.NET Core 8.0 (Minimal API + Razor Pages) | PRD 명시. Minimal API로 가벼운 REST 엔드포인트, Razor Pages로 SSR |
| ORM | Entity Framework Core | PRD 명시. 코드 퍼스트 마이그레이션, SQLite 지원 |
| 데이터베이스 | SQLite (WAL 모드) | PRD 명시. 단일 서버 배포, 설정 간소화 |
| 프론트엔드 CSS | Bootstrap 5 다크 테마 커스텀 | PRD 명시. FFLogs 스타일 다크 테마 |
| 차트 라이브러리 | Chart.js | PRD 명시. 타임라인/추이 그래프 |
| 배포 환경 | Windows Server + IIS | PRD 명시 |

---

## 의존성 맵

```
Phase 1: 프로젝트 기반 + 데이터 수집
  ├── 솔루션/프로젝트 구조
  ├── EF Core 모델 + DbContext + 마이그레이션
  ├── POST /api/records (업로드 API)
  └── 전투 기록 병합 로직
        │
        ▼
Phase 2: 프론트엔드 페이지 (조회 전용)
  ├── 공통 레이아웃 (다크 테마)
  ├── 홈 페이지 (최근 기록, 주간 Top)
  ├── 랭킹 페이지 (필터 + 테이블)
  ├── 전투 상세 페이지 (DPS 바, 타임라인 그래프)
  └── 조회 API (GET /api/rankings, /api/records/{id}, /api/records/{id}/timeline)
        │
        ▼
Phase 3: 캐릭터/던전 통계 + 검색 (MVP 완성)
  ├── 캐릭터 프로필 페이지 + API
  ├── 던전 목록/상세 페이지 + API
  ├── 검색 API + 자동완성 UI
  └── 숫자 포맷팅 (만/억 단위)
        │
        ▼
Phase 4: 품질 개선 + 배포
  ├── 성능 최적화 (인덱스, 쿼리 튜닝)
  ├── 반응형 디자인 완성
  ├── 엣지 케이스 처리
  └── IIS 배포 설정
```

---

## Phase 1: 프로젝트 기반 + 데이터 수집 API (Sprint 1-2)

### 목표

프로젝트 골격을 세우고, 클라이언트가 전투 데이터를 업로드할 수 있는 API를 완성한다. 이 단계가 끝나면 Aion2DPSViewer 클라이언트에서 데이터 전송이 가능하다.

### 작업 목록

#### Sprint 1: 프로젝트 구조 + 데이터 모델 (1주차) — ✅ 완료 (2026-04-01)

- ✅ **솔루션 및 프로젝트 생성** `[Must Have]` `[복잡도: 낮음]`
  - `dotnet new sln` + `dotnet new web` 으로 `Aion2Info.sln`, `src/Aion2Info.Web` 생성
  - PRD 2.1절 디렉토리 구조 반영 (Models, Dtos, Services, Endpoints, Pages, Data 폴더)
  - NuGet 패키지 추가: `Microsoft.EntityFrameworkCore.Sqlite`, `Microsoft.EntityFrameworkCore.Design`
  - `Program.cs` 기본 설정 (Kestrel, SQLite 연결 문자열, WAL 모드)

- ✅ **EF Core 엔티티 모델 정의** `[Must Have]` `[복잡도: 중간]`
  - PRD 4절 기준으로 엔티티 클래스 작성:
    - `CombatSession` — 전투 세션 (인덱스 3개: Timestamp, DungeonId, Target)
    - `Character` — 캐릭터 (유니크 제약: Name + ServerId)
    - `PlayerRecord` — 플레이어별 전투 기록 (인덱스 3개: CombatSessionId, CharacterId, Dps)
    - `SkillRecord` — 스킬별 통계
    - `BuffRecord` — 버프 업타임
    - `BossDebuffRecord` — 보스 디버프
    - `TimelineEntry` — 초별 DPS (PlayersJson TEXT 컬럼)
  - `AppDbContext` 작성 + Fluent API로 인덱스/관계 설정
  - 초기 마이그레이션 생성 (`dotnet ef migrations add InitialCreate`)

- ✅ **DTO 클래스 정의** `[Must Have]` `[복잡도: 낮음]`
  - `CombatRecordUploadDto` — 클라이언트 업로드 요청 본문 (PRD 5.1절)
  - `CombatRecordResponseDto` — 업로드 응답
  - 검증 어트리뷰트 적용 (`[Required]`, `[Range]` 등)

#### Sprint 2: 업로드 API + 병합 로직 (2주차) — ✅ 완료 (2026-04-01)

- ✅ **POST /api/records 엔드포인트 구현** `[Must Have]` `[복잡도: 중간]`
  - Minimal API 엔드포인트 등록
  - 요청 본문 파싱 + 형식 검증 (필수 필드, 타입, 범위)
  - DTO → 엔티티 매핑 로직
  - Character upsert: `(Name, ServerId)` 기준으로 없으면 생성, 있으면 `LastSeenAt`/`CombatPower` 갱신
  - 정상 응답: `{ "sessionId": N, "merged": false }`
  - 에러 응답: `400 Bad Request` (형식 오류)

- ✅ **전투 기록 병합 로직 구현** `[Must Have]` `[복잡도: 높음]`
  - PRD 8절 기준 동일 전투 판별:
    - 타임스탬프 ±30초 AND 동일 타겟 AND 파티원 1명 이상 겹침
  - 병합 처리: 누락 플레이어 추가, TotalPartyDamage 큰 값으로 갱신, Timeline 선착순 유지
  - 중복 업로드 방지: 같은 업로더 재업로드 시 `409 Conflict`
  - 병합 응답: `{ "sessionId": N, "merged": true }`

- ✅ **단위 테스트 작성** `[Should Have]` `[복잡도: 중간]`
  - `tests/Aion2Info.Tests` 프로젝트 생성 (xUnit)
  - 업로드 API 통합 테스트: 신규 생성, 병합, 중복 거부 시나리오
  - 병합 로직 단위 테스트: 타임스탬프 경계값, 파티원 매칭 등

### 완료 기준 (Definition of Done)

- ✅ `dotnet build` 성공, 컴파일 에러 없음
- ✅ `dotnet ef database update` 로 SQLite DB 생성 가능
- ✅ `POST /api/records` 에 PRD 5.1절 형식의 JSON 전송 시 200 응답
- ✅ 동일 전투 조건 충족하는 2번째 업로드 시 `merged: true` 응답
- ✅ 같은 업로더 재업로드 시 409 응답
- ✅ 단위 테스트 전체 통과

### 기술 고려사항

- SQLite WAL 모드 활성화: `PRAGMA journal_mode=WAL;` (Program.cs에서 연결 시 설정)
- EF Core SQLite에서 `INCLUDE` 인덱스는 지원되지 않으므로, 복합 인덱스로 대체
- 요청 크기 제한: `builder.WebHost.ConfigureKestrel(o => o.Limits.MaxRequestBodySize = 30_000_000)` (30MB)
- 병합 로직은 `CombatMergeService` 클래스로 분리하여 테스트 용이성 확보

### 🧪 Playwright MCP 검증 시나리오

> Phase 1은 API 전용이므로 Playwright 대신 HTTP 호출로 검증한다.
> `dotnet run` 실행 후 아래 순서로 검증.

```
1. curl -X POST http://localhost:5000/api/records -H "Content-Type: application/json" -d @test-record.json
   → 200 OK, { "sessionId": 1, "merged": false }
2. 같은 요청 다시 전송
   → 409 Conflict
3. 다른 업로더의 동일 전투 데이터 전송
   → 200 OK, { "sessionId": 1, "merged": true }
4. 필수 필드 누락 JSON 전송
   → 400 Bad Request
```

**Playwright 검증 (Swagger/기본 페이지):**
```
1. browser_navigate → http://localhost:5000 접속
2. browser_snapshot → ASP.NET Core 앱 실행 확인
3. browser_console_messages(level: "error") → 에러 없음 확인
```

---

## Phase 2: 프론트엔드 페이지 + 조회 API (Sprint 3-4)

### 목표

사용자가 웹 브라우저에서 전투 기록과 랭킹을 조회할 수 있는 핵심 페이지를 완성한다. FFLogs 스타일 다크 테마 UI를 적용하고, 랭킹 필터링과 전투 상세 보기를 제공한다.

### 작업 목록

#### Sprint 3: 공통 레이아웃 + 홈/랭킹 페이지 (3주차) — ✅ 완료 (2026-04-01)

- ✅ **공통 레이아웃 및 다크 테마** `[Must Have]` `[복잡도: 중간]`
  - `Pages/Shared/_Layout.cshtml` — 네비게이션 바 (홈, 랭킹, 던전), 검색 바, 푸터
  - `wwwroot/css/site.css` — FFLogs 스타일 다크 테마 (PRD 10.1절 색상 코드)
    - 배경: `#1a1a2e` ~ `#16213e`, 카드: `#1e1e3a`, 강조: `#f39c12`, 텍스트: `#e0e0e0`
  - Bootstrap 5 다크 모드 커스텀 변수 오버라이드
  - 직업별 색상 CSS 클래스 정의 (PRD 10.2절, 8가지 직업)
  - 숫자 포맷팅 JavaScript 유틸리티 함수 (`formatDps`, `formatDamage`, `formatTime` — PRD 10.4절)

- ✅ **홈 페이지 (`/`)** `[Must Have]` `[복잡도: 중간]`
  - `Pages/Index.cshtml` + `Index.cshtml.cs`
  - 검색 바 (캐릭터 이름, 기본 form submit — 자동완성은 Phase 3)
  - 최근 업로드 10건 목록: 보스명, 파티 DPS, 전투 시간, 날짜
  - 주간 Top DPS 5건 하이라이트 카드
  - 던전별 빠른 링크 카드 (주요 던전)
  - 데이터 없을 때 빈 상태 메시지 표시

- ✅ **GET /api/rankings 엔드포인트** `[Must Have]` `[복잡도: 중간]`
  - PRD 5.2절 파라미터 전체 구현: dungeonId, target, jobCode, serverId, metric, period, page, pageSize
  - 기간 필터 쿼리: daily/weekly/monthly/all (PRD 7.3절 UTC 기준)
  - 페이지네이션: 기본 50건, 최대 100건
  - 응답에 rank 번호 계산 포함

- ✅ **랭킹 페이지 (`/rankings`)** `[Must Have]` `[복잡도: 높음]`
  - `Pages/Rankings/Index.cshtml` + PageModel
  - 필터 패널: 던전 드롭다운, 보스 드롭다운 (던전 선택 시 연동), 직업 아이콘 토글, 서버 드롭다운, 기간 필터 탭, 정렬 기준 토글
  - 랭킹 테이블: 순위, 캐릭터명, 서버, 직업(아이콘), 전투력, DPS, 피해량, 기여율, 치명타율, 전투 시간, 날짜
  - 행 클릭 시 `/records/{id}` 로 이동
  - 페이지네이션 UI (50건 단위)
  - 필터 변경 시 URL 쿼리스트링 반영 (북마크 가능)

#### Sprint 4: 전투 상세 페이지 (4주차) — ✅ 완료 (2026-04-02)

- ✅ **GET /api/records/{sessionId} 엔드포인트** `[Must Have]` `[복잡도: 중간]`
  - PRD 5.3절 응답 구조: 세션 정보 + 플레이어 목록 (스킬, 버프 포함)
  - Include 로딩: PlayerRecord → SkillRecord, BuffRecord + BossDebuffRecord

- ✅ **GET /api/records/{sessionId}/timeline 엔드포인트** `[Must Have]` `[복잡도: 낮음]`
  - PRD 5.4절 응답 구조: 초별 플레이어 DPS 데이터
  - TimelineEntry의 PlayersJson 파싱하여 구조화된 응답 반환

- ✅ **전투 상세 페이지 (`/records/{id}`)** `[Must Have]` `[복잡도: 높음]`
  - `Pages/Records/Detail.cshtml` + PageModel
  - 상단 요약: 보스명, 던전명, 전투 시간, 파티 전체 DPS, 날짜
  - DPS 바 차트: 플레이어별 가로 바 (직업별 색상, 이름, DPS, 기여율%, 전투력)
  - DPS 타임라인 그래프: Chart.js 라인 차트 (X: 초, Y: 누적 DPS, 플레이어별 라인)
  - 플레이어별 상세 탭 (클릭 시 하단 패널 전환):
    - 스킬 테이블: 스킬명(아이콘), 피해량, 기여율, DPS, 적중, 치명타, 백어택, 강타, 퍼펙트, 회피, 최소/최대/평균
    - 버프 업타임: 버프명(아이콘), 지속시간, 업타임% 게이지 바
  - 보스 디버프 섹션: 디버프명(아이콘), 시전자, 업타임%

### 완료 기준 (Definition of Done)

- ✅ 다크 테마 레이아웃이 FFLogs 스타일에 근접한 시각적 품질
- ✅ 홈 페이지에서 최근 기록/주간 Top 데이터 표시 (DB에 데이터 있을 때)
- ✅ 랭킹 페이지에서 전체 필터 조합이 정상 동작
- ✅ 전투 상세 페이지에서 DPS 바 + 타임라인 그래프 + 스킬 테이블 렌더링
- ✅ 직업별 색상이 올바르게 적용됨
- ✅ 모든 페이지에서 콘솔 에러 없음

### 🧪 Playwright MCP 검증 시나리오

> `dotnet run` 실행 후 아래 순서로 검증

**홈 페이지 검증:**
```
1. browser_navigate → http://localhost:5000/ 접속
2. browser_snapshot → 네비게이션 바, 검색 바, 최근 업로드 목록, 주간 Top DPS 카드 확인
3. browser_click → 최근 업로드 기록 행 클릭
4. browser_snapshot → /records/{id} 페이지로 이동 확인
5. browser_console_messages(level: "error") → 에러 없음 확인
```

**랭킹 페이지 검증:**
```
1. browser_navigate → http://localhost:5000/rankings 접속
2. browser_snapshot → 필터 패널 + 랭킹 테이블 렌더링 확인
3. browser_select_option → 던전 드롭다운에서 특정 던전 선택
4. browser_snapshot → 테이블 갱신 + URL 파라미터 변경 확인
5. browser_click → 직업 아이콘 토글 클릭
6. browser_snapshot → 필터된 결과 확인
7. browser_click → 랭킹 테이블 행 클릭
8. browser_snapshot → /records/{id} 이동 확인
9. browser_console_messages(level: "error") → 에러 없음
10. browser_network_requests → /api/rankings 호출 200 확인
```

**전투 상세 페이지 검증:**
```
1. browser_navigate → http://localhost:5000/records/1 접속
2. browser_snapshot → 상단 요약 (보스명, 던전, 전투 시간) 확인
3. browser_snapshot → DPS 바 차트 렌더링 확인 (직업별 색상)
4. browser_take_screenshot → 타임라인 그래프 시각적 확인
5. browser_click → 플레이어 이름 클릭
6. browser_snapshot → 스킬 테이블 + 버프 업타임 패널 표시 확인
7. browser_snapshot → 보스 디버프 섹션 확인
8. browser_console_messages(level: "error") → 에러 없음
9. browser_network_requests → /api/records/1, /api/records/1/timeline 호출 200 확인
```

### 기술 고려사항

- Razor Pages의 PageModel에서 직접 EF Core 쿼리 수행 (서비스 계층 경유)
- 랭킹 필터는 쿼리스트링 기반으로 동작하여 SSR 유지 (JavaScript 최소화)
- Chart.js는 CDN으로 포함하거나 `wwwroot/lib/` 에 로컬 배치
- 타임라인 데이터가 클 수 있으므로 (180초 = 180포인트) 별도 API 호출로 분리
- 던전/보스 드롭다운 연동은 간단한 JavaScript fetch로 구현

---

## Phase 3: 캐릭터/던전 통계 + 검색 — MVP 완성 (Sprint 5-6)

### 목표

캐릭터 프로필, 던전 통계, 캐릭터 검색을 완성하여 MVP를 마무리한다. 이 단계가 끝나면 PRD의 모든 핵심 페이지와 API가 동작한다.

### 작업 목록

#### Sprint 5: 캐릭터 프로필 + 검색 (5주차) — ✅ 완료 (2026-04-02)

- ✅ **GET /api/characters/{name}/{serverId} 엔드포인트** `[Must Have]` `[복잡도: 중간]`
  - PRD 5.5절 응답 구조: 기본 정보, 통계 (평균/최고 DPS, 치명타율), 많이 사용한 스킬, 최근 기록, DPS 일별 추이
  - 통계 계산: PlayerRecord에서 집계 쿼리 (AVG, MAX)
  - 많이 사용한 스킬: SkillRecord 기준 사용 빈도/평균 기여율 집계
  - DPS 추이: 최근 30일 일별 평균 DPS

- ✅ **캐릭터 프로필 페이지 (`/characters/{name}/{serverId}`)** `[Must Have]` `[복잡도: 높음]`
  - `Pages/Characters/Detail.cshtml` + PageModel
  - 상단 프로필: 캐릭터명, 서버, 직업 아이콘, 전투력, 전투력 점수, 총 기록 수, 최고/평균 DPS
  - DPS 추이 그래프: Chart.js 라인 차트 (최근 30일 일별 평균)
  - 최근 전투 기록 테이블: 날짜, 보스, 던전, DPS, 기여율, 전투 시간 (행 클릭 시 전투 상세 이동)
  - 많이 사용한 스킬 테이블: 스킬명(아이콘), 사용 빈도, 평균 기여율

- ✅ **GET /api/search?q={query} 엔드포인트** `[Must Have]` `[복잡도: 낮음]`
  - PRD 5.7절: 캐릭터 이름 부분 일치 검색 (LIKE '%query%')
  - 결과 최대 10건, 이름/서버/직업 반환

- ✅ **검색 자동완성 UI** `[Should Have]` `[복잡도: 중간]`
  - 네비게이션 바 검색 입력 시 300ms 디바운스 후 `/api/search` 호출
  - 드롭다운으로 결과 표시 (캐릭터명, 서버, 직업 아이콘)
  - 항목 클릭 시 `/characters/{name}/{serverId}` 이동
  - 결과 없을 때 "검색 결과 없음" 메시지

#### Sprint 6: 던전 통계 + 숫자 포맷팅 + 마무리 (6주차) — ✅ 완료 (2026-04-02)

- ✅ **GET /api/dungeons/{dungeonId}/stats 엔드포인트** `[Must Have]` `[복잡도: 중간]`
  - PRD 5.6절 응답 구조: 던전명, 총 기록 수, 평균 클리어 타임, 평균 파티 DPS
  - 직업 분포: PlayerRecord의 Character.JobCode 기준 비율 계산
  - Top 기록: 빠른 클리어 Top 10 (ElapsedSeconds ASC)
  - 보스 목록: 해당 던전의 고유 Target 목록 + 각 보스별 기록 수/평균 클리어 타임

- ✅ **던전 목록 페이지 (`/dungeons`)** `[Must Have]` `[복잡도: 중간]`
  - `Pages/Dungeons/Index.cshtml` + PageModel
  - 카드 레이아웃: 던전명, 총 기록 수, 평균 클리어 타임, 평균 파티 DPS
  - 카드 클릭 시 `/dungeons/{dungeonId}` 이동

- ✅ **던전 상세 페이지 (`/dungeons/{dungeonId}`)** `[Must Have]` `[복잡도: 중간]`
  - `Pages/Dungeons/Detail.cshtml` + PageModel
  - 보스별 기록 통계 테이블
  - 직업 분포 도넛 차트 (Chart.js)
  - 빠른 클리어 Top 10 테이블

- ✅ **숫자 포맷팅 완성** `[Must Have]` `[복잡도: 낮음]`
  - PRD 10.4절 포맷 전체 적용: DPS(520만), 피해량(24억), 비율(35.5%), 시간(3분 4초)
  - C# 서버사이드 포맷 헬퍼 + JavaScript 클라이언트사이드 포맷 함수 통일

### 완료 기준 (Definition of Done)

- ✅ 캐릭터 프로필 페이지에서 통계, DPS 추이 그래프, 최근 기록, 스킬 통계 모두 표시
- ✅ 검색 자동완성이 300ms 이내에 결과 반환
- ✅ 던전 목록/상세 페이지에서 통계와 직업 분포 차트 정상 렌더링
- ✅ 모든 페이지에서 숫자가 PRD 10.4절 포맷으로 표시
- ✅ 모든 API 엔드포인트가 PRD 명세와 일치하는 응답 반환
- ✅ PRD 6.1절의 전체 페이지 맵이 동작

### 🧪 Playwright MCP 검증 시나리오

> `dotnet run` 실행 후 아래 순서로 검증

**캐릭터 프로필 검증:**
```
1. browser_navigate → http://localhost:5000/characters/테스트캐릭터/2001 접속
2. browser_snapshot → 상단 프로필 (캐릭터명, 서버, 직업, 전투력) 확인
3. browser_take_screenshot → DPS 추이 그래프 시각적 확인
4. browser_snapshot → 최근 전투 기록 테이블 확인
5. browser_click → 최근 기록 행 클릭
6. browser_snapshot → /records/{id} 이동 확인
7. browser_snapshot → 많이 사용한 스킬 테이블 확인
8. browser_console_messages(level: "error") → 에러 없음
```

**검색 자동완성 검증:**
```
1. browser_navigate → http://localhost:5000/ 접속
2. browser_click → 네비게이션 검색 입력 필드 클릭
3. browser_type → "테스트" 입력
4. browser_wait_for → 자동완성 드롭다운 표시 대기
5. browser_snapshot → 캐릭터 검색 결과 확인 (이름, 서버, 직업)
6. browser_click → 검색 결과 첫 번째 항목 클릭
7. browser_snapshot → /characters/{name}/{serverId} 이동 확인
8. browser_network_requests → /api/search 호출 200 확인
```

**던전 페이지 검증:**
```
1. browser_navigate → http://localhost:5000/dungeons 접속
2. browser_snapshot → 던전 카드 목록 렌더링 확인
3. browser_click → 던전 카드 클릭
4. browser_snapshot → /dungeons/{id} 이동 확인
5. browser_take_screenshot → 직업 분포 도넛 차트 확인
6. browser_snapshot → 빠른 클리어 Top 10 테이블 확인
7. browser_console_messages(level: "error") → 에러 없음
```

**숫자 포맷팅 검증:**
```
1. browser_navigate → http://localhost:5000/rankings 접속
2. browser_snapshot → DPS 컬럼에서 "만" 단위 표시 확인 (예: "520만")
3. browser_navigate → http://localhost:5000/records/1 접속
4. browser_snapshot → 피해량 "억" 단위, 시간 "M분 S초" 포맷 확인
```

### 기술 고려사항

- 캐릭터 통계 집계 쿼리는 데이터 양에 따라 느려질 수 있으므로 쿼리 최적화 필요
- 검색 LIKE 쿼리: 데이터 적은 초기에는 문제없지만, Character 테이블 Name 컬럼에 인덱스 추가 고려
- 던전 목록은 CombatSession의 DungeonId/DungeonName 기준으로 동적 생성 (별도 마스터 테이블 없음)

---

## Phase 4: 품질 개선 + 배포 준비 (Sprint 7-8)

### 목표

성능 최적화, 반응형 디자인 완성, 엣지 케이스 처리, IIS 배포 설정을 완료하여 프로덕션 배포 가능한 상태로 만든다.

### 작업 목록

#### Sprint 7: 성능 최적화 + 반응형 (7주차)

- 📋 **데이터베이스 인덱스 최적화** `[Must Have]` `[복잡도: 중간]`
  - PRD 7.4절 복합 인덱스 추가:
    - `IX_Ranking_Main`: PlayerRecord (Dps DESC) + 포함 컬럼
    - `IX_CombatSession_DungeonId_Timestamp`: CombatSession (DungeonId, Timestamp DESC)
  - 랭킹 쿼리 EXPLAIN 분석 후 추가 인덱스 필요 여부 판단
  - Character.Name 인덱스 추가 (검색 성능)

- 📋 **쿼리 성능 튜닝** `[Must Have]` `[복잡도: 중간]`
  - 랭킹 페이지 로딩 1초 이내 달성 (PRD 9.1절)
  - 전투 상세 페이지 로딩 1.5초 이내 달성
  - 업로드 API 응답 500ms 이내 달성
  - EF Core AsNoTracking() 적용 (조회 전용 쿼리)
  - N+1 쿼리 방지: Include/ThenInclude 최적화

- 📋 **반응형 디자인 완성** `[Should Have]` `[복잡도: 중간]`
  - PRD 10.3절 기준:
    - PC (1200px+): 현재 레이아웃 유지
    - 태블릿 (768px~1199px): 사이드 필터 → 상단 드롭다운 전환
    - 모바일 (<768px): 테이블 가로 스크롤, 카드 1열 배치
  - 각 브레이크포인트 미디어 쿼리 적용
  - 모바일에서 타임라인 그래프 가로 스크롤 처리

- 📋 **CORS 설정** `[Must Have]` `[복잡도: 낮음]`
  - PRD 9.3절: 업로드 API에 클라이언트 도메인 CORS 허용
  - `Program.cs`에 CORS 정책 등록

#### Sprint 8: 엣지 케이스 + 배포 (8주차)

- 📋 **엣지 케이스 처리** `[Must Have]` `[복잡도: 중간]`
  - PRD 11.1절:
    - `JobCode = -1` → "미확인" 표시, 필터에서 별도 카테고리
    - `DungeonId = null` → "필드" 카테고리, 랭킹에서 별도 탭
    - `ElapsedSeconds < 1` → 랭킹에서 제외
    - DPS > 100,000,000 → 경고 로깅
    - 파티원 0명 → 솔로 전투 정상 저장
  - PRD 11.2절:
    - 요청 크기 제한 설정 확인 (30MB)
    - 오래된 데이터 업로드 → 제한 없이 정상 저장

- 📋 **에러 처리 및 로깅** `[Should Have]` `[복잡도: 낮음]`
  - 전역 예외 핸들러 (500 에러 시 사용자 친화적 페이지)
  - 업로드 API 에러 로깅 (ILogger)
  - 극단적 DPS 경고 로깅

- 📋 **IIS 배포 설정** `[Must Have]` `[복잡도: 중간]`
  - PRD 9.4절:
    - `dotnet publish -c Release` 빌드 프로파일
    - `web.config` 자동 생성 확인
    - SQLite DB 파일 경로: `App_Data/aion2info.db`
    - IIS 사이트 설정 가이드 문서 작성
  - SQLite 정기 VACUUM 스크립트 (PRD 11.3절)
  - 일일 백업 스크립트 (PRD 9.2절)

- 📋 **최종 테스트** `[Must Have]` `[복잡도: 중간]`
  - 전체 기능 통합 테스트
  - 시드 데이터로 전체 플로우 검증 (업로드 → 랭킹 → 상세 → 캐릭터 → 던전)
  - 동시 업로드 테스트 (WAL 모드 동시성 확인)

### 완료 기준 (Definition of Done)

- ✅ 랭킹 페이지 1초 이내 로딩 (데이터 1,000건 기준)
- ✅ 전투 상세 페이지 1.5초 이내 로딩
- ✅ 업로드 API 500ms 이내 응답
- ✅ 모바일/태블릿/PC 3개 브레이크포인트에서 레이아웃 정상
- ✅ PRD 11절의 모든 엣지 케이스가 처리됨
- ✅ `dotnet publish` 결과물이 IIS에서 정상 구동
- ✅ 콘솔 에러/경고 없음

### 🧪 Playwright MCP 검증 시나리오

> `dotnet run` 실행 후 아래 순서로 검증

**반응형 디자인 검증:**
```
1. browser_navigate → http://localhost:5000/rankings 접속
2. browser_resize → width: 1400, height: 900 (PC)
3. browser_snapshot → 사이드 필터 패널 표시 확인
4. browser_resize → width: 900, height: 700 (태블릿)
5. browser_snapshot → 필터가 상단 드롭다운으로 전환 확인
6. browser_resize → width: 375, height: 812 (모바일)
7. browser_snapshot → 테이블 가로 스크롤, 카드 1열 배치 확인
8. browser_take_screenshot → 모바일 레이아웃 시각적 확인
```

**엣지 케이스 검증:**
```
1. 미확인 직업 (JobCode=-1) 데이터 업로드 후:
   browser_navigate → http://localhost:5000/rankings 접속
   browser_snapshot → "미확인" 직업 표시 확인

2. 필드 전투 (DungeonId=null) 데이터 업로드 후:
   browser_navigate → http://localhost:5000/rankings 접속
   browser_snapshot → "필드" 카테고리 표시 확인

3. browser_navigate → http://localhost:5000/records/존재하지않는ID 접속
   browser_snapshot → 404 또는 "기록을 찾을 수 없습니다" 메시지 확인
```

**전체 플로우 검증:**
```
1. browser_navigate → http://localhost:5000/ 접속
2. browser_snapshot → 홈 페이지 정상 렌더링
3. browser_click → 네비게이션 "랭킹" 클릭
4. browser_snapshot → /rankings 이동 확인
5. browser_click → 랭킹 테이블 첫 번째 행 클릭
6. browser_snapshot → /records/{id} 전투 상세 확인
7. browser_click → 플레이어 이름 클릭 (캐릭터 링크)
8. browser_snapshot → /characters/{name}/{serverId} 이동 확인
9. browser_click → 네비게이션 "던전" 클릭
10. browser_snapshot → /dungeons 던전 목록 확인
11. browser_click → 던전 카드 클릭
12. browser_snapshot → /dungeons/{id} 던전 상세 확인
13. browser_console_messages(level: "error") → 전체 플로우에서 에러 없음
```

### 기술 고려사항

- SQLite VACUUM은 DB 잠금을 발생시키므로 트래픽 적은 시간대에 실행
- IIS에서 SQLite 파일 접근 권한 설정 필요 (App Pool 계정에 읽기/쓰기 권한)
- ASP.NET Core 호스팅 번들 설치 필수 (IIS에서 in-process 호스팅)
- 배포 시 DB 마이그레이션은 수동으로 `dotnet ef database update` 실행

---

## 리스크 및 완화 전략

| 리스크 | 영향도 | 완화 전략 |
|--------|--------|-----------|
| SQLite 동시 쓰기 병목 | 중 | WAL 모드 활성화, 쓰기 작업 최소화. 100+ 동시 쓰기 시 PostgreSQL 전환 검토 |
| 랭킹 쿼리 성능 저하 (데이터 증가 시) | 중 | 복합 인덱스 사전 설계, AsNoTracking 적용, 필요시 캐싱 도입 |
| 전투 병합 로직 오류 (다른 전투를 같은 전투로 판별) | 높 | 타임스탬프 30초 + 동일 타겟 + 파티원 겹침 3중 조건으로 오판 최소화. Phase 1에서 충분한 테스트 |
| Chart.js 대용량 데이터 렌더링 지연 | 낮 | 타임라인 최대 600초 = 600포인트 수준이므로 문제 없을 것으로 예상. 필요시 데이터 샘플링 |
| 클라이언트 JSON 형식 불일치 | 중 | Phase 1에서 실제 클라이언트 데이터로 검증. 형식 검증 강화 |

---

## 마일스톤

| 마일스톤 | 시점 | 산출물 |
|----------|------|--------|
| M1: 데이터 수집 가능 | Phase 1 완료 (2주차) | 클라이언트 → 서버 업로드 동작, 병합 로직 완성 |
| M2: 핵심 UI 완성 | Phase 2 완료 (4주차) | 홈/랭킹/전투 상세 페이지, 다크 테마 |
| **M3: MVP 릴리스** | **Phase 3 완료 (6주차)** | **모든 페이지 + API 완성, 프로덕션 사용 가능** |
| M4: 프로덕션 배포 | Phase 4 완료 (8주차) | 성능 최적화, 배포 완료, 엣지 케이스 처리 |

---

## 기술 부채 관리

| 항목 | 발생 시점 | 해소 시점 | 설명 |
|------|-----------|-----------|------|
| 캐릭터 통계 캐싱 없음 | Phase 3 | Phase 4 또는 이후 | 집계 쿼리가 느려지면 캐시 레이어 도입 |
| 던전 마스터 테이블 없음 | Phase 3 | 이후 | CombatSession 데이터에서 동적 추출. 마스터 데이터 필요시 별도 테이블 |
| 프론트엔드 JavaScript 구조화 | Phase 2 | Phase 4 또는 이후 | 초기에는 페이지별 인라인/단일 파일, 커지면 모듈화 |
| API 응답 캐싱 | - | Phase 4 또는 이후 | 읽기 전용 API에 Response Caching 미들웨어 적용 가능 |

---

## 향후 계획 (Backlog — MVP 이후)

> PRD 12절에 명시된 항목. MVP에 포함하지 않으며 우선순위는 사용자 피드백에 따라 결정한다.

| 우선순위 | 항목 | 설명 |
|----------|------|------|
| Could Have | 파싸일(Percentile) 시스템 | FFLogs 스타일 파싸일 랭킹 (직업별 DPS 백분위) |
| Could Have | 파티 비교 | 같은 던전의 파티 간 성과 비교 뷰 |
| Could Have | 빌드 추천 | 스킬 특화 조합별 DPS 분석 |
| Won't Have (현재) | 사용자 인증 | 캐릭터 소유권 주장, 개인 대시보드 |
| Won't Have (현재) | API 키 | 클라이언트 식별 및 Rate Limiting |
| Won't Have (현재) | HitLog 저장 | 전투 재생(replay) 기능 |
| Won't Have (현재) | 실시간 업데이트 | SignalR로 실시간 랭킹 갱신 |
| Won't Have (현재) | PostgreSQL 마이그레이션 | 대규모 데이터 처리 (SQLite 한계 도달 시) |
| Won't Have (현재) | 다국어 지원 | 영어/일본어 등 |
