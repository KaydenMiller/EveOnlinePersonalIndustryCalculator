using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EveOnline.Core.Ids;
using EveOnline.Industry.Domain.Repositories;
using EveOnline.Industry.Helpers;
using EveOnline.Industry.StaticData.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace EveOnline.Industry.ViewModels;

public partial class CharacterProfileViewModel : ViewModelBase, IStatusProvider
{
    /// <summary>
    /// The "Magic 14" — core skills every EVE pilot should train to at least IV.
    /// Names match SDE InvTypes exactly. Mapped to their skill group for display.
    /// </summary>
    public static readonly Dictionary<string, string> Magic14SkillGroups = new(StringComparer.OrdinalIgnoreCase)
    {
        // Fitting
        ["CPU Management"] = "Engineering",
        ["Power Grid Management"] = "Engineering",
        ["Capacitor Management"] = "Engineering",
        ["Capacitor Systems Operation"] = "Engineering",
        // Shield
        ["Shield Management"] = "Shields",
        ["Shield Operation"] = "Shields",
        // Armor / Hull
        ["Hull Upgrades"] = "Armor",
        ["Mechanics"] = "Armor",
        // Navigation
        ["Navigation"] = "Navigation",
        ["Evasive Maneuvering"] = "Navigation",
        ["Warp Drive Operation"] = "Navigation",
        ["Spaceship Command"] = "Spaceship Command",
        // Targeting
        ["Long Range Targeting"] = "Targeting",
        ["Signature Analysis"] = "Targeting",
    };

    public static readonly HashSet<string> Magic14Skills =
        new(Magic14SkillGroups.Keys, StringComparer.OrdinalIgnoreCase);

    private readonly ISkillRepository? _skillRepository;
    private readonly EveOnlineDbContext? _sdeDb;
    private readonly List<(CharacterId Id, string Name)> _characters;
    private List<CharacterSkillRow> _allSkillRows = [];
    private CancellationTokenSource? _searchCts;

    [ObservableProperty]
    private string _selectedCharacterFilter = "";

    [ObservableProperty]
    private string _characterPortraitUrl = "";

    [ObservableProperty]
    private string _characterNameDisplay = "";

    [ObservableProperty]
    private string _characterIdDisplay = "";

    [ObservableProperty]
    private string _totalSpText = "";

    [ObservableProperty]
    private string _unallocatedSpText = "";

    [ObservableProperty]
    private string _skillCountText = "";

    [ObservableProperty]
    private IReadOnlyList<SkillGroupNode> _skillGroups = [];

    [ObservableProperty]
    private IReadOnlyList<SkillGroupNode> _column1Groups = [];

    [ObservableProperty]
    private IReadOnlyList<SkillGroupNode> _column2Groups = [];

    [ObservableProperty]
    private IReadOnlyList<SkillGroupNode> _column3Groups = [];

    [ObservableProperty]
    private string _searchText = "";

    [ObservableProperty]
    private bool _showTrainedOnly;

    [ObservableProperty]
    private bool _highlightMagic14;

    [ObservableProperty]
    private bool _showMagic14Only;

    [ObservableProperty]
    private string _magic14StatusText = "";

    [ObservableProperty]
    private bool _allExpanded = true;

    [ObservableProperty]
    private bool _isLoading;

    [ObservableProperty]
    private string _statusText = "";

    public ObservableCollection<string> CharacterFilterOptions { get; } = [];

    public string StatusBarText => StatusText;
    public event Action? StatusBarTextChanged;

    public CharacterProfileViewModel()
    {
        _characters = [];
    }

    public CharacterProfileViewModel(
        ISkillRepository skillRepository,
        EveOnlineDbContext sdeDb,
        IEnumerable<(CharacterId Id, string Name)> characters)
    {
        _skillRepository = skillRepository;
        _sdeDb = sdeDb;
        _characters = characters.ToList();

        foreach (var (_, name) in _characters.OrderBy(c => c.Name))
            CharacterFilterOptions.Add(name);

        if (CharacterFilterOptions.Count > 0)
            SelectedCharacterFilter = CharacterFilterOptions[0];
    }

    partial void OnStatusTextChanged(string value)
    {
        StatusBarTextChanged?.Invoke();
    }

    partial void OnSelectedCharacterFilterChanged(string value)
    {
        _ = LoadSkillsAsync();
    }

    partial void OnSearchTextChanged(string value)
    {
        _ = DebouncedFilterAsync();
    }

    partial void OnShowTrainedOnlyChanged(bool value)
    {
        ApplyFilters();
    }

