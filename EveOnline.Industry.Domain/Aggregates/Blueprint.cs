using EveOnline.Core.Ids;

namespace EveOnline.Industry.Domain.Aggregates;

public class Blueprint : AggregateRoot<TypeId>
{
    public int? MaxProductionLimit { get; set; }

    public ICollection<BlueprintActivity> BlueprintActivities { get; set; } = [];
    
    public Blueprint(
        TypeId id,
        int? maxProductionLimit) : base(id)
    {
        MaxProductionLimit = maxProductionLimit;
    }

    public BlueprintActivity AddActivity(ActivityId activityId, TimeSpan? completionTime)
    {
        var activity = new BlueprintActivity(
            activityId,
            Id,
            completionTime);
        BlueprintActivities.Add(activity);
        return activity;
    }
}

public class BlueprintActivity : Entity<ActivityId>
{
    public TypeId BlueprintId { get; set; }
    public TimeSpan? CompletionTime { get; set; }
    public BlueprintProbability? Probability { get; set; }
    public ICollection<BlueprintTypeEntity> Products { get; set; }
    public ICollection<BlueprintTypeEntity> RequiredMaterials { get; set; }
    public ICollection<SkillRequirement> RequiredSkills { get; set; }

    public BlueprintActivity(
        ActivityId id,
        TypeId blueprintId,
        TimeSpan? completionTime) : base(id)
    {
        BlueprintId = blueprintId;
        CompletionTime = completionTime;
    }

    public void AddProduct(TypeId typeId, int? quantity)
    {
        var product = new BlueprintTypeEntity(typeId, quantity);
        Products.Add(product);
    }

    public void AddMaterialRequirement(TypeId typeId, int? quantity)
    {
        var material = new BlueprintTypeEntity(typeId, quantity);
        RequiredMaterials.Add(material);
    }

    public void AddSkillRequirement(TypeId skillId, int level)
    {
        var skill = new SkillRequirement(skillId, level);
        RequiredSkills.Add(skill);
    }

    public void SetSuccessProbability(float probability)
    {
        if (Probability is not null)
            Console.WriteLine($"Probability is already set to {Probability}");
        Probability = new BlueprintProbability(probability);
    }
}

public class BlueprintProbability
{
    public float SuccessProbability { get; set; }

    public BlueprintProbability(float successProbability)
    {
        SuccessProbability = successProbability;
    }
}

public class SkillRequirement : Entity<TypeId>
{
    public int RequiredLevel { get; }

    public SkillRequirement(
        TypeId id,
        int requiredLevel) : base(id)
    {
        RequiredLevel = requiredLevel;
    }
}

public class BlueprintTypeEntity : Entity<TypeId>
{
    public int? Quantity { get; set; }
    
    public BlueprintTypeEntity(
        TypeId id,
        int? quantity) : base(id)
    {
        Quantity = quantity;
    }
}