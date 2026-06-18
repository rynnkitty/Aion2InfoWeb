# Sprint 7 배포 체크리스트

**스프린트:** Sprint 7 — 성능 최적화 + 반응형 디자인
**작성일:** 2026-04-03
**환경:** ASP.NET Core 8.0 / SQLite / IIS (Windows Server)

---

## 자동 검증 완료 항목

아래 항목은 sprint-close 시점에 자동으로 실행되어 결과를 확인하였습니다.

- ✅ `dotnet build` — 경고 0, 에러 0 (빌드 성공)
- ✅ `dotnet test` — 23/23 통과 (실패 0), CORS 테스트 포함
- ✅ EF Core 마이그레이션 `AddPerformanceIndexes` 생성 및 적용 완료
- ✅ 복합 인덱스 3종 DB 반영 확인
  - `IX_PlayerRecord_CharacterId_Dps`
  - `IX_CombatSession_DungeonId_Timestamp`
  - `IX_Character_Name`
- ✅ RankingService AsNoTracking() 적용 확인 (코드 리뷰)
- ✅ CORS 정책 AllowAion2Client 등록 확인 (코드 리뷰)

---

## 수동 검증 필요 항목

### 앱 빌드 및 배포

- ⬜ **dotnet publish 빌드 실행**
  ```
  dotnet publish src/Aion2Info.Web/Aion2Info.Web.csproj -c Release -o ./publish
  ```
  확인 항목: `publish/` 디렉토리에 `web.config`, DLL, `wwwroot` 포함 여부

- ⬜ **IIS 사이트에 배포** — `publish/` 폴더를 IIS 웹 루트에 복사
  - App Pool 계정에 SQLite DB 파일 읽기/쓰기 권한 부여
  - ASP.NET Core 호스팅 번들이 IIS에 설치되어 있는지 확인

- ⬜ **DB 마이그레이션 적용** — 프로덕션 환경에서 직접 실행
  ```
  dotnet ef database update --project src/Aion2Info.Web/Aion2Info.Web.csproj
  ```
  주의: 프로덕션 DB에 직접 적용하므로 사전 백업 권장

### 반응형 디자인 검증

- ⬜ **PC (1400px)** — 브라우저 개발자 도구 뷰포트 1400px 설정 후 확인
  - `/rankings` — 사이드 필터 패널 표시 확인
  - `/dungeons` — 카드 3열 배치 확인

- ⬜ **태블릿 (900px)** — 뷰포트 900px 설정 후 확인
  - `/rankings` — 사이드 필터 숨김, 상단 드롭다운 표시 확인
  - `/dungeons` — 카드 2열 배치 확인

- ⬜ **모바일 (375px)** — 뷰포트 375px 설정 후 확인
  - 모든 테이블 가로 스크롤 동작 확인
  - `/records/{id}` — 타임라인 차트 가로 스크롤 wrapper 확인
  - `/dungeons` — 카드 1열 배치 확인
  - 네비게이션 바 햄버거 메뉴 토글 동작 확인

### CORS 동작 확인

- ⬜ **OPTIONS 요청 응답 확인** — 서버 실행 후 아래 curl 명령 실행
  ```
  curl -X OPTIONS http://localhost:5000/api/records \
    -H "Origin: http://localhost:3000" \
    -H "Access-Control-Request-Method: POST" \
    -H "Access-Control-Request-Headers: Content-Type" \
    -v
  ```
  예상: `Access-Control-Allow-Origin: http://localhost:3000` 헤더 포함

### UI 전체 플로우 확인

- ⬜ **홈 페이지** (`/`) — 최근 기록 목록, 주간 Top DPS 카드 렌더링 확인
- ⬜ **랭킹 페이지** (`/rankings`) — 필터 패널 + 테이블 정상 동작 확인
- ⬜ **전투 상세** (`/records/{id}`) — DPS 바 차트 + 타임라인 그래프 확인
- ⬜ **던전 목록** (`/dungeons`) — 카드 레이아웃 확인
- ⬜ **던전 상세** (`/dungeons/{id}`) — 직업 분포 도넛 차트 + Top 10 테이블 확인
- ⬜ **캐릭터 프로필** (`/characters/{name}/{serverId}`) — 통계 + DPS 추이 그래프 확인
- ⬜ **브라우저 콘솔 에러** — 모든 페이지에서 콘솔 에러 없음 확인

---

## 참고

- SQLite DB 파일 경로: `App_Data/aion2info.db` (IIS 배포 기준)
- IIS App Pool 계정에 `App_Data/` 디렉토리 읽기/쓰기 권한이 없으면 500 에러 발생
- 프로덕션 CORS 허용 도메인은 `Program.cs`의 `WithOrigins()` 또는 `appsettings.Production.json`에서 실제 클라이언트 도메인으로 교체 필요 (현재는 개발용 `localhost:3000` 설정)
