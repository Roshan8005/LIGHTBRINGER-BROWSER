using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Lightbringer.Admin;
using Lightbringer.Core.Entities;
using Lightbringer.Core.Services;
using Lightbringer.Desktop.Services;
using Lightbringer.WebView2;

namespace Lightbringer.Desktop.ViewModels;

public sealed partial class ControlCenterViewModel : ObservableObject
{
    private readonly IFeatureRegistry _featureRegistry;
    private readonly IAuditLogger _auditLogger;
    private readonly IProfileService _profileService;
    private readonly IEntitlementService _entitlementService;
    private readonly IBrowserPaths _paths;
    private readonly LightbringerDefaults _defaults;
    private readonly IUpdateCheckService _updateCheckService;
    private readonly IWindowService _windowService;

    public ControlCenterViewModel(
        IFeatureRegistry featureRegistry,
        IAuditLogger auditLogger,
        IProfileService profileService,
        IEntitlementService entitlementService,
        IBrowserPaths paths,
        LightbringerDefaults defaults,
        IUpdateCheckService updateCheckService,
        IWindowService windowService)
    {
        _featureRegistry = featureRegistry;
        _auditLogger = auditLogger;
        _profileService = profileService;
        _entitlementService = entitlementService;
        _paths = paths;
        _defaults = defaults;
        _updateCheckService = updateCheckService;
        _windowService = windowService;
    }

    [RelayCommand]
    private void OpenAdminPanel() => _windowService.OpenAdminPanelWindow();

    public ObservableCollection<FeatureFlagEntity> FeatureFlags { get; } = new();
    public ObservableCollection<AuditLogEntity> AuditLogs { get; } = new();

    [ObservableProperty]
    private string _appVersion = string.Empty;

    [ObservableProperty]
    private string _dotnetVersion = string.Empty;

    [ObservableProperty]
    private string _webView2Version = string.Empty;

    [ObservableProperty]
    private string _databaseStatus = string.Empty;

    [ObservableProperty]
    private int _profileCount;

    [ObservableProperty]
    private string _workingSetMemoryMb = string.Empty;

    [ObservableProperty]
    private string _editionText = string.Empty;

    [ObservableProperty]
    private string _defaultsSummary = string.Empty;

    [ObservableProperty]
    private string _auditFilter = string.Empty;

    [ObservableProperty]
    private string _statusMessage = string.Empty;

    [ObservableProperty]
    private bool _canRollback;

    partial void OnAuditFilterChanged(string value) => _ = RefreshAuditLogsAsync();

    public async Task LoadAsync()
    {
        await _featureRegistry.EnsureSeededAsync();
        RefreshDiagnostics();
        await RefreshFlagsAsync();
        await RefreshAuditLogsAsync();
    }

    private void RefreshDiagnostics()
    {
        var ver = Assembly.GetExecutingAssembly().GetName().Version?.ToString() ?? "1.0.0.0";
        AppVersion = $"v{ver}";
        DotnetVersion = RuntimeInformation.FrameworkDescription;
        WebView2Version = WebView2RuntimeChecker.IsRuntimeAvailable(out var wv2Ver)
            ? wv2Ver ?? "Installed"
            : "Not Installed";
        DatabaseStatus = $"{_paths.DatabasePath} (WAL + FK ON)";
        EditionText = _entitlementService.CurrentEdition.ToString();
        DefaultsSummary = $"Homepage: {_defaults.HomepageUrl} | Search: {_defaults.DefaultSearchEngineId} | Channel: {_defaults.UpdateChannel} | Theme: {_defaults.DefaultTheme}";

        using var proc = Process.GetCurrentProcess();
        WorkingSetMemoryMb = $"{proc.WorkingSet64 / (1024.0 * 1024.0):0.0} MB";
    }

    private async Task RefreshFlagsAsync()
    {
        var profiles = await _profileService.GetProfilesAsync();
        ProfileCount = profiles.Count;

        var flags = await _featureRegistry.GetAllFlagsAsync();
        FeatureFlags.Clear();
        foreach (var f in flags)
        {
            FeatureFlags.Add(f);
        }

        CanRollback = _featureRegistry.CanRollbackLastChange;
    }

    private async Task RefreshAuditLogsAsync()
    {
        var logs = await _auditLogger.GetLogsAsync(AuditFilter);
        AuditLogs.Clear();
        foreach (var log in logs)
        {
            AuditLogs.Add(log);
        }
    }

    [RelayCommand]
    private async Task ToggleFlagAsync(FeatureFlagEntity? flag)
    {
        if (flag is null) return;

        try
        {
            await _featureRegistry.SetFlagEnabledAsync(flag.FeatureId, !flag.Enabled, "LocalFounder");
            StatusMessage = $"Updated '{flag.FeatureId}' -> {!flag.Enabled}.";
        }
        catch (InvalidOperationException ex)
        {
            StatusMessage = ex.Message;
        }

        await RefreshFlagsAsync();
        await RefreshAuditLogsAsync();
    }

    [RelayCommand]
    private async Task RollbackLastChangeAsync()
    {
        if (await _featureRegistry.RollbackLastChangeAsync("LocalFounder"))
        {
            StatusMessage = "Rolled back last feature flag change.";
            await RefreshFlagsAsync();
            await RefreshAuditLogsAsync();
        }
    }

    [RelayCommand]
    private async Task RefreshAllAsync()
    {
        RefreshDiagnostics();
        await RefreshFlagsAsync();
        await RefreshAuditLogsAsync();
    }

    [RelayCommand]
    private async Task CheckForUpdatesAsync()
    {
        StatusMessage = "Checking for updates...";
        StatusMessage = await _updateCheckService.CheckForUpdatesAsync();
    }
}
