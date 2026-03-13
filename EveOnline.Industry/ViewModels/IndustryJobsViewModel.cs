using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EveOnline.Core.Ids;
using EveOnline.Industry.Domain.Aggregates;
using EveOnline.Industry.Domain.Repositories;
using EveOnline.Industry.Services;
using NodaTime;

namespace EveOnline.Industry.ViewModels;

public partial class IndustryJobsViewModel : ViewModelBase, IStatusProvider
{
    private readonly IIndustryJobRepository _jobRepository;
    private readonly IndustrySyncService _industrySyncService;
    private readonly List<(CharacterId Id, string Name)> _characters;
    private DispatcherTimer? _refreshTimer;
    private List<IndustryJob> _allJobs = [];

    [ObservableProperty]
    private IReadOnlyList<IndustryJobRow> _jobs = [];

    [ObservableProperty]
    private IndustryJobRow? _selectedJob;

    [ObservableProperty]
    private string _statusText = "";

    [ObservableProperty]
    private bool _isLoading;

    [ObservableProperty]
    private string _slotUtilizationText = "";

    // Filters
    [ObservableProperty]
    private string _selectedCharacterFilter = "All Characters";

    [ObservableProperty]
    private string _selectedActivityFilter = "All Activities";

    [ObservableProperty]
    private string _selectedStatusFilter = "Active";

    public ObservableCollection<string> CharacterFilterOptions { get; } = ["All Characters"];
    public ObservableCollection<string> ActivityFilterOptions { get; } =
    [
        "All Activities",
        "Manufacturing",
        "ME Research",
        "TE Research",
        "Copying",
        "Invention",
        "Reaction"
    ];
    public ObservableCollection<string> StatusFilterOptions { get; } =
    [
        "All",
        "Active",
        "Delivered",
        "Ready",
        "Cancelled",
        "Paused"
    ];

    public string StatusBarText => StatusText;
    public event Action? StatusBarTextChanged;

    public IndustryJobsViewModel()
    {
        _jobRepository = null!;
        _industrySyncService = null!;
        _characters = [];
    }

    public IndustryJobsViewModel(
        IIndustryJobRepository jobRepository,
        IndustrySyncService industrySyncService,
        IEnumerable<(CharacterId Id, string Name)> characters)
    {
        _jobRepository = jobRepository;
        _industrySyncService = industrySyncService;
        _characters = characters.ToList();

        // Pre-populate character filter from authenticated characters
        foreach (var (_, name) in _characters.OrderBy(c => c.Name))
            CharacterFilterOptions.Add(name);

        _ = LoadJobsAsync();
        StartRefreshTimer();
    }

    partial void OnStatusTextChanged(string value)
    {
        StatusBarTextChanged?.Invoke();
    }

    partial void OnSelectedCharacterFilterChanged(string value) => ApplyFilters();
    partial void OnSelectedActivityFilterChanged(string value) => ApplyFilters();
    partial void OnSelectedStatusFilterChanged(string value) => ApplyFilters();

    [RelayCommand]
    private async Task RefreshJobs()
    {
        await LoadJobsAsync();
    }

    private async Task LoadJobsAsync()
    {
        if (_jobRepository is null) return;

        try
        {
            IsLoading = true;
            StatusText = "Loading industry jobs...";

            _allJobs = await Task.Run(() => _jobRepository.GetAllJobsAsync());

            // Build character filter options — merge authenticated characters with job data
            var previousSelection = SelectedCharacterFilter;

            var knownNames = new HashSet<string>(
                _characters.Select(c => c.Name),
                StringComparer.OrdinalIgnoreCase);

            // Add any installer names from jobs that aren't already known
            foreach (var name in _allJobs.Select(j => j.InstallerName).Where(n => !string.IsNullOrEmpty(n)))
                knownNames.Add(name);

            CharacterFilterOptions.Clear();
            CharacterFilterOptions.Add("All Characters");
            foreach (var name in knownNames.OrderBy(n => n))
                CharacterFilterOptions.Add(name);

            // Restore previous selection if it still exists
            SelectedCharacterFilter = CharacterFilterOptions.Contains(previousSelection)
                ? previousSelection
                : "All Characters";

            ApplyFilters();
            UpdateSlotUtilization();

            StatusText = $"{_allJobs.Count} total jobs loaded";
        }
        catch (Exception ex)
        {
            StatusText = $"Error loading jobs: {ex.Message}";
        }
        finally
        {
            IsLoading = false;
        }
    }

