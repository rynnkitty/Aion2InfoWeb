namespace Aion2Info.Web.Dtos;

public record TimelineResponseDto(
    int SessionId,
    double ElapsedSeconds,
    IReadOnlyList<TimelinePlayerInfoDto> Players,
    IReadOnlyList<TimelineSecondDto> Timeline
);

public record TimelinePlayerInfoDto(
    string Name,
    int JobCode
);

public record TimelineSecondDto(
    int Second,
    IReadOnlyList<TimelinePlayerDamageDto> Players
);

public record TimelinePlayerDamageDto(
    string Name,
    long Damage,
    double Dps
);
