using EveOnline.Core.Ids;
using EveOnline.Industry.Domain.Aggregates;
using EveOnline.Industry.Domain.Entities.Ids;
using Microsoft.EntityFrameworkCore;

namespace EveOnline.Industry.Infrastructure.Local;

public class LocalDbContext : DbContext
{
    public DbSet<Character> Characters { get; set; }
    public DbSet<AuthToken> AuthTokens { get; set; }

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
    }
}