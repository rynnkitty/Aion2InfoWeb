# Sprint 5 배포 체크리스트

**작성일:** 2026-04-02
**대상 브랜치:** sprint5 → main

---

## 자동 검증 완료 항목

- ✅ `dotnet build` — 경고 0, 오류 0 (2026-04-02 자동 실행)
- ✅ `dotnet test` — 18개 전체 통과 (2026-04-02 자동 실행)
  - GET /api/characters/{name}/{serverId} 통합 테스트 3개 통과
  - GET /api/search?q={query} 통합 테스트 2개 통과
  - 기존 테스트 13개 회귀 없음 확인

---

## 수동 검증 필요 항목

### 서버 기동

- ⬜ `dotnet run --project src/Aion2Info.Web` 실행 확인 (또는 `docker compose up --build`)
- ⬜ `http://localhost:5000` 접속 확인

### 캐릭터 프로필 페이지 검증

- ⬜ `/characters/{name}/{serverId}` 접속 — 상단 프로필 카드 렌더링 확인
  - 캐릭터명, 서버, 직업, 전투력, 전투력 점수 표시 여부
  - 존재하지 않는 캐릭터 접속 시 404/오류 페이지 처리 확인
- ⬜ 통계 요약 박스 — 최고 DPS, 평균 DPS, 평균 치명타율, 총 기록 수 표시 확인
- ⬜ Chart.js 일별 DPS 추이 라인 차트 정상 렌더링 확인 (최근 30일)
- ⬜ 최근 전투 기록 테이블 표시 확인
  - 테이블 행 클릭 시 `/records/{sessionId}` 이동 확인
- ⬜ 많이 사용한 스킬 테이블 표시 확인 (상위 10개)

### 검색 자동완성 검증

- ⬜ 네비게이션 바 검색 입력 필드 포커스 후 캐릭터명 입력
- ⬜ 300ms 디바운스 후 드롭다운 결과 표시 확인
- ⬜ 드롭다운 항목 (캐릭터명, 서버, 직업) 표시 확인
- ⬜ 드롭다운 항목 클릭 시 `/characters/{name}/{serverId}` 이동 확인
- ⬜ 검색 결과 없을 때 "검색 결과 없음" 메시지 표시 확인

### API 직접 검증 (선택)

```bash
# 캐릭터 프로필 API
curl http://localhost:5000/api/characters/{name}/{serverId}

# 검색 API
curl "http://localhost:5000/api/search?q=테스트"
```

---

## 배포 단계

- ⬜ main 브랜치 PR 머지 확인
- ⬜ IIS 배포 (Windows Server): `dotnet publish -c Release -o /publish` 후 IIS 사이트 업데이트
- ⬜ 운영 DB 스키마 확인 (Sprint 5는 신규 마이그레이션 없음 — 스키마 변경 없음)

---

## 알려진 이슈 / 기술 부채

- EF Core `MultipleCollectionIncludeWarning` — CharacterProfileService 및 기존 RecordDetailService에서 발생. `AsSplitQuery()` 적용으로 해결 가능. Sprint 6 성능 최적화 시 처리 예정.
