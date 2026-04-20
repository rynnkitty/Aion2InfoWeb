using Aion2Info.Web.Dtos;

namespace Aion2Info.Tests.Helpers;

/// <summary>테스트용 DTO 팩토리 — 기본값이 채워진 유효한 DTO를 반환한다.</summary>
public static class DtoFactory
{
    public static CombatRecordUploadDto CreateValid(
        string? id = null,
        DateTime? timestamp = null,
        string target = "리카온",
        List<PlayerUploadDto>? players = null,
        int? dungeonId = null,
        string? dungeonName = null)
    {
        return new CombatRecordUploadDto
        {
            Id = id ?? Guid.NewGuid().ToString(),
            Timestamp = timestamp ?? DateTime.UtcNow,
            ElapsedSeconds = 120,
            TotalPartyDamage = 1_000_000,
            Target = target,
            TargetMaxHp = 50_000_000,
            DungeonId = dungeonId,
            DungeonName = dungeonName,
            Players = players ?? new List<PlayerUploadDto> { CreatePlayer("테스터", 1, isUploader: true) }
        };
    }

    public static PlayerUploadDto CreatePlayer(
        string name,
        int serverId,
        bool isUploader = false,
        long dps = 5000)
    {
        return new PlayerUploadDto
        {
            EntityId = serverId * 1000 + name.GetHashCode() % 1000,
            Name = name,
            ServerId = serverId,
            ServerName = $"서버{serverId}",
            JobCode = 1,
            JobName = "전사",
            CombatPower = 10000,
            TotalDamage = dps * 120,
            Dps = dps,
            WallDps = dps,
            DamagePercent = 25.0,
            CritRate = 60.0,
            IsUploader = isUploader
        };
    }
}
