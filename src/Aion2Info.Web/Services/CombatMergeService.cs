using Microsoft.EntityFrameworkCore;
using Aion2Info.Web.Data;
using Aion2Info.Web.Dtos;
using Aion2Info.Web.Models;

namespace Aion2Info.Web.Services;

/// <summary>전투 기록 병합 서비스 — PRD 8절 기준 동일 전투 판별 및 병합 처리</summary>
public class CombatMergeService
{
    private readonly AppDbContext _db;

    public CombatMergeService(AppDbContext db)
    {
        _db = db;
    }

    /// <summary>업로드 처리: 신규 생성, 병합, 중복 거부 중 하나를 수행한다.</summary>
    /// <returns>(SessionId, Merged, IsDuplicate)</returns>
    public async Task<(int SessionId, bool Merged, bool IsDuplicate)> ProcessUploadAsync(CombatRecordUploadDto dto)
    {
        var uploader = dto.Players.FirstOrDefault(p => p.IsUploader);

        // 후보 세션 조회: 타임스탬프 ±30초 + 동일 타겟
        var windowStart = dto.Timestamp.AddSeconds(-30);
        var windowEnd = dto.Timestamp.AddSeconds(30);

        var candidates = await _db.CombatSessions
            .Include(s => s.PlayerRecords)
                .ThenInclude(pr => pr.Character)
            .Include(s => s.TimelineEntries)
            .Where(s => s.Target == dto.Target &&
                        s.Timestamp >= windowStart &&
                        s.Timestamp <= windowEnd)
            .ToListAsync();

        // 업로드 요청의 파티원 키 집합
        var dtoPartyKeys = dto.Players
            .Select(p => (p.Name, p.ServerId))
            .ToHashSet();

        // 파티원 1명 이상 겹치는 첫 번째 후보를 병합 대상으로 선택
        CombatSession? mergeTarget = null;
        foreach (var candidate in candidates)
        {
            var candidateKeys = candidate.PlayerRecords
                .Select(pr => (pr.Character.Name, pr.Character.ServerId))
                .ToHashSet();

            if (dtoPartyKeys.Any(k => candidateKeys.Contains(k)))
            {
                mergeTarget = candidate;
                break;
            }
        }

        if (mergeTarget != null)
        {
            // 같은 업로더 재업로드 → 409
            if (uploader != null)
            {
                var isDuplicate = mergeTarget.PlayerRecords.Any(pr =>
                    pr.IsUploader &&
                    pr.Character.Name == uploader.Name &&
                    pr.Character.ServerId == uploader.ServerId);

                if (isDuplicate)
                    return (mergeTarget.Id, false, true);
            }

            await MergeSessionAsync(mergeTarget, dto);
            return (mergeTarget.Id, true, false);
        }

        var sessionId = await CreateSessionAsync(dto);
        return (sessionId, false, false);
    }

    /// <summary>기존 세션에 누락 플레이어를 추가하고 TotalPartyDamage를 갱신한다.</summary>
    private async Task MergeSessionAsync(CombatSession session, CombatRecordUploadDto dto)
    {
        // TotalPartyDamage: 더 큰 값으로 갱신
        if (dto.TotalPartyDamage > session.TotalPartyDamage)
            session.TotalPartyDamage = dto.TotalPartyDamage;

        // 기존 세션의 파티원 키 집합
        var existingKeys = session.PlayerRecords
            .Select(pr => (pr.Character.Name, pr.Character.ServerId))
            .ToHashSet();

        // 누락 플레이어 추가
        foreach (var playerDto in dto.Players)
        {
            if (existingKeys.Contains((playerDto.Name, playerDto.ServerId)))
                continue;

            var character = await UpsertCharacterAsync(playerDto);
            var playerRecord = MapPlayerRecord(playerDto, session.Id, character.Id);
            _db.PlayerRecords.Add(playerRecord);
        }

        // Timeline: 선착순 유지 — 기존 타임라인이 없을 때만 추가
        if (!session.TimelineEntries.Any() && dto.Timeline != null)
        {
            foreach (var t in dto.Timeline)
            {
                _db.TimelineEntries.Add(new TimelineEntry
                {
                    CombatSessionId = session.Id,
                    Second = t.Second,
                    PlayersJson = t.PlayersJson
                });
            }
        }

        await _db.SaveChangesAsync();
    }

