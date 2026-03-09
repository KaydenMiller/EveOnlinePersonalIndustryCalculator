using EveOnline.Industry.StaticData.Infrastructure.Entities;
using Microsoft.EntityFrameworkCore;

namespace EveOnline.Industry.StaticData.Infrastructure;

public partial class EveOnlineDbContext : DbContext
{
    public EveOnlineDbContext()
    {
    }

    public EveOnlineDbContext(DbContextOptions<EveOnlineDbContext> options)
        : base(options)
    {
    }

    public virtual DbSet<AgtAgent> AgtAgents { get; set; }

    public virtual DbSet<AgtAgentType> AgtAgentTypes { get; set; }

    public virtual DbSet<AgtAgentsInSpace> AgtAgentsInSpaces { get; set; }

    public virtual DbSet<AgtResearchAgent> AgtResearchAgents { get; set; }

    public virtual DbSet<CertCert> CertCerts { get; set; }

    public virtual DbSet<CertMastery> CertMasteries { get; set; }

    public virtual DbSet<CertSkill> CertSkills { get; set; }

    public virtual DbSet<ChrAncestry> ChrAncestries { get; set; }

    public virtual DbSet<ChrAttribute> ChrAttributes { get; set; }

    public virtual DbSet<ChrBloodline> ChrBloodlines { get; set; }

    public virtual DbSet<ChrFaction> ChrFactions { get; set; }

    public virtual DbSet<ChrRace> ChrRaces { get; set; }

    public virtual DbSet<CrpActivity> CrpActivities { get; set; }

    public virtual DbSet<CrpNpccorporation> CrpNpccorporations { get; set; }

    public virtual DbSet<CrpNpccorporationDivision> CrpNpccorporationDivisions { get; set; }

    public virtual DbSet<CrpNpccorporationResearchField> CrpNpccorporationResearchFields { get; set; }

    public virtual DbSet<CrpNpccorporationTrade> CrpNpccorporationTrades { get; set; }

    public virtual DbSet<CrpNpcdivision> CrpNpcdivisions { get; set; }

    public virtual DbSet<DgmAttributeCategory> DgmAttributeCategories { get; set; }

    public virtual DbSet<DgmAttributeType> DgmAttributeTypes { get; set; }

    public virtual DbSet<DgmEffect> DgmEffects { get; set; }

    public virtual DbSet<DgmExpression> DgmExpressions { get; set; }

    public virtual DbSet<DgmTypeAttribute> DgmTypeAttributes { get; set; }

    public virtual DbSet<DgmTypeEffect> DgmTypeEffects { get; set; }

    public virtual DbSet<EveGraphic> EveGraphics { get; set; }

    public virtual DbSet<EveIcon> EveIcons { get; set; }

    public virtual DbSet<EveUnit> EveUnits { get; set; }

    public virtual DbSet<IndustryActivity> IndustryActivities { get; set; }

    public virtual DbSet<IndustryActivityMaterial> IndustryActivityMaterials { get; set; }

    public virtual DbSet<IndustryActivityProbability> IndustryActivityProbabilities { get; set; }

    public virtual DbSet<IndustryActivityProduct> IndustryActivityProducts { get; set; }

    public virtual DbSet<IndustryActivityRace> IndustryActivityRaces { get; set; }

    public virtual DbSet<IndustryActivitySkill> IndustryActivitySkills { get; set; }

    public virtual DbSet<IndustryBlueprint> IndustryBlueprints { get; set; }

    public virtual DbSet<InvCategory> InvCategories { get; set; }

    public virtual DbSet<InvContrabandType> InvContrabandTypes { get; set; }

    public virtual DbSet<InvControlTowerResource> InvControlTowerResources { get; set; }

    public virtual DbSet<InvControlTowerResourcePurpose> InvControlTowerResourcePurposes { get; set; }

    public virtual DbSet<InvFlag> InvFlags { get; set; }

    public virtual DbSet<InvGroup> InvGroups { get; set; }

    public virtual DbSet<InvItem> InvItems { get; set; }

    public virtual DbSet<InvMarketGroup> InvMarketGroups { get; set; }

    public virtual DbSet<InvMetaGroup> InvMetaGroups { get; set; }

    public virtual DbSet<InvMetaType> InvMetaTypes { get; set; }

    public virtual DbSet<InvName> InvNames { get; set; }

    public virtual DbSet<InvPosition> InvPositions { get; set; }

    public virtual DbSet<InvTrait> InvTraits { get; set; }

    public virtual DbSet<InvType> InvTypes { get; set; }

    public virtual DbSet<InvTypeMaterial> InvTypeMaterials { get; set; }

    public virtual DbSet<InvTypeReaction> InvTypeReactions { get; set; }

    public virtual DbSet<InvUniqueName> InvUniqueNames { get; set; }

    public virtual DbSet<InvVolume> InvVolumes { get; set; }

    public virtual DbSet<MapCelestialGraphic> MapCelestialGraphics { get; set; }

    public virtual DbSet<MapCelestialStatistic> MapCelestialStatistics { get; set; }

    public virtual DbSet<MapConstellation> MapConstellations { get; set; }

    public virtual DbSet<MapConstellationJump> MapConstellationJumps { get; set; }

    public virtual DbSet<MapDenormalize> MapDenormalizes { get; set; }

    public virtual DbSet<MapJump> MapJumps { get; set; }

    public virtual DbSet<MapLandmark> MapLandmarks { get; set; }

    public virtual DbSet<MapLocationScene> MapLocationScenes { get; set; }

    public virtual DbSet<MapLocationWormholeClass> MapLocationWormholeClasses { get; set; }

    public virtual DbSet<MapRegion> MapRegions { get; set; }

    public virtual DbSet<MapRegionJump> MapRegionJumps { get; set; }

    public virtual DbSet<MapSolarSystem> MapSolarSystems { get; set; }

    public virtual DbSet<MapSolarSystemJump> MapSolarSystemJumps { get; set; }

    public virtual DbSet<MapUniverse> MapUniverses { get; set; }

    public virtual DbSet<PlanetSchematic> PlanetSchematics { get; set; }

    public virtual DbSet<PlanetSchematicsPinMap> PlanetSchematicsPinMaps { get; set; }

    public virtual DbSet<PlanetSchematicsTypeMap> PlanetSchematicsTypeMaps { get; set; }

    public virtual DbSet<RamActivity> RamActivities { get; set; }

    public virtual DbSet<RamAssemblyLineStation> RamAssemblyLineStations { get; set; }

    public virtual DbSet<RamAssemblyLineType> RamAssemblyLineTypes { get; set; }

    public virtual DbSet<RamAssemblyLineTypeDetailPerCategory> RamAssemblyLineTypeDetailPerCategories { get; set; }

    public virtual DbSet<RamAssemblyLineTypeDetailPerGroup> RamAssemblyLineTypeDetailPerGroups { get; set; }

    public virtual DbSet<RamInstallationTypeContent> RamInstallationTypeContents { get; set; }

    public virtual DbSet<Skin> Skins { get; set; }

    public virtual DbSet<SkinLicense> SkinLicenses { get; set; }

    public virtual DbSet<SkinMaterial> SkinMaterials { get; set; }

    public virtual DbSet<SkinShip> SkinShips { get; set; }

    public virtual DbSet<StaOperation> StaOperations { get; set; }

    public virtual DbSet<StaOperationService> StaOperationServices { get; set; }

    public virtual DbSet<StaService> StaServices { get; set; }

    public virtual DbSet<StaStation> StaStations { get; set; }

    public virtual DbSet<StaStationType> StaStationTypes { get; set; }

    public virtual DbSet<TranslationTable> TranslationTables { get; set; }

    public virtual DbSet<TrnTranslation> TrnTranslations { get; set; }

    public virtual DbSet<TrnTranslationColumn> TrnTranslationColumns { get; set; }

    public virtual DbSet<TrnTranslationLanguage> TrnTranslationLanguages { get; set; }

    public virtual DbSet<WarCombatZone> WarCombatZones { get; set; }

    public virtual DbSet<WarCombatZoneSystem> WarCombatZoneSystems { get; set; }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        if (!optionsBuilder.IsConfigured)
        {
#warning To protect potentially sensitive information in your connection string, you should move it out of source code. You can avoid scaffolding the connection string by using the Name= syntax to read it from configuration - see https://go.microsoft.com/fwlink/?linkid=2131148. For more guidance on storing connection strings, see https://go.microsoft.com/fwlink/?LinkId=723263.
            optionsBuilder.UseSqlite("Data Source=..\\EveOnline.Industry\\Assets\\sde\\evedata.sqlite");
        }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AgtAgent>(entity =>
        {
            entity.HasKey(e => e.AgentId);

            entity.ToTable("agtAgents");

            entity.HasIndex(e => e.CorporationId, "ix_agtAgents_corporationID");

            entity.HasIndex(e => e.LocationId, "ix_agtAgents_locationID");

            entity.Property(e => e.AgentId)
                .ValueGeneratedNever()
                .HasColumnName("agentID");
            entity.Property(e => e.AgentTypeId).HasColumnName("agentTypeID");
            entity.Property(e => e.CorporationId).HasColumnName("corporationID");
            entity.Property(e => e.DivisionId).HasColumnName("divisionID");
            entity.Property(e => e.IsLocator)
                .HasColumnType("BOOLEAN")
                .HasColumnName("isLocator");
            entity.Property(e => e.Level).HasColumnName("level");
            entity.Property(e => e.LocationId).HasColumnName("locationID");
            entity.Property(e => e.Quality).HasColumnName("quality");
        });

        modelBuilder.Entity<AgtAgentType>(entity =>
        {
            entity.HasKey(e => e.AgentTypeId);

            entity.ToTable("agtAgentTypes");

            entity.Property(e => e.AgentTypeId)
                .ValueGeneratedNever()
                .HasColumnName("agentTypeID");
            entity.Property(e => e.AgentType)
                .HasColumnType("VARCHAR(50)")
                .HasColumnName("agentType");
        });

        modelBuilder.Entity<AgtAgentsInSpace>(entity =>
        {
            entity.HasKey(e => e.AgentId);

            entity.ToTable("agtAgentsInSpace");

            entity.HasIndex(e => e.SolarSystemId, "ix_agtAgentsInSpace_solarSystemID");

            entity.Property(e => e.AgentId)
                .ValueGeneratedNever()
                .HasColumnName("agentID");
            entity.Property(e => e.DungeonId).HasColumnName("dungeonID");
            entity.Property(e => e.SolarSystemId).HasColumnName("solarSystemID");
            entity.Property(e => e.SpawnPointId).HasColumnName("spawnPointID");
            entity.Property(e => e.TypeId).HasColumnName("typeID");
        });

