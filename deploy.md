# Sprint 2 배포 체크리스트

**스프린트:** Sprint 2 — 업로드 API + 병합 로직
**작성일:** 2026-04-01

---

## 자동 검증 완료

- ✅ `dotnet build Aion2Info.sln` — 빌드 성공 (경고 0, 오류 0)
- ✅ `dotnet test` — xUnit 9/9 통과 (단위 6 + 통합 3)
  - MergeServiceTests: 6/6 통과 (신규 생성, 병합, 중복, 타임스탬프 경계, 파티원 미겹침, TotalPartyDamage 갱신)
  - RecordsApiTests: 3/3 통과 (200 신규생성, 400 유효성 오류, 409 중복)
- ✅ 코드 리뷰 완료 — Critical 이슈 없음 (Important 3개 Sprint 3에서 수정 예정)

---

## 수동 검증 필요

### DB 마이그레이션 적용

- ⬜ `dotnet ef database update` — SQLite DB 생성 확인
  ```bash
  cd src/Aion2Info.Web
  dotnet ef database update
  # aion2info.db 파일 생성 확인
  ```

### 서버 실행 후 HTTP 검증

- ⬜ `dotnet run` 으로 앱 실행
  ```bash
  cd src/Aion2Info.Web
  dotnet run
  ```

- ⬜ 신규 업로드 → 200 OK, merged: false
  ```bash
  curl -s -X POST http://localhost:5000/api/records \
    -H "Content-Type: application/json" \
    -d '{
      "id": "client-001",
      "timestamp": "2026-04-01T10:00:00Z",
      "elapsedSeconds": 120,
      "totalPartyDamage": 500000,
      "target": "보스A",
      "targetMaxHp": 10000000,
      "players": [{
        "name": "테스터", "serverId": 1, "serverName": "카이네", "jobCode": 1, "jobName": "검사",
        "combatPower": 300000, "combatScore": 5000,
        "totalDamage": 500000, "dps": 4166, "wallDps": 4100,
        "damagePercent": 100, "critRate": 0.45, "healTotal": 0, "isUploader": true
      }]
    }'
  # 예상: {"sessionId":1,"merged":false}
  ```

- ⬜ 같은 업로더 재업로드 → 409 Conflict
  ```bash
  # 동일 요청 재전송
  # 예상: 409 {"error":"같은 업로더가 이미 이 전투를 업로드했습니다."}
  ```

- ⬜ 다른 업로더 동일 전투 업로드 → 200 OK, merged: true
  ```bash
  # id 다르게, 동일 타겟, ±30초 이내, 플레이어 1명 이상 겹침
  # 예상: {"sessionId":1,"merged":true}
  ```

- ⬜ 필수 필드 누락 → 400 Bad Request
  ```bash
  curl -s -X POST http://localhost:5000/api/records \
    -H "Content-Type: application/json" \
    -d '{"id":"test","target":"","players":[]}'
  # 예상: 400 {"error":"..."}
  ```

---

## PR 머지 후 작업

- ⬜ main 브랜치에서 빌드/테스트 재확인
- ⬜ Sprint 3 계획 수립 진행 (Phase 2: 프론트엔드 + 조회 API)

---

## Sprint 3에서 수정 예정 (코드 리뷰 Important 이슈)

- ⬜ `CombatMergeService.ProcessUploadAsync` 트랜잭션 적용
- ⬜ EF Core `AsSplitQuery()` 추가 (MultipleCollectionIncludeWarning 해소)
- ⬜ `UpsertCharacterAsync` 동시성 예외 처리 추가
