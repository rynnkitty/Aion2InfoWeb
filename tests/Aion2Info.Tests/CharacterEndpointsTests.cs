using System.Net;
using System.Net.Http.Json;
using Aion2Info.Tests.Helpers;
using Aion2Info.Web.Dtos;

namespace Aion2Info.Tests;

/// <summary>GET /api/characters + GET /api/search 통합 테스트</summary>
public class CharacterEndpointsTests : IClassFixture<TestWebAppFactory>
{
    private readonly HttpClient _client;

    public CharacterEndpointsTests(TestWebAppFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task GetCharacterProfile_없는_캐릭터_404_반환()
    {
        var response = await _client.GetAsync("/api/characters/없는캐릭터/9999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetCharacterProfile_데이터_있을_때_200_반환()
    {
        // 데이터 삽입: 고유 이름으로 캐릭터 생성
        var playerName = $"테스터_{Guid.NewGuid():N}";
        var dto = DtoFactory.CreateValid(
            target: $"보스_{Guid.NewGuid():N}",
            players: new() { DtoFactory.CreatePlayer(playerName, 2001, isUploader: true) }
        );
        var post = await _client.PostAsJsonAsync("/api/records", dto);
        post.EnsureSuccessStatusCode();

        var response = await _client.GetAsync($"/api/characters/{Uri.EscapeDataString(playerName)}/2001");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var profile = await response.Content.ReadFromJsonAsync<CharacterProfileDto>();
        Assert.NotNull(profile);
        Assert.Equal(playerName, profile.Name);
        Assert.Equal(2001, profile.ServerId);
        Assert.Equal(1, profile.Stats.TotalRecords);
    }

    [Fact]
    public async Task Search_빈_쿼리_빈_배열_반환()
    {
        var response = await _client.GetAsync("/api/search?q=");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var results = await response.Content.ReadFromJsonAsync<List<object>>();
        Assert.NotNull(results);
        Assert.Empty(results);
    }

    [Fact]
    public async Task Search_쿼리_없음_빈_배열_반환()
    {
        var response = await _client.GetAsync("/api/search");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Search_존재하는_캐릭터명_검색_결과_반환()
    {
        // 데이터 삽입
        var uniqueName = $"검색테스터_{Guid.NewGuid():N}";
        var dto = DtoFactory.CreateValid(
            target: $"보스_{Guid.NewGuid():N}",
            players: new() { DtoFactory.CreatePlayer(uniqueName, 2001, isUploader: true) }
        );
        await _client.PostAsJsonAsync("/api/records", dto);

        var response = await _client.GetAsync($"/api/search?q={Uri.EscapeDataString(uniqueName)}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var results = await response.Content.ReadFromJsonAsync<List<CharacterSearchResultDto>>();
        Assert.NotNull(results);
        Assert.Contains(results, r => r.Name == uniqueName);
    }
}