        modelBuilder.Entity<AgtResearchAgent>(entity =>
        {
            entity.HasKey(e => new { e.AgentId, e.TypeId });

            entity.ToTable("agtResearchAgents");

            entity.HasIndex(e => e.TypeId, "ix_agtResearchAgents_typeID");

            entity.Property(e => e.AgentId).HasColumnName("agentID");
            entity.Property(e => e.TypeId).HasColumnName("typeID");
        });

        modelBuilder.Entity<CertCert>(entity =>
        {
            entity.HasKey(e => e.CertId);

            entity.ToTable("certCerts");

            entity.Property(e => e.CertId)
                .ValueGeneratedNever()
                .HasColumnName("certID");
            entity.Property(e => e.Description).HasColumnName("description");
            entity.Property(e => e.GroupId).HasColumnName("groupID");
            entity.Property(e => e.Name)
                .HasColumnType("VARCHAR(255)")
                .HasColumnName("name");
        });

        modelBuilder.Entity<CertMastery>(entity =>
        {
            entity
                .HasNoKey()
                .ToTable("certMasteries");

            entity.Property(e => e.CertId).HasColumnName("certID");
            entity.Property(e => e.MasteryLevel).HasColumnName("masteryLevel");
            entity.Property(e => e.TypeId).HasColumnName("typeID");
        });

        modelBuilder.Entity<CertSkill>(entity =>
        {
            entity
                .HasNoKey()
                .ToTable("certSkills");

            entity.HasIndex(e => e.SkillId, "ix_certSkills_skillID");

            entity.Property(e => e.CertId).HasColumnName("certID");
            entity.Property(e => e.CertLevelInt).HasColumnName("certLevelInt");
            entity.Property(e => e.CertLevelText)
                .HasColumnType("VARCHAR(8)")
                .HasColumnName("certLevelText");
            entity.Property(e => e.SkillId).HasColumnName("skillID");
            entity.Property(e => e.SkillLevel).HasColumnName("skillLevel");
        });

        modelBuilder.Entity<ChrAncestry>(entity =>
        {
            entity.HasKey(e => e.AncestryId);

            entity.ToTable("chrAncestries");

            entity.Property(e => e.AncestryId)
                .ValueGeneratedNever()
                .HasColumnName("ancestryID");
            entity.Property(e => e.AncestryName)
                .HasColumnType("VARCHAR(100)")
                .HasColumnName("ancestryName");
            entity.Property(e => e.BloodlineId).HasColumnName("bloodlineID");
            entity.Property(e => e.Charisma).HasColumnName("charisma");
            entity.Property(e => e.Description)
                .HasColumnType("VARCHAR(1000)")
                .HasColumnName("description");
            entity.Property(e => e.IconId).HasColumnName("iconID");
            entity.Property(e => e.Intelligence).HasColumnName("intelligence");
            entity.Property(e => e.Memory).HasColumnName("memory");
            entity.Property(e => e.Perception).HasColumnName("perception");
            entity.Property(e => e.ShortDescription)
                .HasColumnType("VARCHAR(500)")
                .HasColumnName("shortDescription");
            entity.Property(e => e.Willpower).HasColumnName("willpower");
        });

        modelBuilder.Entity<ChrAttribute>(entity =>
        {
            entity.HasKey(e => e.AttributeId);

            entity.ToTable("chrAttributes");

            entity.Property(e => e.AttributeId)
                .ValueGeneratedNever()
                .HasColumnName("attributeID");
            entity.Property(e => e.AttributeName)
                .HasColumnType("VARCHAR(100)")
                .HasColumnName("attributeName");
            entity.Property(e => e.Description)
                .HasColumnType("VARCHAR(1000)")
                .HasColumnName("description");
            entity.Property(e => e.IconId).HasColumnName("iconID");
            entity.Property(e => e.Notes)
                .HasColumnType("VARCHAR(500)")
                .HasColumnName("notes");
            entity.Property(e => e.ShortDescription)
                .HasColumnType("VARCHAR(500)")
                .HasColumnName("shortDescription");
        });

        modelBuilder.Entity<ChrBloodline>(entity =>
        {
            entity.HasKey(e => e.BloodlineId);

            entity.ToTable("chrBloodlines");

            entity.Property(e => e.BloodlineId)
                .ValueGeneratedNever()
                .HasColumnName("bloodlineID");
            entity.Property(e => e.BloodlineName)
                .HasColumnType("VARCHAR(100)")
                .HasColumnName("bloodlineName");
            entity.Property(e => e.Charisma).HasColumnName("charisma");
            entity.Property(e => e.CorporationId).HasColumnName("corporationID");
            entity.Property(e => e.Description)
                .HasColumnType("VARCHAR(1000)")
                .HasColumnName("description");
            entity.Property(e => e.FemaleDescription)
                .HasColumnType("VARCHAR(1000)")
                .HasColumnName("femaleDescription");
            entity.Property(e => e.IconId).HasColumnName("iconID");
            entity.Property(e => e.Intelligence).HasColumnName("intelligence");
            entity.Property(e => e.MaleDescription)
                .HasColumnType("VARCHAR(1000)")
                .HasColumnName("maleDescription");
            entity.Property(e => e.Memory).HasColumnName("memory");
            entity.Property(e => e.Perception).HasColumnName("perception");
            entity.Property(e => e.RaceId).HasColumnName("raceID");
            entity.Property(e => e.ShipTypeId).HasColumnName("shipTypeID");
            entity.Property(e => e.ShortDescription)
                .HasColumnType("VARCHAR(500)")
                .HasColumnName("shortDescription");
            entity.Property(e => e.ShortFemaleDescription)
                .HasColumnType("VARCHAR(500)")
                .HasColumnName("shortFemaleDescription");
            entity.Property(e => e.ShortMaleDescription)
                .HasColumnType("VARCHAR(500)")
                .HasColumnName("shortMaleDescription");
            entity.Property(e => e.Willpower).HasColumnName("willpower");
        });

        modelBuilder.Entity<ChrFaction>(entity =>
        {
            entity.HasKey(e => e.FactionId);

            entity.ToTable("chrFactions");

            entity.Property(e => e.FactionId)
                .ValueGeneratedNever()
                .HasColumnName("factionID");
            entity.Property(e => e.CorporationId).HasColumnName("corporationID");
            entity.Property(e => e.Description)
                .HasColumnType("VARCHAR(2000)")
                .HasColumnName("description");
            entity.Property(e => e.FactionName)
                .HasColumnType("VARCHAR(100)")
                .HasColumnName("factionName");
            entity.Property(e => e.IconId).HasColumnName("iconID");
            entity.Property(e => e.MilitiaCorporationId).HasColumnName("militiaCorporationID");
            entity.Property(e => e.RaceIds).HasColumnName("raceIDs");
            entity.Property(e => e.SizeFactor)
                .HasColumnType("FLOAT")
                .HasColumnName("sizeFactor");
            entity.Property(e => e.SolarSystemId).HasColumnName("solarSystemID");
            entity.Property(e => e.StationCount).HasColumnName("stationCount");
            entity.Property(e => e.StationSystemCount).HasColumnName("stationSystemCount");
        });

        modelBuilder.Entity<ChrRace>(entity =>
        {
            entity.HasKey(e => e.RaceId);

            entity.ToTable("chrRaces");

            entity.Property(e => e.RaceId)
                .ValueGeneratedNever()
                .HasColumnName("raceID");
            entity.Property(e => e.Description)
                .HasColumnType("VARCHAR(1000)")
                .HasColumnName("description");
            entity.Property(e => e.IconId).HasColumnName("iconID");
            entity.Property(e => e.RaceName)
                .HasColumnType("VARCHAR(100)")
                .HasColumnName("raceName");
            entity.Property(e => e.ShortDescription)
                .HasColumnType("VARCHAR(500)")
                .HasColumnName("shortDescription");
        });

        modelBuilder.Entity<CrpActivity>(entity =>
        {
            entity.HasKey(e => e.ActivityId);

            entity.ToTable("crpActivities");

            entity.Property(e => e.ActivityId)
                .ValueGeneratedNever()
                .HasColumnName("activityID");
            entity.Property(e => e.ActivityName)
                .HasColumnType("VARCHAR(100)")
                .HasColumnName("activityName");
            entity.Property(e => e.Description)
                .HasColumnType("VARCHAR(1000)")
                .HasColumnName("description");
        });

        modelBuilder.Entity<CrpNpccorporation>(entity =>
        {
            entity.HasKey(e => e.CorporationId);

            entity.ToTable("crpNPCCorporations");

            entity.Property(e => e.CorporationId)
                .ValueGeneratedNever()
                .HasColumnName("corporationID");
            entity.Property(e => e.Border).HasColumnName("border");
            entity.Property(e => e.Corridor).HasColumnName("corridor");
            entity.Property(e => e.Description)
                .HasColumnType("VARCHAR(4000)")
                .HasColumnName("description");
            entity.Property(e => e.EnemyId).HasColumnName("enemyID");
            entity.Property(e => e.Extent)
                .HasColumnType("CHAR(1)")
                .HasColumnName("extent");
            entity.Property(e => e.FactionId).HasColumnName("factionID");
            entity.Property(e => e.FriendId).HasColumnName("friendID");
            entity.Property(e => e.Fringe).HasColumnName("fringe");
            entity.Property(e => e.Hub).HasColumnName("hub");
            entity.Property(e => e.IconId).HasColumnName("iconID");
            entity.Property(e => e.InitialPrice).HasColumnName("initialPrice");
            entity.Property(e => e.InvestorId1).HasColumnName("investorID1");
            entity.Property(e => e.InvestorId2).HasColumnName("investorID2");
            entity.Property(e => e.InvestorId3).HasColumnName("investorID3");
            entity.Property(e => e.InvestorId4).HasColumnName("investorID4");
            entity.Property(e => e.InvestorShares1).HasColumnName("investorShares1");
            entity.Property(e => e.InvestorShares2).HasColumnName("investorShares2");
            entity.Property(e => e.InvestorShares3).HasColumnName("investorShares3");
            entity.Property(e => e.InvestorShares4).HasColumnName("investorShares4");
            entity.Property(e => e.MinSecurity)
                .HasColumnType("FLOAT")
                .HasColumnName("minSecurity");
            entity.Property(e => e.PublicShares).HasColumnName("publicShares");
            entity.Property(e => e.Scattered)
                .HasColumnType("BOOLEAN")
                .HasColumnName("scattered");
            entity.Property(e => e.Size)
                .HasColumnType("CHAR(1)")
                .HasColumnName("size");
            entity.Property(e => e.SizeFactor)
                .HasColumnType("FLOAT")
                .HasColumnName("sizeFactor");
            entity.Property(e => e.SolarSystemId).HasColumnName("solarSystemID");
            entity.Property(e => e.StationCount).HasColumnName("stationCount");
            entity.Property(e => e.StationSystemCount).HasColumnName("stationSystemCount");
        });

