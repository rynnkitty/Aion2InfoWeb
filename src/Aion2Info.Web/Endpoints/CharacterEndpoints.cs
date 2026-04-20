using Aion2Info.Web.Services;

namespace Aion2Info.Web.Endpoints;

/// <summary>캐릭터 프로필 및 검색 Minimal API 엔드포인트</summary>
public static class CharacterEndpoints
{
    public static void MapCharacterEndpoints(this WebApplication app)
    {
        app.MapGet("/api/characters/{name}/{serverId:int}", async (
            string name,
            int serverId,
            CharacterProfileService svc) =>
        {
            var profile = await svc.GetProfileAsync(name, serverId);
            return profile is null ? Results.NotFound() : Results.Ok(profile);
        }).WithName("GetCharacterProfile");

        app.MapGet("/api/search", async (
            string? q,
            CharacterProfileService svc) =>
        {
            if (string.IsNullOrWhiteSpace(q))
                return Results.Ok(Array.Empty<object>());

            var results = await svc.SearchAsync(q);
            return Results.Ok(results);
        }).WithName("SearchCharacters");
    }
}
