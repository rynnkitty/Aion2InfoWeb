using System.Net;
using Aion2Info.Tests.Helpers;

namespace Aion2Info.Tests;

/// <summary>CORS 응답 헤더 검증 테스트</summary>
public class CorsTests : IClassFixture<TestWebAppFactory>
{
    private readonly HttpClient _client;

    public CorsTests(TestWebAppFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task PostRecords_CORS_허용_오리진_preflight_성공()
    {
        // Preflight OPTIONS 요청 — 허용된 오리진
        var request = new HttpRequestMessage(HttpMethod.Options, "/api/records");
        request.Headers.Add("Origin", "http://localhost:3000");
        request.Headers.Add("Access-Control-Request-Method", "POST");
        request.Headers.Add("Access-Control-Request-Headers", "Content-Type");

        var response = await _client.SendAsync(request);

        // CORS preflight는 204 또는 200 반환
        Assert.True(
            response.StatusCode == HttpStatusCode.NoContent ||
            response.StatusCode == HttpStatusCode.OK,
            $"예상: 204/200, 실제: {response.StatusCode}"
        );

        // Access-Control-Allow-Origin 헤더 존재 확인
        Assert.True(
            response.Headers.Contains("Access-Control-Allow-Origin"),
            "Access-Control-Allow-Origin 헤더가 없습니다."
        );
    }

    [Fact]
    public async Task PostRecords_CORS_차단_오리진_헤더_없음()
    {
        // 허용되지 않은 오리진
        var request = new HttpRequestMessage(HttpMethod.Options, "/api/records");
        request.Headers.Add("Origin", "http://evil.example.com");
        request.Headers.Add("Access-Control-Request-Method", "POST");
        request.Headers.Add("Access-Control-Request-Headers", "Content-Type");

        var response = await _client.SendAsync(request);

        // 차단된 오리진은 Access-Control-Allow-Origin 헤더가 없어야 함
        Assert.False(
            response.Headers.Contains("Access-Control-Allow-Origin"),
            "차단된 오리진에 Access-Control-Allow-Origin 헤더가 존재합니다."
        );
    }
}