        modelBuilder.Entity<CrpNpccorporationDivision>(entity =>
        {
            entity.HasKey(e => new { e.CorporationId, e.DivisionId });

            entity.ToTable("crpNPCCorporationDivisions");

            entity.Property(e => e.CorporationId).HasColumnName("corporationID");
            entity.Property(e => e.DivisionId).HasColumnName("divisionID");
            entity.Property(e => e.Size).HasColumnName("size");
        });

        modelBuilder.Entity<CrpNpccorporationResearchField>(entity =>
        {
            entity.HasKey(e => new { e.SkillId, e.CorporationId });

            entity.ToTable("crpNPCCorporationResearchFields");

            entity.Property(e => e.SkillId).HasColumnName("skillID");
            entity.Property(e => e.CorporationId).HasColumnName("corporationID");
        });

        modelBuilder.Entity<CrpNpccorporationTrade>(entity =>
        {
            entity.HasKey(e => new { e.CorporationId, e.TypeId });

            entity.ToTable("crpNPCCorporationTrades");

            entity.Property(e => e.CorporationId).HasColumnName("corporationID");
            entity.Property(e => e.TypeId).HasColumnName("typeID");
        });

        modelBuilder.Entity<CrpNpcdivision>(entity =>
        {
            entity.HasKey(e => e.DivisionId);

            entity.ToTable("crpNPCDivisions");

            entity.Property(e => e.DivisionId)
                .ValueGeneratedNever()
                .HasColumnName("divisionID");
            entity.Property(e => e.Description)
                .HasColumnType("VARCHAR(1000)")
                .HasColumnName("description");
            entity.Property(e => e.DivisionName)
                .HasColumnType("VARCHAR(100)")
                .HasColumnName("divisionName");
            entity.Property(e => e.LeaderType)
                .HasColumnType("VARCHAR(100)")
                .HasColumnName("leaderType");
        });

        modelBuilder.Entity<DgmAttributeCategory>(entity =>
        {
            entity.HasKey(e => e.CategoryId);

            entity.ToTable("dgmAttributeCategories");

            entity.Property(e => e.CategoryId)
                .ValueGeneratedNever()
                .HasColumnName("categoryID");
            entity.Property(e => e.CategoryDescription)
                .HasColumnType("VARCHAR(200)")
                .HasColumnName("categoryDescription");
            entity.Property(e => e.CategoryName)
                .HasColumnType("VARCHAR(50)")
                .HasColumnName("categoryName");
        });

        modelBuilder.Entity<DgmAttributeType>(entity =>
        {
            entity.HasKey(e => e.AttributeId);

            entity.ToTable("dgmAttributeTypes");

            entity.Property(e => e.AttributeId)
                .ValueGeneratedNever()
                .HasColumnName("attributeID");
            entity.Property(e => e.AttributeName)
                .HasColumnType("VARCHAR(100)")
                .HasColumnName("attributeName");
            entity.Property(e => e.CategoryId).HasColumnName("categoryID");
            entity.Property(e => e.DefaultValue)
                .HasColumnType("FLOAT")
                .HasColumnName("defaultValue");
            entity.Property(e => e.Description)
                .HasColumnType("VARCHAR(1000)")
                .HasColumnName("description");
            entity.Property(e => e.DisplayName)
                .HasColumnType("VARCHAR(150)")
                .HasColumnName("displayName");
            entity.Property(e => e.HighIsGood)
                .HasColumnType("BOOLEAN")
                .HasColumnName("highIsGood");
            entity.Property(e => e.IconId).HasColumnName("iconID");
            entity.Property(e => e.Published)
                .HasColumnType("BOOLEAN")
                .HasColumnName("published");
            entity.Property(e => e.Stackable)
                .HasColumnType("BOOLEAN")
                .HasColumnName("stackable");
            entity.Property(e => e.UnitId).HasColumnName("unitID");
        });

        modelBuilder.Entity<DgmEffect>(entity =>
        {
            entity.HasKey(e => e.EffectId);

            entity.ToTable("dgmEffects");

            entity.Property(e => e.EffectId)
                .ValueGeneratedNever()
                .HasColumnName("effectID");
            entity.Property(e => e.Description)
                .HasColumnType("VARCHAR(1000)")
                .HasColumnName("description");
            entity.Property(e => e.DisallowAutoRepeat)
                .HasColumnType("BOOLEAN")
                .HasColumnName("disallowAutoRepeat");
            entity.Property(e => e.DischargeAttributeId).HasColumnName("dischargeAttributeID");
            entity.Property(e => e.DisplayName)
                .HasColumnType("VARCHAR(100)")
                .HasColumnName("displayName");
            entity.Property(e => e.Distribution).HasColumnName("distribution");
            entity.Property(e => e.DurationAttributeId).HasColumnName("durationAttributeID");
            entity.Property(e => e.EffectCategory).HasColumnName("effectCategory");
            entity.Property(e => e.EffectName)
                .HasColumnType("VARCHAR(400)")
                .HasColumnName("effectName");
            entity.Property(e => e.ElectronicChance)
                .HasColumnType("BOOLEAN")
                .HasColumnName("electronicChance");
            entity.Property(e => e.FalloffAttributeId).HasColumnName("falloffAttributeID");
            entity.Property(e => e.FittingUsageChanceAttributeId).HasColumnName("fittingUsageChanceAttributeID");
            entity.Property(e => e.Guid)
                .HasColumnType("VARCHAR(60)")
                .HasColumnName("guid");
            entity.Property(e => e.IconId).HasColumnName("iconID");
            entity.Property(e => e.IsAssistance)
                .HasColumnType("BOOLEAN")
                .HasColumnName("isAssistance");
            entity.Property(e => e.IsOffensive)
                .HasColumnType("BOOLEAN")
                .HasColumnName("isOffensive");
            entity.Property(e => e.IsWarpSafe)
                .HasColumnType("BOOLEAN")
                .HasColumnName("isWarpSafe");
            entity.Property(e => e.ModifierInfo).HasColumnName("modifierInfo");
            entity.Property(e => e.NpcActivationChanceAttributeId).HasColumnName("npcActivationChanceAttributeID");
            entity.Property(e => e.NpcUsageChanceAttributeId).HasColumnName("npcUsageChanceAttributeID");
            entity.Property(e => e.PostExpression).HasColumnName("postExpression");
            entity.Property(e => e.PreExpression).HasColumnName("preExpression");
            entity.Property(e => e.PropulsionChance)
                .HasColumnType("BOOLEAN")
                .HasColumnName("propulsionChance");
            entity.Property(e => e.Published)
                .HasColumnType("BOOLEAN")
                .HasColumnName("published");
            entity.Property(e => e.RangeAttributeId).HasColumnName("rangeAttributeID");
            entity.Property(e => e.RangeChance)
                .HasColumnType("BOOLEAN")
                .HasColumnName("rangeChance");
            entity.Property(e => e.SfxName)
                .HasColumnType("VARCHAR(20)")
                .HasColumnName("sfxName");
            entity.Property(e => e.TrackingSpeedAttributeId).HasColumnName("trackingSpeedAttributeID");
        });

        modelBuilder.Entity<DgmExpression>(entity =>
        {
            entity.HasKey(e => e.ExpressionId);

            entity.ToTable("dgmExpressions");

            entity.Property(e => e.ExpressionId)
                .ValueGeneratedNever()
                .HasColumnName("expressionID");
            entity.Property(e => e.Arg1).HasColumnName("arg1");
            entity.Property(e => e.Arg2).HasColumnName("arg2");
            entity.Property(e => e.Description)
                .HasColumnType("VARCHAR(1000)")
                .HasColumnName("description");
            entity.Property(e => e.ExpressionAttributeId).HasColumnName("expressionAttributeID");
            entity.Property(e => e.ExpressionGroupId).HasColumnName("expressionGroupID");
            entity.Property(e => e.ExpressionName)
                .HasColumnType("VARCHAR(500)")
                .HasColumnName("expressionName");
            entity.Property(e => e.ExpressionTypeId).HasColumnName("expressionTypeID");
            entity.Property(e => e.ExpressionValue)
                .HasColumnType("VARCHAR(100)")
                .HasColumnName("expressionValue");
            entity.Property(e => e.OperandId).HasColumnName("operandID");
        });

        modelBuilder.Entity<DgmTypeAttribute>(entity =>
        {
            entity.HasKey(e => new { e.TypeId, e.AttributeId });

            entity.ToTable("dgmTypeAttributes");

            entity.HasIndex(e => e.AttributeId, "ix_dgmTypeAttributes_attributeID");

            entity.Property(e => e.TypeId).HasColumnName("typeID");
            entity.Property(e => e.AttributeId).HasColumnName("attributeID");
            entity.Property(e => e.ValueFloat)
                .HasColumnType("FLOAT")
                .HasColumnName("valueFloat");
            entity.Property(e => e.ValueInt).HasColumnName("valueInt");
        });

        modelBuilder.Entity<DgmTypeEffect>(entity =>
        {
            entity.HasKey(e => new { e.TypeId, e.EffectId });

            entity.ToTable("dgmTypeEffects");

            entity.Property(e => e.TypeId).HasColumnName("typeID");
            entity.Property(e => e.EffectId).HasColumnName("effectID");
            entity.Property(e => e.IsDefault)
                .HasColumnType("BOOLEAN")
                .HasColumnName("isDefault");
        });

        modelBuilder.Entity<EveGraphic>(entity =>
        {
            entity.HasKey(e => e.GraphicId);

            entity.ToTable("eveGraphics");

            entity.Property(e => e.GraphicId)
                .ValueGeneratedNever()
                .HasColumnName("graphicID");
            entity.Property(e => e.Description).HasColumnName("description");
            entity.Property(e => e.GraphicFile)
                .HasColumnType("VARCHAR(256)")
                .HasColumnName("graphicFile");
            entity.Property(e => e.SofFactionName)
                .HasColumnType("VARCHAR(100)")
                .HasColumnName("sofFactionName");
            entity.Property(e => e.SofHullName)
                .HasColumnType("VARCHAR(100)")
                .HasColumnName("sofHullName");
            entity.Property(e => e.SofRaceName)
                .HasColumnType("VARCHAR(100)")
                .HasColumnName("sofRaceName");
        });

        modelBuilder.Entity<EveIcon>(entity =>
        {
            entity.HasKey(e => e.IconId);

            entity.ToTable("eveIcons");

            entity.Property(e => e.IconId)
                .ValueGeneratedNever()
                .HasColumnName("iconID");
            entity.Property(e => e.Description).HasColumnName("description");
            entity.Property(e => e.IconFile)
                .HasColumnType("VARCHAR(500)")
                .HasColumnName("iconFile");
        });

