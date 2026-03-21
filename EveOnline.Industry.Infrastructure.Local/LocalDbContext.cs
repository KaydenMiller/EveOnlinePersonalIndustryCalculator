using EveOnline.Core.Ids;
using EveOnline.Industry.Domain.Aggregates;
using EveOnline.Industry.Domain.Aggregates.Asset;
using EveOnline.Industry.Domain.Aggregates.Market;
using EveOnline.Industry.Domain.Aggregates.MarketHistory;
using EveOnline.Industry.Domain.Entities.Ids;
using EveOnline.Industry.Infrastructure.Local.Persistance;
using Microsoft.EntityFrameworkCore;

namespace EveOnline.Industry.Infrastructure.Local;

public class LocalDbContext : DbContext
{
    public DbSet<Character> Characters { get; set; }
    public DbSet<AuthToken> AuthTokens { get; set; }
    public DbSet<StructureMarket> StructureMarkets { get; set; }
    public DbSet<MarketItem> MarketItems { get; set; }
    public DbSet<OrderInfo> OrderInfos { get; set; }
    public DbSet<MarketHistoryEntry> MarketHistory { get; set; }
    public DbSet<IndustryJob> IndustryJobs { get; set; }
    public DbSet<CharacterBlueprint> CharacterBlueprints { get; set; }
    public DbSet<CharacterSkill> CharacterSkills { get; set; }
    public DbSet<CharacterSkillSummary> CharacterSkillSummaries { get; set; }
    public DbSet<CharacterAsset> CharacterAssets { get; set; }

    public LocalDbContext()
    {
    }

