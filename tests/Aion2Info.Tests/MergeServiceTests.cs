using Aion2Info.Tests.Helpers;
using Aion2Info.Web.Services;

namespace Aion2Info.Tests;

/// <summary>CombatMergeService 단위 테스트 — PRD 8절 시나리오 검증</summary>
public class MergeServiceTests : IDisposable
{
    private readonly Aion2Info.Web.Data.AppDbContext _db;
    private readonly CombatMergeService _service;

    public MergeServiceTests()
    {
        _db = TestDbHelper.CreateInMemoryDb();
        _service = new CombatMergeService(_db);
    }

    public void Dispose() => _db.Dispose();

    [Fact]
    public async Task 신규_업로드_시_새_세션이_생성된다()
    {
        var dto = DtoFactory.CreateValid();

        var (sessionId, merged, isDuplicate) = await _service.ProcessUploadAsync(dto);

        Assert.True(sessionId > 0);
        Assert.False(merged);
        Assert.False(isDuplicate);
        Assert.Equal(1, _db.CombatSessions.Count());
    }

    [Fact]
    public async Task 동일_전투_조건_충족_시_병합된다()
    {
        var baseTime = DateTime.UtcNow;
        var player1 = DtoFactory.CreatePlayer("플레이어1", 1, isUploader: true);
        var player2 = DtoFactory.CreatePlayer("플레이어2", 1);

        // 첫 번째 업로드
        var firstDto = DtoFactory.CreateValid(
            timestamp: baseTime,
            players: new() { player1, player2 });
        await _service.ProcessUploadAsync(firstDto);

        // 두 번째 업로드 — 타임스탬프 ±30초 이내, 동일 타겟, 파티원 겹침
        var secondUploader = DtoFactory.CreatePlayer("플레이어3", 1, isUploader: true);
        var secondDto = DtoFactory.CreateValid(
            timestamp: baseTime.AddSeconds(15),
            players: new() { player2, secondUploader }); // player2 겹침

        var (sessionId, merged, isDuplicate) = await _service.ProcessUploadAsync(secondDto);

        Assert.True(merged);
        Assert.False(isDuplicate);
        Assert.Equal(1, _db.CombatSessions.Count()); // 세션은 1개
        Assert.Equal(3, _db.PlayerRecords.Count());  // 플레이어는 3명
    }

    [Fact]
    public async Task 같은_업로더_재업로드_시_중복으로_처리된다()
    {
        var player = DtoFactory.CreatePlayer("업로더", 1, isUploader: true);
        var baseTime = DateTime.UtcNow;

        var dto1 = DtoFactory.CreateValid(timestamp: baseTime, players: new() { player });
        await _service.ProcessUploadAsync(dto1);

        // 같은 업로더가 동일 전투를 다시 업로드
        var dto2 = DtoFactory.CreateValid(timestamp: baseTime.AddSeconds(5), players: new() { player });

        var (_, _, isDuplicate) = await _service.ProcessUploadAsync(dto2);

        Assert.True(isDuplicate);
        Assert.Equal(1, _db.CombatSessions.Count()); // 새 세션 생성 안 됨
    }

    [Fact]
    public async Task 타임스탬프_31초_차이_시_별도_세션으로_생성된다()
    {
        var player = DtoFactory.CreatePlayer("플레이어1", 1, isUploader: true);
        var baseTime = DateTime.UtcNow;

        var dto1 = DtoFactory.CreateValid(timestamp: baseTime, players: new() { player });
        await _service.ProcessUploadAsync(dto1);

        // ±30초 경계 밖 (31초 차이)
        var dto2 = DtoFactory.CreateValid(timestamp: baseTime.AddSeconds(31), players: new() { player });

        var (sessionId, merged, isDuplicate) = await _service.ProcessUploadAsync(dto2);

        Assert.False(merged);
        Assert.False(isDuplicate);
        Assert.Equal(2, _db.CombatSessions.Count()); // 별도 세션 생성
    }

    [Fact]
    public async Task 파티원_미겹침_시_별도_세션으로_생성된다()
    {
        var baseTime = DateTime.UtcNow;

        // 첫 번째 파티
        var dto1 = DtoFactory.CreateValid(
            timestamp: baseTime,
            players: new() { DtoFactory.CreatePlayer("파티A1", 1, isUploader: true) });
        await _service.ProcessUploadAsync(dto1);

        // 두 번째 파티 — 동일 타겟, 타임스탬프 이내, 하지만 파티원 겹침 없음
        var dto2 = DtoFactory.CreateValid(
            timestamp: baseTime.AddSeconds(10),
            players: new() { DtoFactory.CreatePlayer("파티B1", 2, isUploader: true) });

        var (_, merged, _) = await _service.ProcessUploadAsync(dto2);

        Assert.False(merged);
        Assert.Equal(2, _db.CombatSessions.Count());
    }

    [Fact]
    public async Task 병합_시_TotalPartyDamage가_더_큰_값으로_갱신된다()
    {
        var baseTime = DateTime.UtcNow;
        var sharedPlayer = DtoFactory.CreatePlayer("공유플레이어", 1);

        var dto1 = DtoFactory.CreateValid(timestamp: baseTime, players: new() {
            DtoFactory.CreatePlayer("업로더1", 1, isUploader: true),
            sharedPlayer
        });
        dto1.TotalPartyDamage = 500_000;
        await _service.ProcessUploadAsync(dto1);

        var dto2 = DtoFactory.CreateValid(timestamp: baseTime.AddSeconds(5), players: new() {
            DtoFactory.CreatePlayer("업로더2", 1, isUploader: true),
            sharedPlayer
        });
        dto2.TotalPartyDamage = 900_000; // 더 큰 값
        await _service.ProcessUploadAsync(dto2);

        var session = _db.CombatSessions.First();
        Assert.Equal(900_000, session.TotalPartyDamage);
    }
}