    partial void OnHighlightMagic14Changed(bool value)
    {
        ApplyFilters();
    }

    partial void OnShowMagic14OnlyChanged(bool value)
    {
        if (value) HighlightMagic14 = true;
        ApplyFilters();
    }

    [RelayCommand]
    private void ToggleExpandAll()
    {
        AllExpanded = !AllExpanded;
        foreach (var group in SkillGroups)
            group.IsExpanded = AllExpanded;
    }

    private CharacterId? GetSelectedCharacterId()
    {
        if (string.IsNullOrEmpty(SelectedCharacterFilter)) return null;

        var match = _characters.FirstOrDefault(c => c.Name == SelectedCharacterFilter);
        return match.Id != default ? match.Id : null;
    }

    private async Task LoadSkillsAsync()
    {
        var characterId = GetSelectedCharacterId();
        if (characterId is null || _skillRepository is null) return;

        try
        {
            IsLoading = true;
            StatusText = "Loading skills...";

            // Update character header
            CharacterNameDisplay = SelectedCharacterFilter;
            CharacterIdDisplay = $"ID: {(long)characterId.Value}";
            CharacterPortraitUrl = $"https://images.evetech.net/characters/{(long)characterId.Value}/portrait?size=256";

            // Load trained skills, summary, and full SDE skill catalog on background threads
            var skillsTask = Task.Run(() => _skillRepository.GetSkillsAsync(characterId.Value));
            var summaryTask = Task.Run(() => _skillRepository.GetSkillSummaryAsync(characterId.Value));
            var sdeSkillsTask = _sdeDb is not null
                ? Task.Run(() => LoadSdeSkillCatalog())
                : Task.FromResult(new List<SdeSkillDefinition>());

            var skills = await skillsTask;
            var (totalSp, unallocatedSp) = await summaryTask;
            var sdeSkills = await sdeSkillsTask;

            TotalSpText = $"{totalSp:N0} SP";
            UnallocatedSpText = $"{unallocatedSp:N0} SP";
            SkillCountText = $"{skills.Count} trained";

            // Build trained skill lookup
            var trainedByName = skills.ToDictionary(s => s.SkillName, StringComparer.OrdinalIgnoreCase);

            // Merge: all SDE skills with trained data overlaid
            _allSkillRows = sdeSkills.Select(sde =>
            {
                if (trainedByName.TryGetValue(sde.SkillName, out var trained))
                {
                    return new CharacterSkillRow
                    {
                        SkillName = trained.SkillName,
                        GroupName = trained.GroupName,
                        GroupId = trained.GroupId,
                        ActiveLevel = trained.ActiveSkillLevel,
                        TrainedLevel = trained.TrainedSkillLevel,
                        Skillpoints = trained.SkillpointsInSkill
                    };
                }

                return new CharacterSkillRow
                {
                    SkillName = sde.SkillName,
                    GroupName = sde.GroupName,
                    GroupId = sde.GroupId,
                    ActiveLevel = 0,
                    TrainedLevel = 0,
                    Skillpoints = 0
                };
            }).ToList();

            ApplyFilters();

            StatusText = $"{skills.Count} skills trained, {_allSkillRows.Count} total";
        }
        catch (Exception ex)
        {
            StatusText = $"Error loading skills: {ex.Message}";
        }
        finally
        {
            IsLoading = false;
        }
    }

    private async Task DebouncedFilterAsync()
    {
        _searchCts?.Cancel();
        _searchCts = new CancellationTokenSource();
        var token = _searchCts.Token;

        try
        {
            await Task.Delay(300, token);
            if (!token.IsCancellationRequested)
                ApplyFilters();
        }
        catch (TaskCanceledException)
        {
            // Expected when search text changes rapidly
        }
    }

