using Aion2Info.Web.Dtos;
using Aion2Info.Web.Services;

namespace Aion2Info.Web.Endpoints;

public static class RankingsEndpoints
{
    public static WebApplication MapRankingsEndpoints(this WebApplication app)
    {
        app.MapGet("/api/rankings", async (
            int? dungeonId,
            string? target,
            int? jobCode,
            int? serverId,
            string? metric,
            string? period,
            int? page,
            int? pageSize,
            RankingService rankingService) =>
        {
            var query = new RankingQueryDto
            {
                DungeonId = dungeonId,
                Target    = target,
                JobCode   = jobCode,
                ServerId  = serverId,
                Metric    = metric   ?? "dps",
                Period    = period   ?? "all",
                Page      = page     ?? 1,
                PageSize  = pageSize ?? 50,
            };

            var result = await rankingService.GetRankingsAsync(query);
            return Results.Ok(result);
        })
        .WithName("GetRankings")
        .WithTags("Rankings");

        return app;
    }
}
