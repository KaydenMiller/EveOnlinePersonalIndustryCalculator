using EveOnline.Core.Ids;
using EveOnline.Industry.Domain.Aggregates;

namespace EveOnline.Industry.StaticData.Infrastructure;

public class EveOnlineStaticDataRepository
{
    private readonly EveOnlineDbContext _eveOnlineDbContext;
    
    public EveOnlineStaticDataRepository(
        EveOnlineDbContext eveOnlineDbContext)
    {
        _eveOnlineDbContext = eveOnlineDbContext;
    }

    public IEnumerable<Blueprint> GetBlueprints()
    {
        var blueprintData = _eveOnlineDbContext.IndustryBlueprints
            .Join(_eveOnlineDbContext.IndustryActivities, blueprint => blueprint.TypeId, activity => activity.TypeId,
                (blueprint, activity) => new
                {
                    TypeId = new TypeId(blueprint.TypeId),
                    activity.ActivityId,
                    blueprint.MaxProductionLimit,
                    activity.Time
                })
            .GroupBy(x => x.TypeId)
            .ToList();
        var activityProducts = _eveOnlineDbContext.IndustryActivityProducts.ToList();
        var activityMaterials = _eveOnlineDbContext.IndustryActivityMaterials.ToList();
        var activitySkills = _eveOnlineDbContext.IndustryActivitySkills.ToList();
        var activityProbabilities = _eveOnlineDbContext.IndustryActivityProbabilities.ToList();
        

        var blueprints = blueprintData.Select(x =>
        {
            var blueprint = new Blueprint(x.Key, x.First().MaxProductionLimit);

            foreach (var group in x)
            {
                var activity = blueprint.AddActivity(
                    new ActivityId(group.ActivityId),
                    group.Time is not null
                        ? TimeSpan.FromSeconds(group.Time.Value)
                        : null
                );

                var products = activityProducts
                    .Where(iap => iap.TypeId == activity.BlueprintId)
                    .Where(iap => iap.ActivityId == activity.Id);
                var materials = activityMaterials
                    .Where(iam => iam.TypeId == activity.BlueprintId)
                    .Where(iam => iam.ActivityId == activity.Id);
                var skills = activitySkills
                    .Where(ias => ias.TypeId == activity.BlueprintId)
                    .Where(ias => ias.ActivityId == activity.Id);

                foreach (var product in products)
                {
                    if (product.ProductTypeId is null)
                        continue;
                    
                    activity.AddProduct(
                        new TypeId(product.ProductTypeId.Value),
                        product.Quantity);
                }

                foreach (var material in materials)
                {
                    if (material.MaterialTypeId is null)
                        continue;
                    
                    activity.AddMaterialRequirement(
                        new TypeId(material.MaterialTypeId!.Value),
                        material.Quantity);
                }

                foreach (var skill in skills)
                {
                    if (skill.SkillId is null)
                        continue;
                    if (skill.Level is null)
                        continue;
                    
                    activity.AddSkillRequirement(
                        new TypeId(skill.SkillId!.Value), skill.Level.Value);
                }

                foreach (var probability in activityProbabilities)
                {
                    if (probability.ActivityId is null)
                        continue;
                    if (probability.Probability is null)
                        continue;
                    
                    activity.SetSuccessProbability((float)probability.Probability.Value);
                }
            }

            return blueprint;
        });

        return blueprints;
    }
    
    
}