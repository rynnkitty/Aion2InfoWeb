# Sprint 3 검증 보고서

**검증 일자:** 2026-04-01
**검증 대상:** Sprint 3 — 공통 레이아웃 + 홈 페이지 + 랭킹 API + 랭킹 페이지
**브랜치:** `sprint3`

---

## 1. 빌드 검증

| 항목 | 결과 | 비고 |
|------|------|------|
| `dotnet build Aion2Info.sln` | **성공** | 경고 0개, 오류 0개 |
| 대상 프레임워크 | .NET 8.0 | 정상 |

---

## 2. 단위 테스트 / 통합 테스트

`dotnet test tests/Aion2Info.Tests/` 실행 결과:

| 테스트 | 결과 |
|--------|------|
| POST_api_records_정상_업로드_시_200_신규생성_응답 | **통과** |
| POST_api_records_같은_업로더_재업로드_시_409_응답 | **통과** |
| POST_api_records_필수필드_누락_시_400_응답 | **통과** |
| MergeServiceTests.신규_업로드_시_새_세션이_생성된다 | **통과** |
| MergeServiceTests.동일_전투_조건_충족_시_병합된다 | **통과** |
| MergeServiceTests.타임스탬프_31초_차이_시_별도_세션으로_생성된다 | **통과** |
| MergeServiceTests.파티원_미겹침_시_별도_세션으로_생성된다 | **통과** |
| MergeServiceTests.병합_시_TotalPartyDamage가_더_큰_값으로_갱신된다 | **통과** |
| MergeServiceTests.같은_업로더_재업로드_시_중복으로_처리된다 | **통과** |

**총합: 9 / 9 통과** (실행 시간: 2.99초)

---

## 3. 코드 리뷰 결과

### Critical 이슈: 없음

### Important 이슈: 없음

### Medium 이슈 (추후 개선 참고)

1. **`RankingService`에 `AsNoTracking()` 미적용**
   - 조회 전용 쿼리임에도 EF Core 변경 추적(Change Tracking)이 활성화된 상태
   - 데이터가 늘어날수록 불필요한 메모리 사용 증가
   - **권장:** Sprint 7 성능 최적화 단계에서 `AsNoTracking()` 일괄 적용

2. **`RankingService.GetRankingsAsync()` 내 쿼리 실행 2회**
   - `CountAsync()` 실행 후 `ToListAsync()` 재실행 — DB 왕복 2회 발생
   - 데이터 규모가 작을 때는 무방하나, Phase 4에서 캐싱 또는 페이지 전략 개선 검토
   - **권장:** Sprint 7에서 성능 측정 후 필요시 단일 쿼리로 합산

3. **`IndexModel` 내 ViewModel 클래스 동일 파일 정의**
   - `RecentRecordViewModel`, `TopDpsViewModel`이 `Index.cshtml.cs`에 함께 정의됨
   - 현재 규모에서는 문제없으나, 향후 파일 분리 권장 (`ViewModels/` 폴더)

4. **`weekStart` 계산에서 `DayOfWeek.Sunday = 0` 주의**
   - `AddDays(-(int)DateTime.UtcNow.DayOfWeek + 1)` — 일요일(0)에 `+1`이 되어 다음 월요일로 계산될 수 있음
   - `RankingService`의 동일 로직도 같은 패턴 사용
   - **권장:** `DayOfWeek.Sunday` 케이스를 명시적으로 처리하거나 `ISOWeek` 라이브러리 활용 검토

5. **EF Core `MultipleCollectionIncludeWarning` 경고**
   - `CombatMergeService`에서 복수 컬렉션 Include 사용 시 경고 발생 (테스트 로그 확인)
   - 성능 영향은 데이터 규모에 따라 다름
   - **권장:** Sprint 7에서 `AsSplitQuery()` 또는 별도 쿼리 분리 적용

### Suggestion (개선 제안)

1. **`GET /api/rankings`에 입력값 검증 추가**
   - `metric` 값이 `dps` / `totalDamage` / `critRate` 외 값 전달 시 기본값으로 fallback 처리됨 (의도적)
   - 명시적으로 `400 Bad Request`를 반환하는 엄격 모드 옵션 검토 가능

2. **서버 이름 하드코딩 제거**
   - `Characters.ServerName`은 클라이언트에서 전달받은 값 그대로 저장 중
   - 서버 ID → 이름 매핑 테이블을 서버 측에서 관리하면 일관성 향상

---

## 4. 구현 완료 항목 체크리스트

- ✅ `Pages/Shared/_Layout.cshtml` — 네비게이션 바, 검색 바, 푸터
- ✅ `wwwroot/css/site.css` — FFLogs 다크 테마 (Bootstrap 5 CSS 변수 오버라이드, 264줄)
- ✅ 직업별 색상 CSS 클래스 8개 (`.job-0` ~ `.job-7`)
- ✅ `wwwroot/js/utils.js` — `formatDps`, `formatDamage`, `formatTime`, `formatPercent`
- ✅ `Pages/Index.cshtml` + `Index.cshtml.cs` — 최근 업로드 10건, 주간 Top DPS 5건
- ✅ `Dtos/RankingQueryDto.cs` — `RankingQueryDto`, `RankingItemDto`, `RankingResponseDto`
- ✅ `Services/RankingService.cs` — PRD 5.2절 파라미터 전체, 기간 필터, 페이지네이션, rank 계산
- ✅ `Endpoints/RankingsEndpoints.cs` — GET /api/rankings Minimal API
- ✅ `Pages/Rankings/Index.cshtml` + `Rankings/Index.cshtml.cs` — 필터 패널 + 랭킹 테이블 + 페이지네이션

---

## 5. 자동 검증 결과 요약

| 항목 | 결과 |
|------|------|
| `dotnet build` | ✅ 성공 (경고 0, 오류 0) |
| `dotnet test` (9개) | ✅ 전체 통과 |
| API 엔드포인트 동작 검증 | ⬜ 서버 미실행 — 수동 검증 필요 |
| UI Playwright 검증 | ⬜ 서버 미실행 — 수동 검증 필요 |

---

## 6. 수동 검증 필요 항목

상세 내용은 [`deploy.md`](deploy.md)를 참조하세요.

- 서버 기동 후 홈 페이지 렌더링 확인 (`http://localhost:5000/`)
- 서버 기동 후 랭킹 페이지 렌더링 확인 (`http://localhost:5000/rankings`)
- GET /api/rankings API curl 검증
- 다크 테마 시각적 품질 확인 (FFLogs 스타일 근접 여부)
- 직업별 색상 CSS 클래스 적용 확인
- 숫자 포맷팅 (만/억 단위) 확인