        modelBuilder.Entity<EveUnit>(entity =>
        {
            entity.HasKey(e => e.UnitId);

            entity.ToTable("eveUnits");

            entity.Property(e => e.UnitId)
                .ValueGeneratedNever()
                .HasColumnName("unitID");
            entity.Property(e => e.Description)
                .HasColumnType("VARCHAR(1000)")
                .HasColumnName("description");
            entity.Property(e => e.DisplayName)
                .HasColumnType("VARCHAR(50)")
                .HasColumnName("displayName");
            entity.Property(e => e.UnitName)
                .HasColumnType("VARCHAR(100)")
                .HasColumnName("unitName");
        });

        modelBuilder.Entity<IndustryActivity>(entity =>
        {
            entity.HasKey(e => new { e.TypeId, e.ActivityId });

            entity.ToTable("industryActivity");

            entity.HasIndex(e => e.ActivityId, "ix_industryActivity_activityID");

            entity.Property(e => e.TypeId).HasColumnName("typeID");
            entity.Property(e => e.ActivityId).HasColumnName("activityID");
            entity.Property(e => e.Time).HasColumnName("time");
        });

        modelBuilder.Entity<IndustryActivityMaterial>(entity =>
        {
            entity
                .HasNoKey()
                .ToTable("industryActivityMaterials");

            entity.HasIndex(e => new { e.TypeId, e.ActivityId }, "industryActivityMaterials_idx1");

            entity.HasIndex(e => e.TypeId, "ix_industryActivityMaterials_typeID");

            entity.Property(e => e.ActivityId).HasColumnName("activityID");
            entity.Property(e => e.MaterialTypeId).HasColumnName("materialTypeID");
            entity.Property(e => e.Quantity).HasColumnName("quantity");
            entity.Property(e => e.TypeId).HasColumnName("typeID");
        });

        modelBuilder.Entity<IndustryActivityProbability>(entity =>
        {
            entity
                .HasNoKey()
                .ToTable("industryActivityProbabilities");

            entity.HasIndex(e => e.ProductTypeId, "ix_industryActivityProbabilities_productTypeID");

            entity.HasIndex(e => e.TypeId, "ix_industryActivityProbabilities_typeID");

            entity.Property(e => e.ActivityId).HasColumnName("activityID");
            entity.Property(e => e.Probability)
                .HasColumnType("DECIMAL(3, 2)")
                .HasColumnName("probability");
            entity.Property(e => e.ProductTypeId).HasColumnName("productTypeID");
            entity.Property(e => e.TypeId).HasColumnName("typeID");
        });

        modelBuilder.Entity<IndustryActivityProduct>(entity =>
        {
            entity
                .HasNoKey()
                .ToTable("industryActivityProducts");

            entity.HasIndex(e => e.ProductTypeId, "ix_industryActivityProducts_productTypeID");

            entity.HasIndex(e => e.TypeId, "ix_industryActivityProducts_typeID");

            entity.Property(e => e.ActivityId).HasColumnName("activityID");
            entity.Property(e => e.ProductTypeId).HasColumnName("productTypeID");
            entity.Property(e => e.Quantity).HasColumnName("quantity");
            entity.Property(e => e.TypeId).HasColumnName("typeID");
        });

        modelBuilder.Entity<IndustryActivityRace>(entity =>
        {
            entity
                .HasNoKey()
                .ToTable("industryActivityRaces");

            entity.HasIndex(e => e.ProductTypeId, "ix_industryActivityRaces_productTypeID");

            entity.HasIndex(e => e.TypeId, "ix_industryActivityRaces_typeID");

            entity.Property(e => e.ActivityId).HasColumnName("activityID");
            entity.Property(e => e.ProductTypeId).HasColumnName("productTypeID");
            entity.Property(e => e.RaceId).HasColumnName("raceID");
            entity.Property(e => e.TypeId).HasColumnName("typeID");
        });

        modelBuilder.Entity<IndustryActivitySkill>(entity =>
        {
            entity
                .HasNoKey()
                .ToTable("industryActivitySkills");

            entity.HasIndex(e => new { e.TypeId, e.ActivityId }, "industryActivitySkills_idx1");

            entity.HasIndex(e => e.SkillId, "ix_industryActivitySkills_skillID");

            entity.HasIndex(e => e.TypeId, "ix_industryActivitySkills_typeID");

            entity.Property(e => e.ActivityId).HasColumnName("activityID");
            entity.Property(e => e.Level).HasColumnName("level");
            entity.Property(e => e.SkillId).HasColumnName("skillID");
            entity.Property(e => e.TypeId).HasColumnName("typeID");
        });

        modelBuilder.Entity<IndustryBlueprint>(entity =>
        {
            entity.HasKey(e => e.TypeId);

            entity.ToTable("industryBlueprints");

            entity.Property(e => e.TypeId)
                .ValueGeneratedNever()
                .HasColumnName("typeID");
            entity.Property(e => e.MaxProductionLimit).HasColumnName("maxProductionLimit");
        });

        modelBuilder.Entity<InvCategory>(entity =>
        {
            entity.HasKey(e => e.CategoryId);

            entity.ToTable("invCategories");

            entity.Property(e => e.CategoryId)
                .ValueGeneratedNever()
                .HasColumnName("categoryID");
            entity.Property(e => e.CategoryName)
                .HasColumnType("VARCHAR(100)")
                .HasColumnName("categoryName");
            entity.Property(e => e.IconId).HasColumnName("iconID");
            entity.Property(e => e.Published)
                .HasColumnType("BOOLEAN")
                .HasColumnName("published");
        });

        modelBuilder.Entity<InvContrabandType>(entity =>
        {
            entity.HasKey(e => new { e.FactionId, e.TypeId });

            entity.ToTable("invContrabandTypes");

            entity.HasIndex(e => e.TypeId, "ix_invContrabandTypes_typeID");

            entity.Property(e => e.FactionId).HasColumnName("factionID");
            entity.Property(e => e.TypeId).HasColumnName("typeID");
            entity.Property(e => e.AttackMinSec)
                .HasColumnType("FLOAT")
                .HasColumnName("attackMinSec");
            entity.Property(e => e.ConfiscateMinSec)
                .HasColumnType("FLOAT")
                .HasColumnName("confiscateMinSec");
            entity.Property(e => e.FineByValue)
                .HasColumnType("FLOAT")
                .HasColumnName("fineByValue");
            entity.Property(e => e.StandingLoss)
                .HasColumnType("FLOAT")
                .HasColumnName("standingLoss");
        });

        modelBuilder.Entity<InvControlTowerResource>(entity =>
        {
            entity.HasKey(e => new { e.ControlTowerTypeId, e.ResourceTypeId });

            entity.ToTable("invControlTowerResources");

            entity.Property(e => e.ControlTowerTypeId).HasColumnName("controlTowerTypeID");
            entity.Property(e => e.ResourceTypeId).HasColumnName("resourceTypeID");
            entity.Property(e => e.FactionId).HasColumnName("factionID");
            entity.Property(e => e.MinSecurityLevel)
                .HasColumnType("FLOAT")
                .HasColumnName("minSecurityLevel");
            entity.Property(e => e.Purpose).HasColumnName("purpose");
            entity.Property(e => e.Quantity).HasColumnName("quantity");
        });

        modelBuilder.Entity<InvControlTowerResourcePurpose>(entity =>
        {
            entity.HasKey(e => e.Purpose);

            entity.ToTable("invControlTowerResourcePurposes");

            entity.Property(e => e.Purpose)
                .ValueGeneratedNever()
                .HasColumnName("purpose");
            entity.Property(e => e.PurposeText)
                .HasColumnType("VARCHAR(100)")
                .HasColumnName("purposeText");
        });

        modelBuilder.Entity<InvFlag>(entity =>
        {
            entity.HasKey(e => e.FlagId);

            entity.ToTable("invFlags");

            entity.Property(e => e.FlagId)
                .ValueGeneratedNever()
                .HasColumnName("flagID");
            entity.Property(e => e.FlagName)
                .HasColumnType("VARCHAR(200)")
                .HasColumnName("flagName");
            entity.Property(e => e.FlagText)
                .HasColumnType("VARCHAR(100)")
                .HasColumnName("flagText");
            entity.Property(e => e.OrderId).HasColumnName("orderID");
        });

        modelBuilder.Entity<InvGroup>(entity =>
        {
            entity.HasKey(e => e.GroupId);

            entity.ToTable("invGroups");

            entity.HasIndex(e => e.CategoryId, "ix_invGroups_categoryID");

            entity.Property(e => e.GroupId)
                .ValueGeneratedNever()
                .HasColumnName("groupID");
            entity.Property(e => e.Anchorable)
                .HasColumnType("BOOLEAN")
                .HasColumnName("anchorable");
            entity.Property(e => e.Anchored)
                .HasColumnType("BOOLEAN")
                .HasColumnName("anchored");
            entity.Property(e => e.CategoryId).HasColumnName("categoryID");
            entity.Property(e => e.FittableNonSingleton)
                .HasColumnType("BOOLEAN")
                .HasColumnName("fittableNonSingleton");
            entity.Property(e => e.GroupName)
                .HasColumnType("VARCHAR(100)")
                .HasColumnName("groupName");
            entity.Property(e => e.IconId).HasColumnName("iconID");
            entity.Property(e => e.Published)
                .HasColumnType("BOOLEAN")
                .HasColumnName("published");
            entity.Property(e => e.UseBasePrice)
                .HasColumnType("BOOLEAN")
                .HasColumnName("useBasePrice");
        });

        modelBuilder.Entity<InvItem>(entity =>
        {
            entity.HasKey(e => e.ItemId);

            entity.ToTable("invItems");

            entity.HasIndex(e => new { e.OwnerId, e.LocationId }, "items_IX_OwnerLocation");

            entity.HasIndex(e => e.LocationId, "ix_invItems_locationID");

            entity.Property(e => e.ItemId)
                .ValueGeneratedNever()
                .HasColumnName("itemID");
            entity.Property(e => e.FlagId).HasColumnName("flagID");
            entity.Property(e => e.LocationId).HasColumnName("locationID");
            entity.Property(e => e.OwnerId).HasColumnName("ownerID");
            entity.Property(e => e.Quantity).HasColumnName("quantity");
            entity.Property(e => e.TypeId).HasColumnName("typeID");
        });

        modelBuilder.Entity<InvMarketGroup>(entity =>
        {
            entity.HasKey(e => e.MarketGroupId);

            entity.ToTable("invMarketGroups");

            entity.Property(e => e.MarketGroupId)
                .ValueGeneratedNever()
                .HasColumnName("marketGroupID");
            entity.Property(e => e.Description)
                .HasColumnType("VARCHAR(3000)")
                .HasColumnName("description");
            entity.Property(e => e.HasTypes)
                .HasColumnType("BOOLEAN")
                .HasColumnName("hasTypes");
            entity.Property(e => e.IconId).HasColumnName("iconID");
            entity.Property(e => e.MarketGroupName)
                .HasColumnType("VARCHAR(100)")
                .HasColumnName("marketGroupName");
            entity.Property(e => e.ParentGroupId).HasColumnName("parentGroupID");
        });

