using System.Text.Json;
using Aion2Info.Web.Data;
using Aion2Info.Web.Dtos;
using Microsoft.EntityFrameworkCore;

namespace Aion2Info.Web.Services;

/// <summary>타임라인 데이터 조회 서비스</summary>
public class TimelineService(AppDbContext db)
{
    private record TimelinePlayerJson(string Name, long Damage, double Dps);

    public async Task<TimelineResponseDto?> GetTimelineAsync(int sessionId)
    {
        var session = await db.CombatSessions
            .Include(s => s.PlayerRecords)
                .ThenInclude(p => p.Character)
            .Include(s => s.TimelineEntries)
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == sessionId);

        if (session is null) return null;

        var players = session.PlayerRecords
            .OrderByDescending(p => p.Dps)
            .Select(p => new TimelinePlayerInfoDto(p.Character.Name, p.Character.JobCode))
            .ToList();

        var timeline = session.TimelineEntries
            .OrderBy(t => t.Second)
            .Select(t => new TimelineSecondDto(
                Second: t.Second,
                Players: ParsePlayersJson(t.PlayersJson)
            ))
            .ToList();

        return new TimelineResponseDto(
            SessionId: session.Id,
            ElapsedSeconds: session.ElapsedSeconds,
            Players: players,
            Timeline: timeline
        );
    }

    private static IReadOnlyList<TimelinePlayerDamageDto> ParsePlayersJson(string? json)
    {
        if (string.IsNullOrEmpty(json)) return [];

        var parsed = JsonSerializer.Deserialize<List<TimelinePlayerJson>>(json,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

        return parsed?.Select(p => new TimelinePlayerDamageDto(p.Name, p.Damage, p.Dps)).ToList()
               ?? [];
    }
}
