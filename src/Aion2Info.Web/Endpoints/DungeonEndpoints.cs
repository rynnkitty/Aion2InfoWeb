using Aion2Info.Web.Services;

namespace Aion2Info.Web.Endpoints;

/// <summary>던전 통계 Minimal API 엔드포인트</summary>
public static class DungeonEndpoints
{
    public static void MapDungeonEndpoints(this WebApplication app)
    {
        app.MapGet("/api/dungeons/{dungeonId:int}/stats", async (
            int dungeonId,
            DungeonService svc) =>
        {
            var stats = await svc.GetDungeonStatsAsync(dungeonId);
            return stats is null ? Results.NotFound() : Results.Ok(stats);
        }).WithName("GetDungeonStats");
    }
}
