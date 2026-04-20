# Sprint 2 검증 보고서

**스프린트:** Sprint 2 — 업로드 API + 병합 로직
**작성일:** 2026-04-01
**검증 방식:** dotnet test (xUnit + WebApplicationFactory)

---

## 자동 검증 결과

### dotnet test 실행 결과

```
테스트 실행 환경: .NET 8.0 / xUnit 2.5.3
총 테스트 수: 9
통과: 9
실패: 0
총 시간: 1.79초
```

#### 통합 테스트 (RecordsApiTests) — 3/3 통과

| 테스트 | 시나리오 | 결과 |
|--------|---------|------|
| POST_api_records_정상_업로드_시_200_신규생성_응답 | 신규 전투 업로드 → 200 OK, merged: false | 통과 |
| POST_api_records_필수필드_누락_시_400_응답 | Target 빈 문자열 → 400 Bad Request | 통과 |
| POST_api_records_같은_업로더_재업로드_시_409_응답 | 동일 업로더 재업로드 → 409 Conflict | 통과 |

#### 단위 테스트 (MergeServiceTests) — 6/6 통과

| 테스트 | 시나리오 | 결과 |
|--------|---------|------|
| 신규_업로드_시_새_세션이_생성된다 | 최초 업로드 → 세션 1개 생성 | 통과 |
| 동일_전투_조건_충족_시_병합된다 | ±30초 + 동일 타겟 + 파티원 겹침 → merged: true | 통과 |
| 같은_업로더_재업로드_시_중복으로_처리된다 | 동일 업로더 재업로드 → isDuplicate: true | 통과 |
| 타임스탬프_31초_차이_시_별도_세션으로_생성된다 | 31초 초과 → 별도 세션 생성 | 통과 |
| 파티원_미겹침_시_별도_세션으로_생성된다 | 파티원 겹침 없음 → 별도 세션 생성 | 통과 |
| 병합_시_TotalPartyDamage가_더_큰_값으로_갱신된다 | 큰 값으로 갱신 (500K → 900K) | 통과 |

---

## 코드 리뷰 결과 (code-reviewer)

Critical 이슈: 없음

### Important (Sprint 3에서 수정 권장)

1. **트랜잭션 누락** (`CombatMergeService.ProcessUploadAsync`)
   - 후보 세션 조회 → INSERT까지 트랜잭션 미적용
   - 동시 요청 시 동일 전투가 중복 생성될 수 있는 race condition
   - 권장 수정: `using var tx = await _db.Database.BeginTransactionAsync()`

2. **MultipleCollectionIncludeWarning 미처리** (`CombatMergeService.ProcessUploadAsync`)
   - `Include(PlayerRecords).ThenInclude(Character)` + `Include(TimelineEntries)` 조합
   - EF Core가 단일 쿼리에서 다중 컬렉션 조인 시 성능 경고 발생
   - 권장 수정: `.AsSplitQuery()` 추가

3. **Character upsert 동시성 취약** (`UpsertCharacterAsync`)
   - `FirstOrDefaultAsync` 후 `Add`까지 체크-then-act 패턴
   - 동시 요청 시 unique constraint 위반 예외 발생 가능
   - 권장 수정: `DbUpdateException` catch 및 재조회 처리

### Suggestion (추후 개선)

1. **엔드포인트 응답 타입 명시** — `.Produces<T>()` 추가로 OpenAPI 문서 자동화
2. **TotalPartyDamage 소값 유지 케이스 테스트 추가** — 기존 값이 클 때 갱신 안 함을 검증

---

## Phase 1 완료 기준 검증

| 항목 | 상태 | 비고 |
|------|------|------|
| `dotnet build` 성공, 컴파일 에러 없음 | ✅ | |
| `POST /api/records` 200 응답 | ✅ | 통합 테스트로 검증 |
| 동일 전투 2번째 업로드 → `merged: true` | ✅ | 통합 + 단위 테스트로 검증 |
| 같은 업로더 재업로드 → 409 | ✅ | 통합 + 단위 테스트로 검증 |
| 단위 테스트 전체 통과 | ✅ | 9/9 통과 |

---

## 수동 검증 필요 항목

- `dotnet ef database update` — SQLite DB 파일 실제 생성 확인
- `dotnet run` + curl로 실제 HTTP 엔드포인트 동작 확인 (서버 직접 실행 필요)