        modelBuilder.Entity<InvMetaGroup>(entity =>
        {
            entity.HasKey(e => e.MetaGroupId);

            entity.ToTable("invMetaGroups");

            entity.Property(e => e.MetaGroupId)
                .ValueGeneratedNever()
                .HasColumnName("metaGroupID");
            entity.Property(e => e.Description)
                .HasColumnType("VARCHAR(1000)")
                .HasColumnName("description");
            entity.Property(e => e.IconId).HasColumnName("iconID");
            entity.Property(e => e.MetaGroupName)
                .HasColumnType("VARCHAR(100)")
                .HasColumnName("metaGroupName");
        });

        modelBuilder.Entity<InvMetaType>(entity =>
        {
            entity.HasKey(e => e.TypeId);

            entity.ToTable("invMetaTypes");

            entity.Property(e => e.TypeId)
                .ValueGeneratedNever()
                .HasColumnName("typeID");
            entity.Property(e => e.MetaGroupId).HasColumnName("metaGroupID");
            entity.Property(e => e.ParentTypeId).HasColumnName("parentTypeID");
        });

        modelBuilder.Entity<InvName>(entity =>
        {
            entity.HasKey(e => e.ItemId);

            entity.ToTable("invNames");

            entity.Property(e => e.ItemId)
                .ValueGeneratedNever()
                .HasColumnName("itemID");
            entity.Property(e => e.ItemName)
                .HasColumnType("VARCHAR(200)")
                .HasColumnName("itemName");
        });

        modelBuilder.Entity<InvPosition>(entity =>
        {
            entity.HasKey(e => e.ItemId);

            entity.ToTable("invPositions");

            entity.Property(e => e.ItemId)
                .ValueGeneratedNever()
                .HasColumnName("itemID");
            entity.Property(e => e.Pitch)
                .HasColumnType("FLOAT")
                .HasColumnName("pitch");
            entity.Property(e => e.Roll)
                .HasColumnType("FLOAT")
                .HasColumnName("roll");
            entity.Property(e => e.X)
                .HasColumnType("FLOAT")
                .HasColumnName("x");
            entity.Property(e => e.Y)
                .HasColumnType("FLOAT")
                .HasColumnName("y");
            entity.Property(e => e.Yaw)
                .HasColumnType("FLOAT")
                .HasColumnName("yaw");
            entity.Property(e => e.Z)
                .HasColumnType("FLOAT")
                .HasColumnName("z");
        });

        modelBuilder.Entity<InvTrait>(entity =>
        {
            entity.HasKey(e => e.TraitId);

            entity.ToTable("invTraits");

            entity.Property(e => e.TraitId)
                .ValueGeneratedNever()
                .HasColumnName("traitID");
            entity.Property(e => e.Bonus)
                .HasColumnType("FLOAT")
                .HasColumnName("bonus");
            entity.Property(e => e.BonusText).HasColumnName("bonusText");
            entity.Property(e => e.SkillId).HasColumnName("skillID");
            entity.Property(e => e.TypeId).HasColumnName("typeID");
            entity.Property(e => e.UnitId).HasColumnName("unitID");
        });

        modelBuilder.Entity<InvType>(entity =>
        {
            entity.HasKey(e => e.TypeId);

            entity.ToTable("invTypes");

            entity.HasIndex(e => e.GroupId, "ix_invTypes_groupID");

            entity.Property(e => e.TypeId)
                .ValueGeneratedNever()
                .HasColumnName("typeID");
            entity.Property(e => e.BasePrice)
                .HasColumnType("DECIMAL(19, 4)")
                .HasColumnName("basePrice");
            entity.Property(e => e.Capacity)
                .HasColumnType("FLOAT")
                .HasColumnName("capacity");
            entity.Property(e => e.Description).HasColumnName("description");
            entity.Property(e => e.GraphicId).HasColumnName("graphicID");
            entity.Property(e => e.GroupId).HasColumnName("groupID");
            entity.Property(e => e.IconId).HasColumnName("iconID");
            entity.Property(e => e.MarketGroupId).HasColumnName("marketGroupID");
            entity.Property(e => e.Mass)
                .HasColumnType("FLOAT")
                .HasColumnName("mass");
            entity.Property(e => e.PortionSize).HasColumnName("portionSize");
            entity.Property(e => e.Published)
                .HasColumnType("BOOLEAN")
                .HasColumnName("published");
            entity.Property(e => e.RaceId).HasColumnName("raceID");
            entity.Property(e => e.SoundId).HasColumnName("soundID");
            entity.Property(e => e.TypeName)
                .HasColumnType("VARCHAR(100)")
                .HasColumnName("typeName");
            entity.Property(e => e.Volume)
                .HasColumnType("FLOAT")
                .HasColumnName("volume");
        });

        modelBuilder.Entity<InvTypeMaterial>(entity =>
        {
            entity.HasKey(e => new { e.TypeId, e.MaterialTypeId });

            entity.ToTable("invTypeMaterials");

            entity.Property(e => e.TypeId).HasColumnName("typeID");
            entity.Property(e => e.MaterialTypeId).HasColumnName("materialTypeID");
            entity.Property(e => e.Quantity).HasColumnName("quantity");
        });

        modelBuilder.Entity<InvTypeReaction>(entity =>
        {
            entity.HasKey(e => new { e.ReactionTypeId, e.Input, e.TypeId });

            entity.ToTable("invTypeReactions");

            entity.Property(e => e.ReactionTypeId).HasColumnName("reactionTypeID");
            entity.Property(e => e.Input)
                .HasColumnType("BOOLEAN")
                .HasColumnName("input");
            entity.Property(e => e.TypeId).HasColumnName("typeID");
            entity.Property(e => e.Quantity).HasColumnName("quantity");
        });

        modelBuilder.Entity<InvUniqueName>(entity =>
        {
            entity.HasKey(e => e.ItemId);

            entity.ToTable("invUniqueNames");

            entity.HasIndex(e => new { e.GroupId, e.ItemName }, "invUniqueNames_IX_GroupName");

            entity.HasIndex(e => e.ItemName, "ix_invUniqueNames_itemName").IsUnique();

            entity.Property(e => e.ItemId)
                .ValueGeneratedNever()
                .HasColumnName("itemID");
            entity.Property(e => e.GroupId).HasColumnName("groupID");
            entity.Property(e => e.ItemName)
                .HasColumnType("VARCHAR(200)")
                .HasColumnName("itemName");
        });

        modelBuilder.Entity<InvVolume>(entity =>
        {
            entity.HasKey(e => e.TypeId);

            entity.ToTable("invVolumes");

            entity.Property(e => e.TypeId)
                .ValueGeneratedNever()
                .HasColumnName("typeID");
            entity.Property(e => e.Volume).HasColumnName("volume");
        });

        modelBuilder.Entity<MapCelestialGraphic>(entity =>
        {
            entity.HasKey(e => e.CelestialId);

            entity.ToTable("mapCelestialGraphics");

            entity.Property(e => e.CelestialId)
                .ValueGeneratedNever()
                .HasColumnName("celestialID");
            entity.Property(e => e.HeightMap1).HasColumnName("heightMap1");
            entity.Property(e => e.HeightMap2).HasColumnName("heightMap2");
            entity.Property(e => e.Population)
                .HasColumnType("BOOLEAN")
                .HasColumnName("population");
            entity.Property(e => e.ShaderPreset).HasColumnName("shaderPreset");
        });

        modelBuilder.Entity<MapCelestialStatistic>(entity =>
        {
            entity.HasKey(e => e.CelestialId);

            entity.ToTable("mapCelestialStatistics");

            entity.Property(e => e.CelestialId)
                .ValueGeneratedNever()
                .HasColumnName("celestialID");
            entity.Property(e => e.Age)
                .HasColumnType("FLOAT")
                .HasColumnName("age");
            entity.Property(e => e.Density)
                .HasColumnType("FLOAT")
                .HasColumnName("density");
            entity.Property(e => e.Eccentricity)
                .HasColumnType("FLOAT")
                .HasColumnName("eccentricity");
            entity.Property(e => e.EscapeVelocity)
                .HasColumnType("FLOAT")
                .HasColumnName("escapeVelocity");
            entity.Property(e => e.Fragmented)
                .HasColumnType("BOOLEAN")
                .HasColumnName("fragmented");
            entity.Property(e => e.Life)
                .HasColumnType("FLOAT")
                .HasColumnName("life");
            entity.Property(e => e.Locked)
                .HasColumnType("BOOLEAN")
                .HasColumnName("locked");
            entity.Property(e => e.Luminosity)
                .HasColumnType("FLOAT")
                .HasColumnName("luminosity");
            entity.Property(e => e.Mass).HasColumnName("mass");
            entity.Property(e => e.MassDust)
                .HasColumnType("FLOAT")
                .HasColumnName("massDust");
            entity.Property(e => e.MassGas)
                .HasColumnType("FLOAT")
                .HasColumnName("massGas");
            entity.Property(e => e.OrbitPeriod)
                .HasColumnType("FLOAT")
                .HasColumnName("orbitPeriod");
            entity.Property(e => e.OrbitRadius)
                .HasColumnType("FLOAT")
                .HasColumnName("orbitRadius");
            entity.Property(e => e.Pressure)
                .HasColumnType("FLOAT")
                .HasColumnName("pressure");
            entity.Property(e => e.Radius)
                .HasColumnType("FLOAT")
                .HasColumnName("radius");
            entity.Property(e => e.RotationRate)
                .HasColumnType("FLOAT")
                .HasColumnName("rotationRate");
            entity.Property(e => e.SpectralClass)
                .HasColumnType("VARCHAR(10)")
                .HasColumnName("spectralClass");
            entity.Property(e => e.SurfaceGravity)
                .HasColumnType("FLOAT")
                .HasColumnName("surfaceGravity");
            entity.Property(e => e.Temperature)
                .HasColumnType("FLOAT")
                .HasColumnName("temperature");
        });