    private void ApplyFilters()
    {
        var filtered = _allSkillRows.AsEnumerable();

        // Filter by trained only
        if (ShowTrainedOnly)
            filtered = filtered.Where(s => s.ActiveLevel > 0);

        // Filter by Magic 14 only
        if (ShowMagic14Only)
            filtered = filtered.Where(s => Magic14Skills.Contains(s.SkillName));

        // Filter by search text
        if (!string.IsNullOrWhiteSpace(SearchText))
        {
            var pattern = SearchText.Trim();
            filtered = filtered.Where(s =>
                SearchHelpers.FuzzyMatch(s.SkillName, pattern) ||
                SearchHelpers.FuzzyMatch(s.GroupName, pattern));
        }

        var filteredList = filtered.ToList();

        // Group by group name, sorted alphabetically
        var groups = filteredList
            .GroupBy(s => new { s.GroupName, s.GroupId })
            .OrderBy(g => g.Key.GroupName)
            .Select(g => new SkillGroupNode
            {
                GroupName = g.Key.GroupName,
                GroupId = g.Key.GroupId,
                SkillCount = g.Count(),
                GroupSp = g.Sum(s => s.Skillpoints),
                Skills = g.OrderBy(s => s.SkillName).ToList(),
                HighlightMagic14 = HighlightMagic14,
                IsExpanded = AllExpanded
            })
            .ToList();

        SkillGroups = groups;
        DistributeAcrossColumns(groups);

        // Update Magic 14 status
        UpdateMagic14Status();

        if (!string.IsNullOrWhiteSpace(SearchText))
            StatusText = $"{filteredList.Count} skills matching \"{SearchText}\" in {groups.Count} groups";
    }

    private void UpdateMagic14Status()
    {
        if (!HighlightMagic14 && !ShowMagic14Only)
        {
            Magic14StatusText = "";
            return;
        }

        var magic14Rows = _allSkillRows.Where(s => Magic14Skills.Contains(s.SkillName)).ToList();
        var atFive = magic14Rows.Count(s => s.ActiveLevel >= 5);
        var atFour = magic14Rows.Count(s => s.ActiveLevel >= 4);
        var trained = magic14Rows.Count(s => s.ActiveLevel > 0);

        Magic14StatusText = $"Magic 14: {atFive}/14 at V, {atFour}/14 at IV+, {trained}/14 trained";
    }

    private List<SdeSkillDefinition> LoadSdeSkillCatalog()
    {
        if (_sdeDb is null) return [];

        return (from t in _sdeDb.InvTypes.AsNoTracking()
                join g in _sdeDb.InvGroups.AsNoTracking() on t.GroupId equals g.GroupId
                where g.CategoryId == 16 && (t.Published ?? false)
                orderby g.GroupName, t.TypeName
                select new SdeSkillDefinition
                {
                    SkillName = t.TypeName ?? $"Type {t.TypeId}",
                    GroupId = g.GroupId,
                    GroupName = g.GroupName ?? $"Group {g.GroupId}"
                })
            .ToList();
    }

    private void DistributeAcrossColumns(List<SkillGroupNode> groups)
    {
        const int columnCount = 3;
        var columns = new List<List<SkillGroupNode>>(columnCount);
        for (var i = 0; i < columnCount; i++)
            columns.Add([]);

        // Shortest-column-first: estimate height by skill count for balanced layout
        var columnHeights = new int[columnCount];
        foreach (var group in groups)
        {
            var shortestCol = 0;
            for (var i = 1; i < columnCount; i++)
            {
                if (columnHeights[i] < columnHeights[shortestCol])
                    shortestCol = i;
            }
            columns[shortestCol].Add(group);
            // Header ~40px + each skill ~28px (collapsed groups count as header only)
            columnHeights[shortestCol] += 40 + group.SkillCount * 28;
        }

        Column1Groups = columns[0];
        Column2Groups = columns[1];
        Column3Groups = columns[2];
    }
}

public partial class SkillGroupNode : ObservableObject
{
    public required string GroupName { get; init; }
    public int GroupId { get; init; }
    public int SkillCount { get; init; }
    public long GroupSp { get; init; }
    public string GroupSpFormatted => $"{GroupSp:N0} SP";
    public required List<CharacterSkillRow> Skills { get; init; }

    [ObservableProperty]
    private bool _isExpanded = true;

    public bool HighlightMagic14 { get; init; }
    public bool HasMagic14Skills => Skills.Any(s => s.IsMagic14);
}

public class SdeSkillDefinition
{
    public required string SkillName { get; init; }
    public int GroupId { get; init; }
    public required string GroupName { get; init; }
}

public class CharacterSkillRow
{
    public required string SkillName { get; init; }
    public required string GroupName { get; init; }
    public int GroupId { get; init; }
    public int ActiveLevel { get; init; }
    public int TrainedLevel { get; init; }
    public long Skillpoints { get; init; }
    public string SkillpointsFormatted => $"{Skillpoints:N0}";
    public string LevelDisplay => new string('\u25CF', ActiveLevel) + new string('\u25CB', 5 - ActiveLevel);
    public string LevelText => $"Level {ActiveLevel}";
    public bool IsMagic14 => CharacterProfileViewModel.Magic14Skills.Contains(SkillName);
}
