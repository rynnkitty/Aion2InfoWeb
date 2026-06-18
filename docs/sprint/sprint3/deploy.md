# Sprint 3 배포 체크리스트

**작성일:** 2026-04-01
**대상 브랜치:** `sprint3` → `main` 머지 후 적용

---

## 자동 검증 완료 항목

아래 항목은 sprint-close 시점에 자동으로 실행되어 통과 확인됨.

- ✅ `dotnet build Aion2Info.sln` — 경고 0, 오류 0
- ✅ `dotnet test tests/Aion2Info.Tests/` — 9개 테스트 전체 통과
- ✅ ROADMAP.md Sprint 3 완료 표시 업데이트
- ✅ 코드 리뷰 완료 (Critical/Important 이슈 없음)

---

## 수동 검증 필요 항목

아래 항목은 로컬 서버를 기동한 상태에서 직접 수행해주세요.

### 서버 기동

```bash
cd src/Aion2Info.Web
dotnet run
# 또는
dotnet watch run
```

기본 주소: `http://localhost:5000`

### 홈 페이지 검증

- ⬜ `http://localhost:5000/` 접속 → 페이지 정상 렌더링
- ⬜ 다크 테마 배경색 확인 (`#1a1a2e` 계열)
- ⬜ 네비게이션 바 (홈, 랭킹 링크, 검색 바) 확인
- ⬜ 최근 업로드 목록 섹션 렌더링 확인 (데이터 없으면 빈 상태 메시지)
- ⬜ 주간 Top DPS 카드 섹션 렌더링 확인
- ⬜ 브라우저 콘솔 에러 없음 (F12 > Console)

### 랭킹 페이지 검증

- ⬜ `http://localhost:5000/rankings` 접속 → 페이지 정상 렌더링
- ⬜ 필터 패널 렌더링 확인 (기간 탭, 정렬 기준, 던전/보스/직업/서버 필터)
- ⬜ 랭킹 테이블 헤더 확인 (순위, 캐릭터명, 서버, 직업, 전투력, DPS, 피해량, 기여율 등)
- ⬜ 브라우저 콘솔 에러 없음

### GET /api/rankings API 검증

```bash
# 기본 조회 (전체 기간, 기본 정렬)
curl http://localhost:5000/api/rankings

# 페이지네이션
curl "http://localhost:5000/api/rankings?page=1&pageSize=10"

# 기간 필터
curl "http://localhost:5000/api/rankings?period=weekly"
curl "http://localhost:5000/api/rankings?period=monthly"
curl "http://localhost:5000/api/rankings?period=daily"

# 정렬 기준
curl "http://localhost:5000/api/rankings?metric=totalDamage"
curl "http://localhost:5000/api/rankings?metric=critRate"

# 직업 필터 (JobCode 0 = 검성)
curl "http://localhost:5000/api/rankings?jobCode=0"
```

기대 응답 형식:
```json
{
  "total": 0,
  "page": 1,
  "pageSize": 50,
  "items": []
}
```

- ⬜ 기본 GET /api/rankings → 200 OK, JSON 형식 정상
- ⬜ 페이지네이션 파라미터 동작 확인
- ⬜ 기간 필터 (daily/weekly/monthly/all) 동작 확인
- ⬜ 정렬 기준 (dps/totalDamage/critRate) 동작 확인
- ⬜ pageSize > 100 요청 시 100으로 상한 적용 확인

### 데이터 입력 후 통합 검증

데이터가 있어야 UI를 완전히 확인할 수 있습니다. POST /api/records로 데이터를 먼저 업로드하세요.

```bash
# 테스트 데이터 업로드 (test-record.json은 Sprint 2 때 사용한 파일 활용)
curl -X POST http://localhost:5000/api/records \
  -H "Content-Type: application/json" \
  -d @test-record.json
```

업로드 후 확인:

- ⬜ 홈 페이지 최근 업로드 목록에 데이터 표시
- ⬜ 홈 페이지 주간 Top DPS 카드에 데이터 표시 (이번 주 데이터인 경우)
- ⬜ 랭킹 페이지 테이블에 데이터 표시
- ⬜ 직업별 색상 클래스 적용 확인 (캐릭터 직업에 따라 행/아이콘 색상 변경)
- ⬜ 랭킹 행 클릭 시 `/records/{id}` 이동 (Sprint 4 미구현 — 404 예상)
- ⬜ 숫자 포맷팅 확인 — DPS "520만" 형식, 피해량 "24억" 형식

### 반응형 레이아웃 검증

- ⬜ PC (1200px+) — 현재 레이아웃 정상
- ⬜ 태블릿 (768px~1199px) — 테이블/필터 가독성 확인
- ⬜ 모바일 (<768px) — 네비게이션 토글, 테이블 스크롤 확인

---

## 남은 미구현 항목 (Sprint 4에서 구현 예정)

- ⬜ GET /api/records/{sessionId} 엔드포인트
- ⬜ GET /api/records/{sessionId}/timeline 엔드포인트
- ⬜ 전투 상세 페이지 (`/records/{id}`) — DPS 바, 타임라인 차트, 스킬 테이블
- ⬜ 던전 링크 네비게이션 메뉴

---

## 참고 문서

- [Sprint 3 검증 보고서](validation-report.md)
- [Sprint 3 계획 문서](../sprint3.md)
- [ROADMAP.md](../../ROADMAP.md)