    public LocalDbContext(DbContextOptions<LocalDbContext> options) : base(options)
    {
        
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder builder)
    {
        builder
            .Properties<AllianceId>()
            .HaveConversion<AllianceIdValueConverter>();
        builder
            .Properties<AttributeId>()
            .HaveConversion<AttributeIdValueConverter>();
        builder
            .Properties<CharacterId>()
            .HaveConversion<CharacterIdValueConverter>();
        builder
            .Properties<EffectId>()
            .HaveConversion<EffectIdValueConverter>();
        builder
            .Properties<FactionId>()
            .HaveConversion<FactionIdValueConverter>();
        builder
            .Properties<GroupId>()
            .HaveConversion<GroupIdValueConverter>();
        builder
            .Properties<ItemId>()
            .HaveConversion<ItemIdValueConverter>();
        builder
            .Properties<MarketGroupId>()
            .HaveConversion<MarketGroupIdValueConverter>();
        builder
            .Properties<RegionId>()
            .HaveConversion<RegionIdValueConverter>();
        builder
            .Properties<SolarSystemId>()
            .HaveConversion<SolarSystemIdValueConverter>();
        builder
            .Properties<TypeId>()
            .HaveConversion<TypeIdValueConverter>();
        
        builder
            .Properties<FacilityId>()
            .HaveConversion<FacilityIdValueConverter>();
        builder
            .Properties<LocationId>()
            .HaveConversion<LocationIdValueConverter>();
        builder
            .Properties<OrderId>()
            .HaveConversion<OrderIdValueConverter>();
        builder
            .Properties<OwnerId>()
            .HaveConversion<OwnerIdValueConverter>();
        builder
            .Properties<SkillId>()
            .HaveConversion<SkillIdValueConverter>();
        builder
            .Properties<WalletJournalId>()
            .HaveConversion<WalletJournalIdValueConverter>();
        builder
            .Properties<CorporationId>()
            .HaveConversion<CorporationIdValueConverter>();
        builder
            .Properties<WalletJournalContextId>()
            .HaveConversion<WalletJournalContextIdValueConverter>();
        builder
            .Properties<StructureId>()
            .HaveConversion<StructureIdValueConverter>();
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        builder.Entity<Character>()
            .HasKey(x => x.Id);
        builder.Entity<Character>()
            .HasIndex(x => x.EsiCharacterId)
            .IsUnique();
        builder.Entity<Character>()
            .HasOne(x => x.AuthToken)
            .WithOne(x => x.Character)
            .HasForeignKey<AuthToken>(x => x.CharacterId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<AuthToken>()
            .HasKey(x => x.Id);

        // StructureMarket aggregate
        builder.Entity<StructureMarket>(e =>
        {
            e.ToTable("structure_markets");
            e.HasKey(x => x.Id);
            e.HasMany(x => x.Items)
                .WithOne()
                .HasForeignKey(x => x.StructureId)
                .OnDelete(DeleteBehavior.Cascade);
            e.Navigation(x => x.Items).UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        builder.Entity<MarketItem>(e =>
        {
            e.ToTable("market_items");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).ValueGeneratedOnAdd();
            e.Property(x => x.CategoryPathRaw).HasColumnName("category_path");
            e.Ignore(x => x.CategoryPath);
            e.Ignore(x => x.BuyOrders);
            e.Ignore(x => x.SellOrders);
            e.Ignore(x => x.BestBuyPrice);
            e.Ignore(x => x.BestSellPrice);
            e.Ignore(x => x.TotalBuyVolume);
            e.Ignore(x => x.TotalSellVolume);
            e.HasMany(x => x.Orders)
                .WithOne()
                .HasForeignKey(x => x.MarketItemId)
                .OnDelete(DeleteBehavior.Cascade);
            e.Navigation(x => x.Orders).UsePropertyAccessMode(PropertyAccessMode.Field);

            // Composite index for aggregate queries that filter by structure and group by type
            e.HasIndex(x => new { x.StructureId, x.TypeId });
        });

        builder.Entity<OrderInfo>(e =>
        {
            e.ToTable("order_infos");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).ValueGeneratedNever();

            // Covering index for aggregate queries: lets SQLite answer MIN/MAX/SUM
            // on Price and VolumeRemaining entirely from the index
            e.HasIndex(x => new { x.MarketItemId, x.IsBuyOrder, x.Price, x.VolumeRemaining });
        });

        builder.Entity<MarketHistoryEntry>(e =>
        {
            e.ToTable("market_history");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).ValueGeneratedOnAdd();

            // Unique constraint: one entry per (region, type, date)
            e.HasIndex(x => new { x.RegionId, x.TypeId, x.EntryDate }).IsUnique();

            // Lookup index for querying recent history
            e.HasIndex(x => new { x.RegionId, x.TypeId });
        });

        builder.Entity<IndustryJob>(e =>
        {
            e.HasBaseType((Type?)null);
            e.ToTable("industry_jobs");
            e.HasKey(x => x.JobId);
            e.Property(x => x.JobId).ValueGeneratedNever();
            e.Ignore(x => x.Id);
            e.Ignore(x => x.CreatedAt);
            e.Ignore(x => x.UpdatedAt);
            e.Property(x => x.ActivityType).HasConversion<int>();
            e.Property(x => x.Status).HasConversion<int>();

            e.HasIndex(x => x.InstallerId);
            e.HasIndex(x => new { x.Status, x.EndDate });
        });

        builder.Entity<CharacterBlueprint>(e =>
        {
            e.HasBaseType((Type?)null);
            e.ToTable("character_blueprints");
            e.HasKey(x => x.ItemId);
            e.Property(x => x.ItemId).ValueGeneratedNever();
            e.Ignore(x => x.Id);
            e.Ignore(x => x.CreatedAt);
            e.Ignore(x => x.UpdatedAt);
            e.Property(x => x.BlueprintType).HasConversion<int>();

            e.HasIndex(x => x.CharacterId);
            e.HasIndex(x => new { x.CharacterId, x.TypeId });
        });

        builder.Entity<CharacterSkill>(e =>
        {
            e.ToTable("character_skills");
            e.HasKey(x => new { x.CharacterId, x.SkillId });

            e.HasIndex(x => x.CharacterId);
            e.HasIndex(x => new { x.CharacterId, x.GroupId });
        });

        builder.Entity<CharacterSkillSummary>(e =>
        {
            e.ToTable("character_skill_summaries");
            e.HasKey(x => x.CharacterId);
        });

        builder.Entity<CharacterAsset>(e =>
        {
            e.HasBaseType((Type?)null);
            e.ToTable("character_assets");
            e.HasKey(x => x.ItemId);
            e.Property(x => x.ItemId).ValueGeneratedNever();
            e.Ignore(x => x.Id);
            e.Ignore(x => x.CreatedAt);
            e.Ignore(x => x.UpdatedAt);

            e.HasIndex(x => x.CharacterId);
            e.HasIndex(x => new { x.CharacterId, x.LocationId });
            e.HasIndex(x => new { x.CharacterId, x.TypeId });
        });
    }
}