        modelBuilder.Entity<MapConstellation>(entity =>
        {
            entity.HasKey(e => e.ConstellationId);

            entity.ToTable("mapConstellations");

            entity.Property(e => e.ConstellationId)
                .ValueGeneratedNever()
                .HasColumnName("constellationID");
            entity.Property(e => e.ConstellationName)
                .HasColumnType("VARCHAR(100)")
                .HasColumnName("constellationName");
            entity.Property(e => e.FactionId).HasColumnName("factionID");
            entity.Property(e => e.Radius)
                .HasColumnType("FLOAT")
                .HasColumnName("radius");
            entity.Property(e => e.RegionId).HasColumnName("regionID");
            entity.Property(e => e.X)
                .HasColumnType("FLOAT")
                .HasColumnName("x");
            entity.Property(e => e.XMax)
                .HasColumnType("FLOAT")
                .HasColumnName("xMax");
            entity.Property(e => e.XMin)
                .HasColumnType("FLOAT")
                .HasColumnName("xMin");
            entity.Property(e => e.Y)
                .HasColumnType("FLOAT")
                .HasColumnName("y");
            entity.Property(e => e.YMax)
                .HasColumnType("FLOAT")
                .HasColumnName("yMax");
            entity.Property(e => e.YMin)
                .HasColumnType("FLOAT")
                .HasColumnName("yMin");
            entity.Property(e => e.Z)
                .HasColumnType("FLOAT")
                .HasColumnName("z");
            entity.Property(e => e.ZMax)
                .HasColumnType("FLOAT")
                .HasColumnName("zMax");
            entity.Property(e => e.ZMin)
                .HasColumnType("FLOAT")
                .HasColumnName("zMin");
        });

        modelBuilder.Entity<MapConstellationJump>(entity =>
        {
            entity.HasKey(e => new { e.FromConstellationId, e.ToConstellationId });

            entity.ToTable("mapConstellationJumps");

            entity.Property(e => e.FromConstellationId).HasColumnName("fromConstellationID");
            entity.Property(e => e.ToConstellationId).HasColumnName("toConstellationID");
            entity.Property(e => e.FromRegionId).HasColumnName("fromRegionID");
            entity.Property(e => e.ToRegionId).HasColumnName("toRegionID");
        });

        modelBuilder.Entity<MapDenormalize>(entity =>
        {
            entity.HasKey(e => e.ItemId);

            entity.ToTable("mapDenormalize");

            entity.HasIndex(e => e.ConstellationId, "ix_mapDenormalize_constellationID");

            entity.HasIndex(e => e.OrbitId, "ix_mapDenormalize_orbitID");

            entity.HasIndex(e => e.RegionId, "ix_mapDenormalize_regionID");

            entity.HasIndex(e => e.SolarSystemId, "ix_mapDenormalize_solarSystemID");

            entity.HasIndex(e => e.TypeId, "ix_mapDenormalize_typeID");

            entity.HasIndex(e => new { e.GroupId, e.ConstellationId }, "mapDenormalize_IX_groupConstellation");

            entity.HasIndex(e => new { e.GroupId, e.RegionId }, "mapDenormalize_IX_groupRegion");

            entity.HasIndex(e => new { e.GroupId, e.SolarSystemId }, "mapDenormalize_IX_groupSystem");

            entity.Property(e => e.ItemId)
                .ValueGeneratedNever()
                .HasColumnName("itemID");
            entity.Property(e => e.CelestialIndex).HasColumnName("celestialIndex");
            entity.Property(e => e.ConstellationId).HasColumnName("constellationID");
            entity.Property(e => e.GroupId).HasColumnName("groupID");
            entity.Property(e => e.ItemName)
                .HasColumnType("VARCHAR(100)")
                .HasColumnName("itemName");
            entity.Property(e => e.OrbitId).HasColumnName("orbitID");
            entity.Property(e => e.OrbitIndex).HasColumnName("orbitIndex");
            entity.Property(e => e.Radius)
                .HasColumnType("FLOAT")
                .HasColumnName("radius");
            entity.Property(e => e.RegionId).HasColumnName("regionID");
            entity.Property(e => e.Security)
                .HasColumnType("FLOAT")
                .HasColumnName("security");
            entity.Property(e => e.SolarSystemId).HasColumnName("solarSystemID");
            entity.Property(e => e.TypeId).HasColumnName("typeID");
            entity.Property(e => e.X)
                .HasColumnType("FLOAT")
                .HasColumnName("x");
            entity.Property(e => e.Y)
                .HasColumnType("FLOAT")
                .HasColumnName("y");
            entity.Property(e => e.Z)
                .HasColumnType("FLOAT")
                .HasColumnName("z");
        });

        modelBuilder.Entity<MapJump>(entity =>
        {
            entity.HasKey(e => e.StargateId);

            entity.ToTable("mapJumps");

            entity.Property(e => e.StargateId)
                .ValueGeneratedNever()
                .HasColumnName("stargateID");
            entity.Property(e => e.DestinationId).HasColumnName("destinationID");
        });

        modelBuilder.Entity<MapLandmark>(entity =>
        {
            entity.HasKey(e => e.LandmarkId);

            entity.ToTable("mapLandmarks");

            entity.Property(e => e.LandmarkId)
                .ValueGeneratedNever()
                .HasColumnName("landmarkID");
            entity.Property(e => e.Description).HasColumnName("description");
            entity.Property(e => e.IconId).HasColumnName("iconID");
            entity.Property(e => e.LandmarkName)
                .HasColumnType("VARCHAR(100)")
                .HasColumnName("landmarkName");
            entity.Property(e => e.LocationId).HasColumnName("locationID");
            entity.Property(e => e.X)
                .HasColumnType("FLOAT")
                .HasColumnName("x");
            entity.Property(e => e.Y)
                .HasColumnType("FLOAT")
                .HasColumnName("y");
            entity.Property(e => e.Z)
                .HasColumnType("FLOAT")
                .HasColumnName("z");
        });

        modelBuilder.Entity<MapLocationScene>(entity =>
        {
            entity.HasKey(e => e.LocationId);

            entity.ToTable("mapLocationScenes");

            entity.Property(e => e.LocationId)
                .ValueGeneratedNever()
                .HasColumnName("locationID");
            entity.Property(e => e.GraphicId).HasColumnName("graphicID");
        });

        modelBuilder.Entity<MapLocationWormholeClass>(entity =>
        {
            entity.HasKey(e => e.LocationId);

            entity.ToTable("mapLocationWormholeClasses");

            entity.Property(e => e.LocationId)
                .ValueGeneratedNever()
                .HasColumnName("locationID");
            entity.Property(e => e.WormholeClassId).HasColumnName("wormholeClassID");
        });

        modelBuilder.Entity<MapRegion>(entity =>
        {
            entity.HasKey(e => e.RegionId);

            entity.ToTable("mapRegions");

            entity.Property(e => e.RegionId)
                .ValueGeneratedNever()
                .HasColumnName("regionID");
            entity.Property(e => e.FactionId).HasColumnName("factionID");
            entity.Property(e => e.Nebula).HasColumnName("nebula");
            entity.Property(e => e.Radius)
                .HasColumnType("FLOAT")
                .HasColumnName("radius");
            entity.Property(e => e.RegionName)
                .HasColumnType("VARCHAR(100)")
                .HasColumnName("regionName");
            entity.Property(e => e.X)
                .HasColumnType("FLOAT")
                .HasColumnName("x");
            entity.Property(e => e.XMax)
                .HasColumnType("FLOAT")
                .HasColumnName("xMax");
            entity.Property(e => e.XMin)
                .HasColumnType("FLOAT")
                .HasColumnName("xMin");
            entity.Property(e => e.Y)
                .HasColumnType("FLOAT")
                .HasColumnName("y");
            entity.Property(e => e.YMax)
                .HasColumnType("FLOAT")
                .HasColumnName("yMax");
            entity.Property(e => e.YMin)
                .HasColumnType("FLOAT")
                .HasColumnName("yMin");
            entity.Property(e => e.Z)
                .HasColumnType("FLOAT")
                .HasColumnName("z");
            entity.Property(e => e.ZMax)
                .HasColumnType("FLOAT")
                .HasColumnName("zMax");
            entity.Property(e => e.ZMin)
                .HasColumnType("FLOAT")
                .HasColumnName("zMin");
        });

        modelBuilder.Entity<MapRegionJump>(entity =>
        {
            entity.HasKey(e => new { e.FromRegionId, e.ToRegionId });

            entity.ToTable("mapRegionJumps");

            entity.Property(e => e.FromRegionId).HasColumnName("fromRegionID");
            entity.Property(e => e.ToRegionId).HasColumnName("toRegionID");
        });

        modelBuilder.Entity<MapSolarSystem>(entity =>
        {
            entity.HasKey(e => e.SolarSystemId);

            entity.ToTable("mapSolarSystems");

            entity.HasIndex(e => e.ConstellationId, "ix_mapSolarSystems_constellationID");

            entity.HasIndex(e => e.RegionId, "ix_mapSolarSystems_regionID");

            entity.HasIndex(e => e.Security, "ix_mapSolarSystems_security");

            entity.Property(e => e.SolarSystemId)
                .ValueGeneratedNever()
                .HasColumnName("solarSystemID");
            entity.Property(e => e.Border)
                .HasColumnType("BOOLEAN")
                .HasColumnName("border");
            entity.Property(e => e.Constellation)
                .HasColumnType("BOOLEAN")
                .HasColumnName("constellation");
            entity.Property(e => e.ConstellationId).HasColumnName("constellationID");
            entity.Property(e => e.Corridor)
                .HasColumnType("BOOLEAN")
                .HasColumnName("corridor");
            entity.Property(e => e.FactionId).HasColumnName("factionID");
            entity.Property(e => e.Fringe)
                .HasColumnType("BOOLEAN")
                .HasColumnName("fringe");
            entity.Property(e => e.Hub)
                .HasColumnType("BOOLEAN")
                .HasColumnName("hub");
            entity.Property(e => e.International)
                .HasColumnType("BOOLEAN")
                .HasColumnName("international");
            entity.Property(e => e.Luminosity)
                .HasColumnType("FLOAT")
                .HasColumnName("luminosity");
            entity.Property(e => e.Radius)
                .HasColumnType("FLOAT")
                .HasColumnName("radius");
            entity.Property(e => e.RegionId).HasColumnName("regionID");
            entity.Property(e => e.Regional)
                .HasColumnType("BOOLEAN")
                .HasColumnName("regional");
            entity.Property(e => e.Security)
                .HasColumnType("FLOAT")
                .HasColumnName("security");
            entity.Property(e => e.SecurityClass)
                .HasColumnType("VARCHAR(2)")
                .HasColumnName("securityClass");
            entity.Property(e => e.SolarSystemName)
                .HasColumnType("VARCHAR(100)")
                .HasColumnName("solarSystemName");
            entity.Property(e => e.SunTypeId).HasColumnName("sunTypeID");
            entity.Property(e => e.X)
                .HasColumnType("FLOAT")
                .HasColumnName("x");
            entity.Property(e => e.XMax)
                .HasColumnType("FLOAT")
                .HasColumnName("xMax");
            entity.Property(e => e.XMin)
                .HasColumnType("FLOAT")
                .HasColumnName("xMin");
            entity.Property(e => e.Y)
                .HasColumnType("FLOAT")
                .HasColumnName("y");
            entity.Property(e => e.YMax)
                .HasColumnType("FLOAT")
                .HasColumnName("yMax");
            entity.Property(e => e.YMin)
                .HasColumnType("FLOAT")
                .HasColumnName("yMin");
            entity.Property(e => e.Z)
                .HasColumnType("FLOAT")
                .HasColumnName("z");
            entity.Property(e => e.ZMax)
                .HasColumnType("FLOAT")
                .HasColumnName("zMax");
            entity.Property(e => e.ZMin)
                .HasColumnType("FLOAT")
                .HasColumnName("zMin");
        });

