using System.Net;
using System.Net.Http.Json;
using Aion2Info.Tests.Helpers;
using Aion2Info.Web.Dtos;

namespace Aion2Info.Tests;

/// <summary>GET /api/dungeons/{dungeonId}/stats 통합 테스트</summary>
public class DungeonEndpointsTests : IClassFixture<TestWebAppFactory>
{
    private readonly HttpClient _client;

    public DungeonEndpointsTests(TestWebAppFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task GetDungeonStats_없는_던전_404_반환()
    {
        var response = await _client.GetAsync("/api/dungeons/9999/stats");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetDungeonStats_데이터_있을_때_200_반환()
    {
        var dto1 = DtoFactory.CreateValid(
            target: "리카온",
            dungeonId: 101,
            dungeonName: "카이나조스 성채",
            players: new() { DtoFactory.CreatePlayer("테스터A", 2001, isUploader: true) }
        );
        var dto2 = DtoFactory.CreateValid(
            target: "리카온",
            dungeonId: 101,
            dungeonName: "카이나조스 성채",
            players: new() { DtoFactory.CreatePlayer("테스터B", 2002, isUploader: true) }
        );
        (await _client.PostAsJsonAsync("/api/records", dto1)).EnsureSuccessStatusCode();
        (await _client.PostAsJsonAsync("/api/records", dto2)).EnsureSuccessStatusCode();

        var response = await _client.GetAsync("/api/dungeons/101/stats");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var stats = await response.Content.ReadFromJsonAsync<DungeonStatsDto>();
        Assert.NotNull(stats);
        Assert.Equal(101, stats.DungeonId);
        Assert.Equal("카이나조스 성채", stats.DungeonName);
        Assert.Equal(2, stats.TotalRecords);
        Assert.NotEmpty(stats.BossStats);
        Assert.NotEmpty(stats.JobDistribution);
    }

    [Fact]
    public async Task GetDungeonStats_TopRecords_최대_10건_반환()
    {
        for (int i = 0; i < 11; i++)
        {
            var dto = DtoFactory.CreateValid(
                target: "보스X",
                dungeonId: 202,
                dungeonName: "테스트던전",
                players: new() { DtoFactory.CreatePlayer($"플레이어{i}", 3000 + i, isUploader: true) }
            );
            (await _client.PostAsJsonAsync("/api/records", dto)).EnsureSuccessStatusCode();
        }

        var response = await _client.GetAsync("/api/dungeons/202/stats");
        var stats = await response.Content.ReadFromJsonAsync<DungeonStatsDto>();

        Assert.NotNull(stats);
        Assert.True(stats.TopRecords.Count <= 10, $"TopRecords는 최대 10건이어야 하지만 {stats.TopRecords.Count}건");
    }
}
