using EveOnline.Industry.Domain.Aggregates;

namespace EveOnline.Industry.Domain.Repositories;

/// <summary>
/// Summary DTO for lightweight blueprint browsing (no materials loaded).
/// </summary>
public record BlueprintSummary(
    int BlueprintTypeId,
    string BlueprintName,
    int? ProductTypeId,
    string? ProductName,
    string? CategoryPath,
    string[] CategorySegments,
    bool HasManufacturing,
    bool HasInvention,
    bool HasReaction);

/// <summary>
/// Repository interface for querying blueprint data from the SDE.
/// Domain-layer interface; implementation lives in StaticData.Infrastructure.
/// </summary>
public interface IBlueprintRepository
{
    /// <summary>
    /// Gets a full blueprint by its type ID, including all activities, materials, products, and skills.
    /// </summary>
    Task<Blueprint?> GetBlueprintByTypeIdAsync(int blueprintTypeId);

    /// <summary>
    /// Finds the blueprint that produces a given item type ID (manufacturing activity).
    /// </summary>
    Task<Blueprint?> GetBlueprintByProductTypeIdAsync(int productTypeId);

    /// <summary>
    /// Gets lightweight summaries of all published blueprints for tree browsing.
    /// </summary>
    Task<List<BlueprintSummary>> GetAllBlueprintSummariesAsync();

    /// <summary>
    /// Gets the type name for a given type ID.
    /// </summary>
    Task<string?> GetTypeNameAsync(int typeId);

    /// <summary>
    /// Checks whether a type ID has a manufacturing blueprint (i.e., can be built).
    /// </summary>
    Task<bool> IsBuildableAsync(int typeId);

    /// <summary>
    /// Gets the meta group ID for a type (e.g., 2 = T2).
    /// Returns null if not found or no meta type.
    /// </summary>
    Task<int?> GetMetaGroupIdAsync(int typeId);
}