        modelBuilder.Entity<MapSolarSystemJump>(entity =>
        {
            entity.HasKey(e => new { e.FromSolarSystemId, e.ToSolarSystemId });

            entity.ToTable("mapSolarSystemJumps");

            entity.Property(e => e.FromSolarSystemId).HasColumnName("fromSolarSystemID");
            entity.Property(e => e.ToSolarSystemId).HasColumnName("toSolarSystemID");
            entity.Property(e => e.FromConstellationId).HasColumnName("fromConstellationID");
            entity.Property(e => e.FromRegionId).HasColumnName("fromRegionID");
            entity.Property(e => e.ToConstellationId).HasColumnName("toConstellationID");
            entity.Property(e => e.ToRegionId).HasColumnName("toRegionID");
        });

        modelBuilder.Entity<MapUniverse>(entity =>
        {
            entity.HasKey(e => e.UniverseId);

            entity.ToTable("mapUniverse");

            entity.Property(e => e.UniverseId)
                .ValueGeneratedNever()
                .HasColumnName("universeID");
            entity.Property(e => e.Radius)
                .HasColumnType("FLOAT")
                .HasColumnName("radius");
            entity.Property(e => e.UniverseName)
                .HasColumnType("VARCHAR(100)")
                .HasColumnName("universeName");
            entity.Property(e => e.X)
                .HasColumnType("FLOAT")
                .HasColumnName("x");
            entity.Property(e => e.XMax)
                .HasColumnType("FLOAT")
                .HasColumnName("xMax");
            entity.Property(e => e.XMin)
                .HasColumnType("FLOAT")
                .HasColumnName("xMin");
            entity.Property(e => e.Y)
                .HasColumnType("FLOAT")
                .HasColumnName("y");
            entity.Property(e => e.YMax)
                .HasColumnType("FLOAT")
                .HasColumnName("yMax");
            entity.Property(e => e.YMin)
                .HasColumnType("FLOAT")
                .HasColumnName("yMin");
            entity.Property(e => e.Z)
                .HasColumnType("FLOAT")
                .HasColumnName("z");
            entity.Property(e => e.ZMax)
                .HasColumnType("FLOAT")
                .HasColumnName("zMax");
            entity.Property(e => e.ZMin)
                .HasColumnType("FLOAT")
                .HasColumnName("zMin");
        });

        modelBuilder.Entity<PlanetSchematic>(entity =>
        {
            entity.HasKey(e => e.SchematicId);

            entity.ToTable("planetSchematics");

            entity.Property(e => e.SchematicId)
                .ValueGeneratedNever()
                .HasColumnName("schematicID");
            entity.Property(e => e.CycleTime).HasColumnName("cycleTime");
            entity.Property(e => e.SchematicName)
                .HasColumnType("VARCHAR(255)")
                .HasColumnName("schematicName");
        });

        modelBuilder.Entity<PlanetSchematicsPinMap>(entity =>
        {
            entity.HasKey(e => new { e.SchematicId, e.PinTypeId });

            entity.ToTable("planetSchematicsPinMap");

            entity.Property(e => e.SchematicId).HasColumnName("schematicID");
            entity.Property(e => e.PinTypeId).HasColumnName("pinTypeID");
        });

        modelBuilder.Entity<PlanetSchematicsTypeMap>(entity =>
        {
            entity.HasKey(e => new { e.SchematicId, e.TypeId });

            entity.ToTable("planetSchematicsTypeMap");

            entity.Property(e => e.SchematicId).HasColumnName("schematicID");
            entity.Property(e => e.TypeId).HasColumnName("typeID");
            entity.Property(e => e.IsInput)
                .HasColumnType("BOOLEAN")
                .HasColumnName("isInput");
            entity.Property(e => e.Quantity).HasColumnName("quantity");
        });

        modelBuilder.Entity<RamActivity>(entity =>
        {
            entity.HasKey(e => e.ActivityId);

            entity.ToTable("ramActivities");

            entity.Property(e => e.ActivityId)
                .ValueGeneratedNever()
                .HasColumnName("activityID");
            entity.Property(e => e.ActivityName)
                .HasColumnType("VARCHAR(100)")
                .HasColumnName("activityName");
            entity.Property(e => e.Description)
                .HasColumnType("VARCHAR(1000)")
                .HasColumnName("description");
            entity.Property(e => e.IconNo)
                .HasColumnType("VARCHAR(5)")
                .HasColumnName("iconNo");
            entity.Property(e => e.Published)
                .HasColumnType("BOOLEAN")
                .HasColumnName("published");
        });

        modelBuilder.Entity<RamAssemblyLineStation>(entity =>
        {
            entity.HasKey(e => new { e.StationId, e.AssemblyLineTypeId });

            entity.ToTable("ramAssemblyLineStations");

            entity.HasIndex(e => e.OwnerId, "ix_ramAssemblyLineStations_ownerID");

            entity.HasIndex(e => e.RegionId, "ix_ramAssemblyLineStations_regionID");

            entity.HasIndex(e => e.SolarSystemId, "ix_ramAssemblyLineStations_solarSystemID");

            entity.Property(e => e.StationId).HasColumnName("stationID");
            entity.Property(e => e.AssemblyLineTypeId).HasColumnName("assemblyLineTypeID");
            entity.Property(e => e.OwnerId).HasColumnName("ownerID");
            entity.Property(e => e.Quantity).HasColumnName("quantity");
            entity.Property(e => e.RegionId).HasColumnName("regionID");
            entity.Property(e => e.SolarSystemId).HasColumnName("solarSystemID");
            entity.Property(e => e.StationTypeId).HasColumnName("stationTypeID");
        });

        modelBuilder.Entity<RamAssemblyLineType>(entity =>
        {
            entity.HasKey(e => e.AssemblyLineTypeId);

            entity.ToTable("ramAssemblyLineTypes");

            entity.Property(e => e.AssemblyLineTypeId)
                .ValueGeneratedNever()
                .HasColumnName("assemblyLineTypeID");
            entity.Property(e => e.ActivityId).HasColumnName("activityID");
            entity.Property(e => e.AssemblyLineTypeName)
                .HasColumnType("VARCHAR(100)")
                .HasColumnName("assemblyLineTypeName");
            entity.Property(e => e.BaseCostMultiplier)
                .HasColumnType("FLOAT")
                .HasColumnName("baseCostMultiplier");
            entity.Property(e => e.BaseMaterialMultiplier)
                .HasColumnType("FLOAT")
                .HasColumnName("baseMaterialMultiplier");
            entity.Property(e => e.BaseTimeMultiplier)
                .HasColumnType("FLOAT")
                .HasColumnName("baseTimeMultiplier");
            entity.Property(e => e.Description)
                .HasColumnType("VARCHAR(1000)")
                .HasColumnName("description");
            entity.Property(e => e.MinCostPerHour)
                .HasColumnType("FLOAT")
                .HasColumnName("minCostPerHour");
            entity.Property(e => e.Volume)
                .HasColumnType("FLOAT")
                .HasColumnName("volume");
        });

        modelBuilder.Entity<RamAssemblyLineTypeDetailPerCategory>(entity =>
        {
            entity.HasKey(e => new { e.AssemblyLineTypeId, e.CategoryId });

            entity.ToTable("ramAssemblyLineTypeDetailPerCategory");

            entity.Property(e => e.AssemblyLineTypeId).HasColumnName("assemblyLineTypeID");
            entity.Property(e => e.CategoryId).HasColumnName("categoryID");
            entity.Property(e => e.CostMultiplier)
                .HasColumnType("FLOAT")
                .HasColumnName("costMultiplier");
            entity.Property(e => e.MaterialMultiplier)
                .HasColumnType("FLOAT")
                .HasColumnName("materialMultiplier");
            entity.Property(e => e.TimeMultiplier)
                .HasColumnType("FLOAT")
                .HasColumnName("timeMultiplier");
        });

        modelBuilder.Entity<RamAssemblyLineTypeDetailPerGroup>(entity =>
        {
            entity.HasKey(e => new { e.AssemblyLineTypeId, e.GroupId });

            entity.ToTable("ramAssemblyLineTypeDetailPerGroup");

            entity.Property(e => e.AssemblyLineTypeId).HasColumnName("assemblyLineTypeID");
            entity.Property(e => e.GroupId).HasColumnName("groupID");
            entity.Property(e => e.CostMultiplier)
                .HasColumnType("FLOAT")
                .HasColumnName("costMultiplier");
            entity.Property(e => e.MaterialMultiplier)
                .HasColumnType("FLOAT")
                .HasColumnName("materialMultiplier");
            entity.Property(e => e.TimeMultiplier)
                .HasColumnType("FLOAT")
                .HasColumnName("timeMultiplier");
        });

        modelBuilder.Entity<RamInstallationTypeContent>(entity =>
        {
            entity.HasKey(e => new { e.InstallationTypeId, e.AssemblyLineTypeId });

            entity.ToTable("ramInstallationTypeContents");

            entity.Property(e => e.InstallationTypeId).HasColumnName("installationTypeID");
            entity.Property(e => e.AssemblyLineTypeId).HasColumnName("assemblyLineTypeID");
            entity.Property(e => e.Quantity).HasColumnName("quantity");
        });

        modelBuilder.Entity<Skin>(entity =>
        {
            entity.ToTable("skins");

            entity.Property(e => e.SkinId)
                .ValueGeneratedNever()
                .HasColumnName("skinID");
            entity.Property(e => e.InternalName)
                .HasColumnType("VARCHAR(70)")
                .HasColumnName("internalName");
            entity.Property(e => e.SkinMaterialId).HasColumnName("skinMaterialID");
        });

        modelBuilder.Entity<SkinLicense>(entity =>
        {
            entity.HasKey(e => e.LicenseTypeId);

            entity.ToTable("skinLicense");

            entity.Property(e => e.LicenseTypeId)
                .ValueGeneratedNever()
                .HasColumnName("licenseTypeID");
            entity.Property(e => e.Duration).HasColumnName("duration");
            entity.Property(e => e.SkinId).HasColumnName("skinID");
        });

