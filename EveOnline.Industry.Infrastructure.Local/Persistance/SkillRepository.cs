using System.Diagnostics;
using Dapper;
using EveOnline.Core.Ids;
using EveOnline.Industry.Domain.Aggregates;
using EveOnline.Industry.Domain.Repositories;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging;

namespace EveOnline.Industry.Infrastructure.Local.Persistance;

public class SkillRepository : ISkillRepository
{
    private readonly string _connectionString;
    private readonly ILogger<SkillRepository> _logger;

    public SkillRepository(LocalDbConnectionString connectionString, ILogger<SkillRepository> logger)
    {
        _connectionString = connectionString.Value;
        _logger = logger;
    }

    public async Task<List<CharacterSkill>> GetSkillsAsync(CharacterId characterId)
    {
        using var span = InfraObservability.Tracer.StartActivity("db.skill.get_all", ActivityKind.Internal);
        span?.SetTag("character.id", characterId.Value);
        _logger.LogDebug("Getting skills for character {CharacterId}", characterId.Value);
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();

        var rows = await connection.QueryAsync<CharacterSkillRow>(
            "SELECT * FROM character_skills WHERE character_id = @CharacterId ORDER BY group_name ASC, skill_name ASC",
            new { CharacterId = (long)characterId });

        return rows.Select(MapFromRow).ToList();
    }

    public async Task<(long TotalSp, long UnallocatedSp)> GetSkillSummaryAsync(CharacterId characterId)
    {
        using var span = InfraObservability.Tracer.StartActivity("db.skill.get_summary", ActivityKind.Internal);
        span?.SetTag("character.id", characterId.Value);
        _logger.LogDebug("Getting skill summary for character {CharacterId}", characterId.Value);
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();

        var row = await connection.QueryFirstOrDefaultAsync<CharacterSkillSummaryRow>(
            "SELECT * FROM character_skill_summaries WHERE character_id = @CharacterId",
            new { CharacterId = (long)characterId });

        return row is not null ? (row.total_sp, row.unallocated_sp) : (0, 0);
    }

    public async Task UpsertSkillsAsync(CharacterId characterId, List<CharacterSkill> skills, long totalSp, long unallocatedSp)
    {
        using var span = InfraObservability.Tracer.StartActivity("db.skill.upsert", ActivityKind.Internal);
        span?.SetTag("character.id", characterId.Value);
        span?.SetTag("skill.count", skills.Count);
        _logger.LogInformation("Upserting {SkillCount} skills for character {CharacterId}", skills.Count, characterId.Value);
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();

        // Delete existing skills for this character and replace
        await connection.ExecuteAsync(
            "DELETE FROM character_skills WHERE character_id = @CharacterId",
            new { CharacterId = (long)characterId }, transaction);

        if (skills.Count > 0)
        {
            const string sql = """
                INSERT INTO character_skills (
                    character_id, skill_id, skill_name, group_name, group_id,
                    active_skill_level, trained_skill_level, skillpoints_in_skill
                ) VALUES (
                    @CharacterId, @SkillId, @SkillName, @GroupName, @GroupId,
                    @ActiveSkillLevel, @TrainedSkillLevel, @SkillpointsInSkill
                )
                """;

            foreach (var skill in skills)
            {
                await connection.ExecuteAsync(sql, new
                {
                    CharacterId = (long)skill.CharacterId,
                    skill.SkillId,
                    skill.SkillName,
                    skill.GroupName,
                    skill.GroupId,
                    skill.ActiveSkillLevel,
                    skill.TrainedSkillLevel,
                    skill.SkillpointsInSkill
                }, transaction);
            }
        }

        // Upsert skill summary
        const string summarySql = """
            INSERT INTO character_skill_summaries (character_id, total_sp, unallocated_sp, synced_at)
            VALUES (@CharacterId, @TotalSp, @UnallocatedSp, @SyncedAt)
            ON CONFLICT(character_id) DO UPDATE SET
                total_sp = excluded.total_sp,
                unallocated_sp = excluded.unallocated_sp,
                synced_at = excluded.synced_at
            """;

        await connection.ExecuteAsync(summarySql, new
        {
            CharacterId = (long)characterId,
            TotalSp = totalSp,
            UnallocatedSp = unallocatedSp,
            SyncedAt = DateTimeOffset.UtcNow.ToString("o")
        }, transaction);

        await transaction.CommitAsync();
    }

    private static CharacterSkill MapFromRow(CharacterSkillRow row)
    {
        return new CharacterSkill
        {
            CharacterId = (CharacterId)row.character_id,
            SkillId = row.skill_id,
            SkillName = row.skill_name ?? "",
            GroupName = row.group_name ?? "",
            GroupId = row.group_id,
            ActiveSkillLevel = row.active_skill_level,
            TrainedSkillLevel = row.trained_skill_level,
            SkillpointsInSkill = row.skillpoints_in_skill
        };
    }

    // Dapper row DTOs — property names match SQL column names exactly
    private class CharacterSkillRow
    {
        public long character_id { get; set; }
        public int skill_id { get; set; }
        public string? skill_name { get; set; }
        public string? group_name { get; set; }
        public int group_id { get; set; }
        public int active_skill_level { get; set; }
        public int trained_skill_level { get; set; }
        public long skillpoints_in_skill { get; set; }
    }

    private class CharacterSkillSummaryRow
    {
        public long character_id { get; set; }
        public long total_sp { get; set; }
        public long unallocated_sp { get; set; }
        public string? synced_at { get; set; }
    }
}
