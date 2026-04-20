# Sprint 6 배포 체크리스트

**스프린트:** Sprint 6 — 던전 통계 + 숫자 포맷팅 + 마무리  
**작성일:** 2026-04-02

---

## 자동 검증 완료 항목

- ✅ `dotnet test` — 통합 테스트 21개 전체 통과 (Sprint 6 신규 3개 포함)
  - `GetDungeonStats_없는_던전_404_반환`
  - `GetDungeonStats_데이터_있을_때_200_반환`
  - `GetDungeonStats_TopRecords_최대_10건_반환`
- ✅ `dotnet build` — 컴파일 에러 없음 (테스트 실행으로 확인)
- ✅ `GET /api/dungeons/{dungeonId}/stats` 엔드포인트 동작 확인 (통합 테스트)
- ✅ `GET /api/dungeons/9999/stats` — 없는 던전 404 응답 확인 (통합 테스트)

---

## 수동 검증 필요 항목

### Docker 환경 재빌드

- ⬜ `docker compose up --build` 실행 — Sprint 6 코드를 컨테이너에 반영
  ```
  docker compose up --build -d
  ```
  > 새 파일(DungeonService, Helpers/FormatHelper, Pages/Dungeons/) 추가로 반드시 재빌드 필요

### UI 시각적 검증

- ⬜ 던전 목록 페이지 (`/dungeons`) 접속
  - 카드 레이아웃으로 던전 목록 표시 확인
  - 던전명, 총 기록 수, 평균 클리어 타임, 평균 파티 DPS 카드 렌더링 확인
  - 데이터 없을 때 빈 상태 메시지 표시 확인

- ⬜ 던전 상세 페이지 (`/dungeons/{dungeonId}`) 접속
  - 요약 카드 (총 기록 수, 평균 클리어 타임, 평균 파티 DPS, 보스 종류) 렌더링
  - Chart.js 직업 분포 도넛 차트 정상 렌더링
  - 보스별 기록 통계 테이블 확인
  - 빠른 클리어 Top 10 테이블 확인
  - Top 10 행 클릭 시 `/records/{sessionId}` 이동 확인

- ⬜ 숫자 포맷팅 검증
  - `/rankings` 페이지 — DPS 컬럼이 "520만", "1.2억" 형식으로 표시
  - `/records/{id}` 페이지 — 시간이 "3분 4초" 형식으로 표시
  - `/characters/{name}/{serverId}` 페이지 — DPS/피해량 포맷 확인

- ⬜ 네비게이션 바 — 모든 페이지에서 "던전" 링크 클릭 시 `/dungeons`로 이동

- ⬜ 브라우저 콘솔 에러 없음 확인
  - `/dungeons` 페이지 개발자 도구 콘솔에서 에러 확인
  - `/dungeons/{id}` 페이지 Chart.js 로드 및 렌더링 에러 없음 확인

### 엣지 케이스 검증

- ⬜ 없는 던전 접근 — `/dungeons/99999` 접속 시 404 페이지 표시
- ⬜ 데이터 없는 던전 상세 — 직업 분포 도넛 차트 영역에 "데이터 없음" 메시지 표시

### 데이터베이스 (Production 환경)

- ⬜ `alembic upgrade head` 해당 없음 (EF Core 마이그레이션은 Sprint 6에서 없음)
  > Sprint 6은 기존 스키마 변경 없음 — 신규 마이그레이션 불필요

---

## 참고 사항

- Sprint 6 신규 파일: `DungeonService.cs`, `DungeonEndpoints.cs`, `DungeonDto.cs`, `FormatHelper.cs`, `Pages/Dungeons/Index.cshtml(.cs)`, `Pages/Dungeons/Detail.cshtml(.cs)`
- 기존 페이지 수정: `_ViewImports.cshtml` (FormatHelper using 추가), `_Layout.cshtml` (던전 링크), `Index.cshtml`, `Rankings/Index.cshtml` (FormatTime 적용)
- 알려진 기술 부채: DungeonService 인메모리 집계 (데이터 증가 시 성능 저하 가능, Sprint 7 최적화 대상)