        modelBuilder.Entity<SkinMaterial>(entity =>
        {
            entity.ToTable("skinMaterials");

            entity.Property(e => e.SkinMaterialId)
                .ValueGeneratedNever()
                .HasColumnName("skinMaterialID");
            entity.Property(e => e.DisplayNameId).HasColumnName("displayNameID");
            entity.Property(e => e.MaterialSetId).HasColumnName("materialSetID");
        });

        modelBuilder.Entity<SkinShip>(entity =>
        {
            entity
                .HasNoKey()
                .ToTable("skinShip");

            entity.HasIndex(e => e.SkinId, "ix_skinShip_skinID");

            entity.HasIndex(e => e.TypeId, "ix_skinShip_typeID");

            entity.Property(e => e.SkinId).HasColumnName("skinID");
            entity.Property(e => e.TypeId).HasColumnName("typeID");
        });

        modelBuilder.Entity<StaOperation>(entity =>
        {
            entity.HasKey(e => e.OperationId);

            entity.ToTable("staOperations");

            entity.Property(e => e.OperationId)
                .ValueGeneratedNever()
                .HasColumnName("operationID");
            entity.Property(e => e.ActivityId).HasColumnName("activityID");
            entity.Property(e => e.AmarrStationTypeId).HasColumnName("amarrStationTypeID");
            entity.Property(e => e.Border).HasColumnName("border");
            entity.Property(e => e.CaldariStationTypeId).HasColumnName("caldariStationTypeID");
            entity.Property(e => e.Corridor).HasColumnName("corridor");
            entity.Property(e => e.Description)
                .HasColumnType("VARCHAR(1000)")
                .HasColumnName("description");
            entity.Property(e => e.Fringe).HasColumnName("fringe");
            entity.Property(e => e.GallenteStationTypeId).HasColumnName("gallenteStationTypeID");
            entity.Property(e => e.Hub).HasColumnName("hub");
            entity.Property(e => e.JoveStationTypeId).HasColumnName("joveStationTypeID");
            entity.Property(e => e.MinmatarStationTypeId).HasColumnName("minmatarStationTypeID");
            entity.Property(e => e.OperationName)
                .HasColumnType("VARCHAR(100)")
                .HasColumnName("operationName");
            entity.Property(e => e.Ratio).HasColumnName("ratio");
        });

        modelBuilder.Entity<StaOperationService>(entity =>
        {
            entity.HasKey(e => new { e.OperationId, e.ServiceId });

            entity.ToTable("staOperationServices");

            entity.Property(e => e.OperationId).HasColumnName("operationID");
            entity.Property(e => e.ServiceId).HasColumnName("serviceID");
        });

        modelBuilder.Entity<StaService>(entity =>
        {
            entity.HasKey(e => e.ServiceId);

            entity.ToTable("staServices");

            entity.Property(e => e.ServiceId)
                .ValueGeneratedNever()
                .HasColumnName("serviceID");
            entity.Property(e => e.Description)
                .HasColumnType("VARCHAR(1000)")
                .HasColumnName("description");
            entity.Property(e => e.ServiceName)
                .HasColumnType("VARCHAR(100)")
                .HasColumnName("serviceName");
        });

        modelBuilder.Entity<StaStation>(entity =>
        {
            entity.HasKey(e => e.StationId);

            entity.ToTable("staStations");

            entity.HasIndex(e => e.ConstellationId, "ix_staStations_constellationID");

            entity.HasIndex(e => e.CorporationId, "ix_staStations_corporationID");

            entity.HasIndex(e => e.OperationId, "ix_staStations_operationID");

            entity.HasIndex(e => e.RegionId, "ix_staStations_regionID");

            entity.HasIndex(e => e.SolarSystemId, "ix_staStations_solarSystemID");

            entity.HasIndex(e => e.StationTypeId, "ix_staStations_stationTypeID");

            entity.Property(e => e.StationId)
                .ValueGeneratedNever()
                .HasColumnType("BIGINT")
                .HasColumnName("stationID");
            entity.Property(e => e.ConstellationId).HasColumnName("constellationID");
            entity.Property(e => e.CorporationId).HasColumnName("corporationID");
            entity.Property(e => e.DockingCostPerVolume)
                .HasColumnType("FLOAT")
                .HasColumnName("dockingCostPerVolume");
            entity.Property(e => e.MaxShipVolumeDockable)
                .HasColumnType("FLOAT")
                .HasColumnName("maxShipVolumeDockable");
            entity.Property(e => e.OfficeRentalCost).HasColumnName("officeRentalCost");
            entity.Property(e => e.OperationId).HasColumnName("operationID");
            entity.Property(e => e.RegionId).HasColumnName("regionID");
            entity.Property(e => e.ReprocessingEfficiency)
                .HasColumnType("FLOAT")
                .HasColumnName("reprocessingEfficiency");
            entity.Property(e => e.ReprocessingHangarFlag).HasColumnName("reprocessingHangarFlag");
            entity.Property(e => e.ReprocessingStationsTake)
                .HasColumnType("FLOAT")
                .HasColumnName("reprocessingStationsTake");
            entity.Property(e => e.Security)
                .HasColumnType("FLOAT")
                .HasColumnName("security");
            entity.Property(e => e.SolarSystemId).HasColumnName("solarSystemID");
            entity.Property(e => e.StationName)
                .HasColumnType("VARCHAR(100)")
                .HasColumnName("stationName");
            entity.Property(e => e.StationTypeId).HasColumnName("stationTypeID");
            entity.Property(e => e.X)
                .HasColumnType("FLOAT")
                .HasColumnName("x");
            entity.Property(e => e.Y)
                .HasColumnType("FLOAT")
                .HasColumnName("y");
            entity.Property(e => e.Z)
                .HasColumnType("FLOAT")
                .HasColumnName("z");
        });

        modelBuilder.Entity<StaStationType>(entity =>
        {
            entity.HasKey(e => e.StationTypeId);

            entity.ToTable("staStationTypes");

            entity.Property(e => e.StationTypeId)
                .ValueGeneratedNever()
                .HasColumnName("stationTypeID");
            entity.Property(e => e.Conquerable)
                .HasColumnType("BOOLEAN")
                .HasColumnName("conquerable");
            entity.Property(e => e.DockEntryX)
                .HasColumnType("FLOAT")
                .HasColumnName("dockEntryX");
            entity.Property(e => e.DockEntryY)
                .HasColumnType("FLOAT")
                .HasColumnName("dockEntryY");
            entity.Property(e => e.DockEntryZ)
                .HasColumnType("FLOAT")
                .HasColumnName("dockEntryZ");
            entity.Property(e => e.DockOrientationX)
                .HasColumnType("FLOAT")
                .HasColumnName("dockOrientationX");
            entity.Property(e => e.DockOrientationY)
                .HasColumnType("FLOAT")
                .HasColumnName("dockOrientationY");
            entity.Property(e => e.DockOrientationZ)
                .HasColumnType("FLOAT")
                .HasColumnName("dockOrientationZ");
            entity.Property(e => e.OfficeSlots).HasColumnName("officeSlots");
            entity.Property(e => e.OperationId).HasColumnName("operationID");
            entity.Property(e => e.ReprocessingEfficiency)
                .HasColumnType("FLOAT")
                .HasColumnName("reprocessingEfficiency");
        });

        modelBuilder.Entity<TranslationTable>(entity =>
        {
            entity.HasKey(e => new { e.SourceTable, e.TranslatedKey });

            entity.ToTable("translationTables");

            entity.Property(e => e.SourceTable)
                .HasColumnType("VARCHAR(200)")
                .HasColumnName("sourceTable");
            entity.Property(e => e.TranslatedKey)
                .HasColumnType("VARCHAR(200)")
                .HasColumnName("translatedKey");
            entity.Property(e => e.DestinationTable)
                .HasColumnType("VARCHAR(200)")
                .HasColumnName("destinationTable");
            entity.Property(e => e.TcGroupId).HasColumnName("tcGroupID");
            entity.Property(e => e.TcId).HasColumnName("tcID");
        });

        modelBuilder.Entity<TrnTranslation>(entity =>
        {
            entity.HasKey(e => new { e.TcId, e.KeyId, e.LanguageId });

            entity.ToTable("trnTranslations");

            entity.Property(e => e.TcId).HasColumnName("tcID");
            entity.Property(e => e.KeyId).HasColumnName("keyID");
            entity.Property(e => e.LanguageId)
                .HasColumnType("VARCHAR(50)")
                .HasColumnName("languageID");
            entity.Property(e => e.Text).HasColumnName("text");
        });

        modelBuilder.Entity<TrnTranslationColumn>(entity =>
        {
            entity.HasKey(e => e.TcId);

            entity.ToTable("trnTranslationColumns");

            entity.Property(e => e.TcId)
                .ValueGeneratedNever()
                .HasColumnName("tcID");
            entity.Property(e => e.ColumnName)
                .HasColumnType("VARCHAR(128)")
                .HasColumnName("columnName");
            entity.Property(e => e.MasterId)
                .HasColumnType("VARCHAR(128)")
                .HasColumnName("masterID");
            entity.Property(e => e.TableName)
                .HasColumnType("VARCHAR(256)")
                .HasColumnName("tableName");
            entity.Property(e => e.TcGroupId).HasColumnName("tcGroupID");
        });

        modelBuilder.Entity<TrnTranslationLanguage>(entity =>
        {
            entity.HasKey(e => e.NumericLanguageId);

            entity.ToTable("trnTranslationLanguages");

            entity.Property(e => e.NumericLanguageId)
                .ValueGeneratedNever()
                .HasColumnName("numericLanguageID");
            entity.Property(e => e.LanguageId)
                .HasColumnType("VARCHAR(50)")
                .HasColumnName("languageID");
            entity.Property(e => e.LanguageName)
                .HasColumnType("VARCHAR(200)")
                .HasColumnName("languageName");
        });

        modelBuilder.Entity<WarCombatZone>(entity =>
        {
            entity.HasKey(e => e.CombatZoneId);

            entity.ToTable("warCombatZones");

            entity.Property(e => e.CombatZoneId)
                .ValueGeneratedNever()
                .HasColumnName("combatZoneID");
            entity.Property(e => e.CenterSystemId).HasColumnName("centerSystemID");
            entity.Property(e => e.CombatZoneName)
                .HasColumnType("VARCHAR(100)")
                .HasColumnName("combatZoneName");
            entity.Property(e => e.Description)
                .HasColumnType("VARCHAR(500)")
                .HasColumnName("description");
            entity.Property(e => e.FactionId).HasColumnName("factionID");
        });

        modelBuilder.Entity<WarCombatZoneSystem>(entity =>
        {
            entity.HasKey(e => e.SolarSystemId);

            entity.ToTable("warCombatZoneSystems");

            entity.Property(e => e.SolarSystemId)
                .ValueGeneratedNever()
                .HasColumnName("solarSystemID");
            entity.Property(e => e.CombatZoneId).HasColumnName("combatZoneID");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
