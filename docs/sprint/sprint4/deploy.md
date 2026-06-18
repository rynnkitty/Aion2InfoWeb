# Sprint 4 배포 체크리스트

- **스프린트:** Sprint 4 — 전투 상세 페이지
- **작성일:** 2026-04-02
- **Phase:** Phase 2 완료

---

## 자동 검증 완료 항목

아래 항목은 sprint-close 에이전트가 2026-04-02에 자동으로 실행하여 통과 확인함.

- ✅ `dotnet build Aion2Info.sln --configuration Release` — 경고 0, 오류 0
- ✅ `dotnet test Aion2Info.sln --configuration Release` — 13/13 통과
  - GET /api/records/{sessionId} 200 응답 (통합 테스트)
  - GET /api/records/{sessionId} 404 응답 — 없는 세션
  - GET /api/records/{sessionId}/timeline 200 응답 (통합 테스트)
  - GET /api/records/{sessionId}/timeline 404 응답 — 없는 세션

---

## 수동 검증 필요 항목

### 사전 준비

- ⬜ `dotnet run --project src/Aion2Info.Web` 또는 IIS에 배포 후 서버 실행 확인
- ⬜ 테스트 데이터 업로드 (실제 클라이언트 데이터 또는 curl로 POST /api/records 수행)

### 전투 상세 페이지 (`/records/{id}`) 시각적 확인

- ⬜ 상단 요약 카드 표시 확인 (보스명, 던전명, 전투 시간, 파티 DPS, 날짜)
- ⬜ DPS 바 차트 렌더링 확인
  - 직업별 색상 올바르게 적용됨
  - 플레이어명, DPS 수치, 기여율%, 전투력 표시
  - 바 너비가 DPS 비율에 비례
- ⬜ Chart.js 타임라인 그래프 렌더링 확인
  - X축: 초(second), Y축: DPS
  - 플레이어별 라인이 구분됨
  - 비동기 fetch 후 정상 표시 (GET /api/records/{id}/timeline)
- ⬜ 플레이어 탭 클릭 동작 확인
  - 플레이어 이름 클릭 시 하단 패널 전환
  - 스킬 테이블: 스킬명, 피해량, 기여율, DPS, 적중/치명타/백어택 등 표시
  - 버프 업타임: 버프명, 업타임% 게이지 바 표시
- ⬜ 보스 디버프 섹션 표시 확인 (디버프명, 시전자, 업타임%)
- ⬜ 브라우저 콘솔 에러 없음 확인 (F12 → Console 탭)
- ⬜ 네트워크 탭에서 API 응답 확인
  - `GET /api/records/{id}` → 200 OK
  - `GET /api/records/{id}/timeline` → 200 OK

### 홈 페이지 및 랭킹 페이지 회귀 확인

- ⬜ 홈 페이지(`/`) 정상 로드 확인 — Sprint 3 기능 회귀 없음
- ⬜ 랭킹 페이지(`/rankings`) 정상 로드 및 필터 동작 확인
- ⬜ 랭킹 테이블 행 클릭 → `/records/{id}` 이동 확인

### 네비게이션 확인

- ⬜ 네비게이션 바에서 홈/랭킹 링크 정상 동작
- ⬜ 브라우저 뒤로 가기 동작 정상

---

## 마이그레이션

Sprint 4는 DB 스키마 변경 없음 — 마이그레이션 불필요.

---

## IIS 배포 시 추가 확인

- ⬜ `dotnet publish` 후 IIS 사이트 재시작
- ⬜ Application Pool 상태 정상 확인
- ⬜ 로그 파일(`logs/`)에서 오류 없음 확인

---

## 기술 부채 (Phase 4 개선 대상)

- `TimelineService.cs` — `JsonSerializerOptions` 정적 캐싱으로 성능 개선
- `RecordDetailService.cs` — Include 체인 깊이 검토, 대용량 세션 시 분리 쿼리 고려
- API 엔드포인트에 `WithTags("records")` 추가로 Swagger 그룹화 개선
