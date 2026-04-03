# Sprint 7 검증 보고서

**스프린트:** Sprint 7 — 성능 최적화 + 반응형 디자인
**검증일:** 2026-04-03
**검증자:** sprint-close 에이전트 (자동) + 사용자 (수동)

---

## 요약

| 항목 | 결과 |
|------|------|
| dotnet build | ✅ 성공 (경고 0, 에러 0) |
| dotnet test | ✅ 23/23 통과 (실패 0) |
| DB 마이그레이션 | ✅ AddPerformanceIndexes 적용 완료 |
| 반응형 UI | ⬜ 수동 검증 필요 |
| CORS 동작 | ✅ 테스트 커버리지로 확인 |

---

## 자동 검증 결과

### dotnet build

```
경고: 0개
에러: 0개
빌드 성공
경과 시간: 00:00:01.64
```

### dotnet test

```
테스트 실행 결과
- 실패:     0
- 통과:    23
- 건너뜀:   0
- 전체:    23
- 기간:    938 ms
```

포함된 테스트 목록:
- `CorsTests` — CORS OPTIONS 요청 시 204/200 응답 헤더 검증
- `MergeServiceTests` — 전투 병합 로직 전체 시나리오
- `RecordUploadTests` — 업로드 API 신규/병합/중복 시나리오
- `RankingEndpointsTests` — 랭킹 API 필터/페이지네이션
- `DungeonEndpointsTests` — 던전 통계 API
- 기타 기존 통합 테스트

### DB 마이그레이션

`AddPerformanceIndexes` 마이그레이션 적용 완료.
추가된 복합 인덱스:

| 인덱스명 | 테이블 | 컬럼 | 용도 |
|----------|--------|------|------|
| IX_PlayerRecord_CharacterId_Dps | PlayerRecord | CharacterId, Dps | 랭킹 쿼리 최적화 |
| IX_CombatSession_DungeonId_Timestamp | CombatSession | DungeonId, Timestamp | 던전별 최신순 조회 |
| IX_Character_Name | Character | Name | 캐릭터 검색 LIKE 쿼리 |

---

## 수동 검증 필요 항목

서버 및 Docker 환경이 실행되지 않아 아래 항목은 수동 검증이 필요합니다.

### 반응형 디자인 검증

브라우저 개발자 도구에서 뷰포트 크기를 변경하며 각 breakpoint를 확인합니다.

| 뷰포트 | 확인 항목 | 상태 |
|--------|-----------|------|
| PC (1400px) | 사이드 필터 패널 표시 | ⬜ 미확인 |
| 태블릿 (900px) | 사이드 필터 숨김, 상단 드롭다운 표시 | ⬜ 미확인 |
| 모바일 (375px) | 테이블 가로 스크롤, 카드 1열 배치 | ⬜ 미확인 |
| 모바일 (375px) | 타임라인 차트 가로 스크롤 wrapper | ⬜ 미확인 |

### CORS 헤더 동작 확인

서버 실행 후 다음 명령으로 실제 CORS 헤더 동작을 확인합니다.

```
curl -X OPTIONS http://localhost:5000/api/records \
  -H "Origin: http://localhost:3000" \
  -H "Access-Control-Request-Method: POST" \
  -H "Access-Control-Request-Headers: Content-Type" \
  -v
```

예상: `Access-Control-Allow-Origin: http://localhost:3000` 헤더 포함

### UI 전체 플로우 검증

`dotnet run --project src/Aion2Info.Web` 실행 후:

1. `http://localhost:5000/` — 홈 페이지 정상 렌더링
2. `http://localhost:5000/rankings` — 랭킹 테이블 + 필터 패널 확인
3. `http://localhost:5000/records/{id}` — DPS 바 + 타임라인 그래프 확인
4. `http://localhost:5000/dungeons` — 던전 카드 목록 확인
5. 브라우저 콘솔 에러 없음 확인

---

## 코드 리뷰 결과

Sprint 7 구현 내용에 대한 코드 리뷰를 수행하였습니다. Critical/High 이슈 없음.

### 주요 변경 파일

- `src/Aion2Info.Web/Data/AppDbContext.cs` — 복합 인덱스 3종 추가 (Fluent API)
- `src/Aion2Info.Web/Services/RankingService.cs` — AsNoTracking 적용
- `src/Aion2Info.Web/Program.cs` — CORS 정책 AllowAion2Client 등록
- `src/Aion2Info.Web/Endpoints/RecordsEndpoints.cs` — `.RequireCors("AllowAion2Client")` 적용
- `src/Aion2Info.Web/wwwroot/css/site.css` — 반응형 미디어 쿼리 추가 (768px / 1199px)
- Razor 페이지 — 반응형 마크업 (chart-scroll-wrapper, dungeon-card-grid) 적용
- `tests/Aion2Info.Tests/CorsTests.cs` — CORS 검증 테스트 2개 신규 추가

### Medium 이슈 (추후 개선 참고)

1. **CORS 허용 도메인 하드코딩** (`Program.cs`)
   - `https://aion2info.example.com`이 플레이스홀더 상태로 남아 있음
   - Sprint 8 또는 배포 전 `appsettings.Production.json`으로 분리 권장

2. **`dungeon-card-grid` CSS/HTML 불일치** (`site.css` vs Razor 페이지)
   - `site.css`에서 `grid-template-columns`를 사용하지만 실제 Razor 페이지는 Bootstrap `row row-cols-*` 클래스를 사용
   - `dungeon-card-grid` CSS 클래스가 실제 렌더링에 영향을 주지 않을 수 있음
   - Bootstrap `row-cols-*` 패턴을 유지하거나 CSS Grid로 통일 필요

3. **`filter-topbar` 기본값 미정의** (`site.css`)
   - 태블릿/모바일에서 `display: flex !important`로 표시하지만, PC 해상도에서의 기본값 `display: none`이 CSS에 명시되지 않음
   - PC에서도 `.filter-topbar`가 표시될 수 있음 — 기본값 규칙 추가 권장:
     ```css
     .filter-topbar { display: none; }
     ```
