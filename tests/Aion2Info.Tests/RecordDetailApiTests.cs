using System.Net;
using System.Net.Http.Json;
using Aion2Info.Tests.Helpers;
using Aion2Info.Web.Dtos;

namespace Aion2Info.Tests;

/// <summary>GET /api/records/{sessionId} 및 /timeline 통합 테스트</summary>
public class RecordDetailApiTests : IClassFixture<TestWebAppFactory>
{
    private readonly HttpClient _client;

    public RecordDetailApiTests(TestWebAppFactory factory)
    {
        _client = factory.CreateClient();
    }

    // 업로드 후 sessionId 반환 헬퍼 — 테스트마다 고유한 타겟명 사용
    private async Task<int> UploadAndGetSessionIdAsync()
    {
        var uniqueTarget = $"테스트보스_{Guid.NewGuid():N}";
        var dto = DtoFactory.CreateValid(target: uniqueTarget);
        var response = await _client.PostAsJsonAsync("/api/records", dto);
        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<CombatRecordResponseDto>();
        return result!.SessionId;
    }

    [Fact]
    public async Task GET_api_records_sessionId_존재하는_세션_200_반환()
    {
        var sessionId = await UploadAndGetSessionIdAsync();

        var response = await _client.GetAsync($"/api/records/{sessionId}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var dto = await response.Content.ReadFromJsonAsync<RecordDetailDto>();
        Assert.NotNull(dto);
        Assert.Equal(sessionId, dto.Id);
        Assert.NotEmpty(dto.Players);
    }

    [Fact]
    public async Task GET_api_records_sessionId_없는_세션_404_반환()
    {
        var response = await _client.GetAsync("/api/records/99999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GET_api_records_sessionId_timeline_존재하는_세션_200_반환()
    {
        var sessionId = await UploadAndGetSessionIdAsync();

        var response = await _client.GetAsync($"/api/records/{sessionId}/timeline");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var dto = await response.Content.ReadFromJsonAsync<TimelineResponseDto>();
        Assert.NotNull(dto);
        Assert.Equal(sessionId, dto.SessionId);
    }

    [Fact]
    public async Task GET_api_records_sessionId_timeline_없는_세션_404_반환()
    {
        var response = await _client.GetAsync("/api/records/99999/timeline");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