    /// <summary>신규 CombatSession을 생성하고 모든 하위 레코드를 저장한다.</summary>
    private async Task<int> CreateSessionAsync(CombatRecordUploadDto dto)
    {
        var session = new CombatSession
        {
            ClientId = dto.Id,
            Timestamp = dto.Timestamp,
            ElapsedSeconds = dto.ElapsedSeconds,
            TotalPartyDamage = dto.TotalPartyDamage,
            Target = dto.Target,
            TargetMaxHp = dto.TargetMaxHp,
            DungeonId = dto.DungeonId,
            DungeonName = dto.DungeonName,
            CreatedAt = DateTime.UtcNow
        };

        _db.CombatSessions.Add(session);
        await _db.SaveChangesAsync(); // PK 획득

        foreach (var playerDto in dto.Players)
        {
            var character = await UpsertCharacterAsync(playerDto);
            var playerRecord = MapPlayerRecord(playerDto, session.Id, character.Id);
            _db.PlayerRecords.Add(playerRecord);
        }

        if (dto.Timeline != null)
        {
            foreach (var t in dto.Timeline)
            {
                _db.TimelineEntries.Add(new TimelineEntry
                {
                    CombatSessionId = session.Id,
                    Second = t.Second,
                    PlayersJson = t.PlayersJson
                });
            }
        }

        if (dto.BossDebuffs != null)
        {
            foreach (var d in dto.BossDebuffs)
            {
                _db.BossDebuffRecords.Add(new BossDebuffRecord
                {
                    CombatSessionId = session.Id,
                    BuffId = d.BuffId,
                    Name = d.Name,
                    IconUrl = d.IconUrl,
                    UptimeSeconds = d.UptimeSeconds,
                    UptimePercent = d.UptimePercent,
                    CasterName = d.CasterName
                });
            }
        }

        await _db.SaveChangesAsync();
        return session.Id;
    }

    /// <summary>캐릭터 upsert — (Name, ServerId) 기준으로 없으면 생성, 있으면 LastSeenAt/CombatPower 갱신</summary>
    private async Task<Character> UpsertCharacterAsync(PlayerUploadDto playerDto)
    {
        var character = await _db.Characters
            .FirstOrDefaultAsync(c => c.Name == playerDto.Name && c.ServerId == playerDto.ServerId);

        if (character == null)
        {
            character = new Character
            {
                Name = playerDto.Name,
                ServerId = playerDto.ServerId,
                ServerName = playerDto.ServerName,
                JobCode = playerDto.JobCode,
                JobName = playerDto.JobName,
                CombatPower = playerDto.CombatPower,
                CombatScore = playerDto.CombatScore,
                LastSeenAt = DateTime.UtcNow
            };
            _db.Characters.Add(character);
            await _db.SaveChangesAsync();
        }
        else
        {
            character.LastSeenAt = DateTime.UtcNow;
            character.CombatPower = playerDto.CombatPower;
            character.CombatScore = playerDto.CombatScore;
            character.JobCode = playerDto.JobCode;
            character.JobName = playerDto.JobName;
        }

        return character;
    }

    /// <summary>PlayerUploadDto → PlayerRecord 엔티티 매핑</summary>
    private static PlayerRecord MapPlayerRecord(PlayerUploadDto playerDto, int sessionId, int characterId)
    {
        var record = new PlayerRecord
        {
            CombatSessionId = sessionId,
            CharacterId = characterId,
            TotalDamage = playerDto.TotalDamage,
            Dps = playerDto.Dps,
            WallDps = playerDto.WallDps,
            DamagePercent = playerDto.DamagePercent,
            CritRate = playerDto.CritRate,
            HealTotal = playerDto.HealTotal,
            IsUploader = playerDto.IsUploader,
            CombatPower = playerDto.CombatPower,
            CombatScore = playerDto.CombatScore
        };

        if (playerDto.TopSkills != null)
        {
            foreach (var skill in playerDto.TopSkills)
            {
                record.SkillRecords.Add(new SkillRecord
                {
                    SkillName = skill.SkillName,
                    SkillIconUrl = skill.SkillIconUrl,
                    SkillType = skill.SkillType,
                    Specs = skill.Specs,
                    TotalDamage = skill.TotalDamage,
                    Percent = skill.Percent,
                    Dps = skill.Dps,
                    HitCount = skill.HitCount,
                    CritCount = skill.CritCount,
                    BackCount = skill.BackCount,
                    HardHitCount = skill.HardHitCount,
                    PerfectCount = skill.PerfectCount,
                    MultiHitCount = skill.MultiHitCount,
                    BlockCount = skill.BlockCount,
                    EvadeCount = skill.EvadeCount,
                    MinDamage = skill.MinDamage,
                    MaxDamage = skill.MaxDamage,
                    AvgDamage = skill.AvgDamage
                });
            }
        }

        if (playerDto.BuffUptime != null)
        {
            foreach (var buff in playerDto.BuffUptime)
            {
                record.BuffRecords.Add(new BuffRecord
                {
                    BuffId = buff.BuffId,
                    Name = buff.Name,
                    IconUrl = buff.IconUrl,
                    UptimeSeconds = buff.UptimeSeconds,
                    UptimePercent = buff.UptimePercent
                });
            }
        }

        return record;
    }
}
