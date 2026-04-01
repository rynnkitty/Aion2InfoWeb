# Sprint 1 배포 체크리스트

**스프린트:** Sprint 1 — 프로젝트 구조 + 데이터 모델
**작성일:** 2026-04-01

---

## 자동 검증 완료

- ✅ `dotnet build Aion2Info.sln` — 빌드 성공 (경고 0, 오류 0)
- ✅ 코드 리뷰 완료 — Critical/High 이슈 없음

## 수동 검증 필요

> Sprint 1은 데이터 모델 정의 단계이므로 API 엔드포인트가 없어 런타임 검증 항목이 제한적입니다.

- ⬜ `dotnet ef database update` 로 SQLite DB 생성 확인
  ```bash
  cd src/Aion2Info.Web
  dotnet ef database update
  # aion2info.db 파일 생성 확인
  ```

- ⬜ `dotnet run` 으로 앱 실행 확인
  ```bash
  cd src/Aion2Info.Web
  dotnet run
  # http://localhost:5000 접속 → "Aion2Info API is running." 메시지 확인
  ```

- ⬜ SQLite DB 스키마 검증 (선택사항)
  ```bash
  sqlite3 src/Aion2Info.Web/aion2info.db ".tables"
  # 테이블 7개 + __EFMigrationsHistory 확인
  ```

## PR 머지 후 작업

- ⬜ main 브랜치에서 빌드 재확인
- ⬜ Sprint 2 계획 수립 진행