    private void ApplyFilters()
    {
        var now = SystemClock.Instance.GetCurrentInstant();
        var filtered = _allJobs.AsEnumerable();

        // Character filter
        if (!string.IsNullOrEmpty(SelectedCharacterFilter) && SelectedCharacterFilter != "All Characters")
        {
            if (SelectedCharacterFilter.StartsWith("Character ") &&
                long.TryParse(SelectedCharacterFilter.Replace("Character ", ""), out var id))
            {
                filtered = filtered.Where(j => (long)j.InstallerId == id);
            }
            else
            {
                filtered = filtered.Where(j => j.InstallerName == SelectedCharacterFilter);
            }
        }

        // Activity filter
        if (!string.IsNullOrEmpty(SelectedActivityFilter) && SelectedActivityFilter != "All Activities")
        {
            var activityType = SelectedActivityFilter switch
            {
                "Manufacturing" => IndustryActivityType.Manufacturing,
                "ME Research" => IndustryActivityType.ResearchME,
                "TE Research" => IndustryActivityType.ResearchTE,
                "Copying" => IndustryActivityType.Copying,
                "Invention" => IndustryActivityType.Invention,
                "Reaction" => IndustryActivityType.Reaction,
                _ => (IndustryActivityType?)null
            };

            if (activityType.HasValue)
                filtered = filtered.Where(j => j.ActivityType == activityType.Value);
        }

        // Status filter
        if (!string.IsNullOrEmpty(SelectedStatusFilter) && SelectedStatusFilter != "All")
        {
            var status = SelectedStatusFilter switch
            {
                "Active" => IndustryJobStatus.Active,
                "Delivered" => IndustryJobStatus.Delivered,
                "Ready" => IndustryJobStatus.Ready,
                "Cancelled" => IndustryJobStatus.Cancelled,
                "Paused" => IndustryJobStatus.Paused,
                _ => (IndustryJobStatus?)null
            };

            if (status.HasValue)
                filtered = filtered.Where(j => j.Status == status.Value);
        }

        // Sort: active first (by end date ASC), then completed (by end date DESC)
        var result = filtered
            .OrderBy(j => j.Status == IndustryJobStatus.Active ? 0 : 1)
            .ThenBy(j => j.Status == IndustryJobStatus.Active ? j.EndDate : Instant.MaxValue)
            .ThenByDescending(j => j.EndDate)
            .ToList();

        Jobs = result.Select(j => new IndustryJobRow(j, now)).ToList();

        var activeCount = result.Count(j => j.Status == IndustryJobStatus.Active);
        StatusText = activeCount > 0
            ? $"{result.Count} jobs ({activeCount} active)"
            : $"{result.Count} jobs";
    }

    private void UpdateSlotUtilization()
    {
        var activeJobs = _allJobs.Where(j => j.Status == IndustryJobStatus.Active).ToList();

        if (activeJobs.Count == 0)
        {
            SlotUtilizationText = "No active jobs";
            return;
        }

        var byCharacter = activeJobs
            .GroupBy(j => !string.IsNullOrEmpty(j.InstallerName) ? j.InstallerName : $"Char {(long)j.InstallerId}")
            .Select(g =>
            {
                var mfg = g.Count(j => j.ActivityType == IndustryActivityType.Manufacturing);
                var research = g.Count(j =>
                    j.ActivityType is IndustryActivityType.ResearchME or IndustryActivityType.ResearchTE or IndustryActivityType.Copying or IndustryActivityType.Invention);
                var reactions = g.Count(j => j.ActivityType == IndustryActivityType.Reaction);

                var parts = new List<string>();
                if (mfg > 0) parts.Add($"Mfg {mfg}");
                if (research > 0) parts.Add($"Sci {research}");
                if (reactions > 0) parts.Add($"React {reactions}");

                return $"{g.Key}: {string.Join(" | ", parts)}";
            });

        SlotUtilizationText = string.Join("    ", byCharacter);
    }

    private void StartRefreshTimer()
    {
        _refreshTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(30)
        };
        _refreshTimer.Tick += (_, _) => RefreshProgressBars();
        _refreshTimer.Start();
    }

    private void RefreshProgressBars()
    {
        var now = SystemClock.Instance.GetCurrentInstant();
        foreach (var row in Jobs)
        {
            row.UpdateProgress(now);
        }
    }
}

public partial class IndustryJobRow : ObservableObject
{
    private readonly IndustryJob _job;

    public int JobId => _job.JobId;
    public string ProductName => !string.IsNullOrEmpty(_job.ProductTypeName) ? _job.ProductTypeName : _job.BlueprintTypeName;
    public string BlueprintName => _job.BlueprintTypeName;
    public string Activity => _job.GetActivityDisplayName();
    public IndustryActivityType ActivityType => _job.ActivityType;
    public string CharacterName => !string.IsNullOrEmpty(_job.InstallerName) ? _job.InstallerName : $"Char {(long)_job.InstallerId}";
    public int Runs => _job.Runs;
    public double? Cost => _job.Cost;
    public string Status => _job.Status.ToString();
    public IndustryJobStatus JobStatus => _job.Status;
    public Instant EndDate => _job.EndDate;
    public string EndDateFormatted => FormatEndDate(_job.EndDate);
    public int? SuccessfulRuns => _job.SuccessfulRuns;

    public string IconUrl => _job.ProductTypeId.HasValue
        ? $"https://images.evetech.net/types/{_job.ProductTypeId.Value}/icon?size=32"
        : $"https://images.evetech.net/types/{_job.BlueprintTypeId}/icon?size=32";

    [ObservableProperty]
    private double _progressPercent;

    [ObservableProperty]
    private string _remainingTime = "";

    public IndustryJobRow(IndustryJob job, Instant now)
    {
        _job = job;
        UpdateProgress(now);
    }

    public void UpdateProgress(Instant now)
    {
        ProgressPercent = _job.GetProgressPercent(now);
        RemainingTime = _job.GetRemainingTimeFormatted(now);
    }

    private static string FormatEndDate(Instant instant)
    {
        var dto = instant.ToDateTimeOffset();
        var local = dto.ToLocalTime();
        return local.ToString("MMM d, HH:mm");
    }
}
