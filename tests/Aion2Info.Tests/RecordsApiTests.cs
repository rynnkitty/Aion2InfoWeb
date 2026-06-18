using System.Net;
using System.Net.Http.Json;
using Aion2Info.Tests.Helpers;
using Aion2Info.Web.Dtos;

namespace Aion2Info.Tests;

/// <summary>POST /api/records 통합 테스트 — 실제 HTTP 요청으로 엔드포인트 동작을 검증한다.</summary>
public class RecordsApiTests : IClassFixture<TestWebAppFactory>
{
    private readonly HttpClient _client;

    public RecordsApiTests(TestWebAppFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task POST_api_records_정상_업로드_시_200_신규생성_응답()
    {
        var dto = DtoFactory.CreateValid();

        var response = await _client.PostAsJsonAsync("/api/records", dto);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<CombatRecordResponseDto>();
        Assert.NotNull(result);
        Assert.True(result.SessionId > 0);
        Assert.False(result.Merged);
    }

    [Fact]
    public async Task POST_api_records_필수필드_누락_시_400_응답()
    {
        // Target 이 빈 문자열 — Required 검증 실패
        var dto = new CombatRecordUploadDto
        {
            Id = "test-id",
            Timestamp = DateTime.UtcNow,
            ElapsedSeconds = 60,
            TotalPartyDamage = 100_000,
            Target = "",
            Players = new() { DtoFactory.CreatePlayer("테스터", 1, isUploader: true) }
        };

        var response = await _client.PostAsJsonAsync("/api/records", dto);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task POST_api_records_같은_업로더_재업로드_시_409_응답()
    {
        var baseTime = DateTime.UtcNow;
        // 고유한 이름 사용 — 다른 테스트와 데이터 충돌 방지
        var uniqueSuffix = Guid.NewGuid().ToString("N")[..8];
        var player = DtoFactory.CreatePlayer($"업로더_{uniqueSuffix}", 99, isUploader: true);

        var dto1 = DtoFactory.CreateValid(
            target: $"보스_{Guid.NewGuid().ToString("N")[..6]}",
            timestamp: baseTime,
            players: new() { player });
        var firstResponse = await _client.PostAsJsonAsync("/api/records", dto1);
        Assert.Equal(HttpStatusCode.OK, firstResponse.StatusCode);

        // 동일 업로더 재업로드 (±30초 이내, 동일 타겟)
        var dto2 = DtoFactory.CreateValid(
            target: dto1.Target,
            timestamp: baseTime.AddSeconds(5),
            players: new() { player });
        var response = await _client.PostAsJsonAsync("/api/records", dto2);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }
}
