using System.Collections.ObjectModel;
using System.IO;
using System.Windows;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Lightbringer.Core.Entities;
using Lightbringer.Core.Services;
using Lightbringer.Desktop.Services;

namespace Lightbringer.Desktop.ViewModels;

public sealed partial class AdminPanelViewModel : ObservableObject, IDisposable
{
    private readonly IAdminAuthService _authService;
    private readonly IDailyTaskAdminService _taskService;
    private readonly IAdminAnnouncementService _announcementService;
    private readonly IFeatureRegistry _featureRegistry;
    private readonly IAuditLogger _auditLogger;
    private readonly IWindowService _windowService;
    private readonly DispatcherTimer _timer;

    private AdminSetupChallenge? _pendingSetupChallenge;
    private AdminSetupChallenge? _pendingRebindChallenge;

    public AdminPanelViewModel(
        IAdminAuthService authService,
        IDailyTaskAdminService taskService,
        IAdminAnnouncementService announcementService,
        IFeatureRegistry featureRegistry,
        IAuditLogger auditLogger,
        IWindowService windowService)
    {
        _authService = authService;
        _taskService = taskService;
        _announcementService = announcementService;
        _featureRegistry = featureRegistry;
        _auditLogger = auditLogger;
        _windowService = windowService;

        _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _timer.Tick += OnTimerTick;
        _timer.Start();
    }

    public Func<string, string, string?>? SaveJsonFilePicker { get; set; }

    [ObservableProperty] private bool _isSetupState;
    [ObservableProperty] private bool _isLoginState;
    [ObservableProperty] private bool _isDashboardState;

    // Setup state
    [ObservableProperty] private BitmapImage? _setupQrImage;
    [ObservableProperty] private string _setupSecretKey = string.Empty;
    [ObservableProperty] private ObservableCollection<string> _setupRecoveryCodes = [];
    [ObservableProperty] private bool _hasSavedRecoveryCodes;
    [ObservableProperty] private string _setupVerificationCode = string.Empty;
    [ObservableProperty] private string _setupError = string.Empty;

    // Login state
    [ObservableProperty] private string _loginCode = string.Empty;
    [ObservableProperty] private bool _isRecoveryCodeMode;
    [ObservableProperty] private string _loginError = string.Empty;
    [ObservableProperty] private bool _isLockedOut;
    [ObservableProperty] private string _lockoutCountdownText = string.Empty;
    private DateTimeOffset? _lockoutUntilUtc;

    // Dashboard status
    [ObservableProperty] private string _statusBanner = string.Empty;

    // Tab 1: Daily Tasks
    [ObservableProperty] private ObservableCollection<DailyTaskEntity> _dailyTasks = [];
    [ObservableProperty] private DailyTaskEntity? _selectedTask;
    [ObservableProperty] private string _editTaskId = string.Empty;
    [ObservableProperty] private string _editTaskTitle = string.Empty;
    [ObservableProperty] private string _editTaskDescription = string.Empty;
    [ObservableProperty] private string _editTaskPointsLabel = "+10 LBG";
    [ObservableProperty] private string _editTaskPlatform = "General";
    [ObservableProperty] private string _editTaskTargetUrl = string.Empty;
    [ObservableProperty] private string _editTaskRefreshDate = DateTimeOffset.UtcNow.ToString("yyyy-MM-dd");
    [ObservableProperty] private bool _editTaskEnabled = true;

    public IReadOnlyList<string> PlatformOptions { get; } =
    [
        "General", "YouTube", "Facebook", "Instagram", "Telegram", "WhatsApp", "X", "LinkedIn"
    ];

    // Tab 2: Announcements
    [ObservableProperty] private ObservableCollection<AdminAnnouncementEntity> _announcements = [];
    [ObservableProperty] private AdminAnnouncementEntity? _selectedAnnouncement;
    [ObservableProperty] private long _editAnnouncementId;
    [ObservableProperty] private string _editAnnouncementTitle = string.Empty;
    [ObservableProperty] private string _editAnnouncementMessage = string.Empty;
    [ObservableProperty] private string _editAnnouncementVersion = "1.0.0";
    [ObservableProperty] private string _editAnnouncementLinkUrl = string.Empty;
    [ObservableProperty] private bool _editAnnouncementActive = true;

    // Tab 3: Feature Flags
    [ObservableProperty] private ObservableCollection<FeatureFlagEntity> _featureFlags = [];
    [ObservableProperty] private bool _canRollback;

    // Tab 4: Security & Audit
    [ObservableProperty] private ObservableCollection<AuditLogEntity> _auditLogs = [];
    [ObservableProperty] private string _securityCurrentTotpCode = string.Empty;
    [ObservableProperty] private ObservableCollection<string> _regeneratedCodes = [];
    [ObservableProperty] private bool _hasRegeneratedCodes;
    [ObservableProperty] private bool _isRebindMode;
    [ObservableProperty] private BitmapImage? _rebindQrImage;
    [ObservableProperty] private string _rebindSecretKey = string.Empty;
    [ObservableProperty] private string _rebindNewTotpCode = string.Empty;
    [ObservableProperty] private ObservableCollection<string> _rebindRecoveryCodes = [];
    [ObservableProperty] private string _securityFeedback = string.Empty;

    public async Task InitializeAsync()
    {
        var configured = await _authService.IsConfiguredAsync();
        if (!configured)
        {
            StartFirstTimeSetup();
            return;
        }

        if (_authService.TryTouchActivity())
        {
            await EnterDashboardAsync();
            return;
        }

        await EnterLoginGateAsync();
    }

    private void StartFirstTimeSetup()
    {
        _pendingSetupChallenge = _authService.CreateSetupChallenge();
        SetupSecretKey = _pendingSetupChallenge.Base32Secret;
        SetupQrImage = ToBitmapImage(_pendingSetupChallenge.QrPngBytes);
        SetupRecoveryCodes = new ObservableCollection<string>(_pendingSetupChallenge.RecoveryCodes);
        HasSavedRecoveryCodes = false;
        SetupVerificationCode = string.Empty;
        SetupError = string.Empty;

        IsSetupState = true;
        IsLoginState = false;
        IsDashboardState = false;
    }

    private async Task EnterLoginGateAsync()
    {
        LoginCode = string.Empty;
        LoginError = string.Empty;
        IsRecoveryCodeMode = false;

        var (locked, until, _) = await _authService.GetLockoutStatusAsync();
        IsLockedOut = locked;
        _lockoutUntilUtc = until;
        UpdateLockoutText();

        IsSetupState = false;
        IsLoginState = true;
        IsDashboardState = false;
    }

    private async Task EnterDashboardAsync()
    {
        IsSetupState = false;
        IsLoginState = false;
        IsDashboardState = true;
        if (!_authService.TryTouchActivity())
        {
            await EnterLoginGateAsync();
            return;
        }

        await _taskService.EnsureSeededAsync();
        await RefreshDashboardDataAsync();
        PrepareNewTaskForm();
        PrepareNewAnnouncementForm();
    }

    [RelayCommand]
    private void CopySetupSecret()
    {
        if (!string.IsNullOrWhiteSpace(SetupSecretKey))
        {
            Clipboard.SetText(SetupSecretKey);
            SetupError = "Setup key copied to clipboard.";
        }
    }

    [RelayCommand]
    private void CopyAllRecoveryCodes()
    {
        if (SetupRecoveryCodes.Count > 0)
        {
            Clipboard.SetText(string.Join(Environment.NewLine, SetupRecoveryCodes));
            SetupError = "All 8 recovery codes copied to clipboard.";
        }
    }

    [RelayCommand]
    private async Task ActivateSetupAsync()
    {
        if (_pendingSetupChallenge is null)
        {
            return;
        }

        if (!HasSavedRecoveryCodes)
        {
            SetupError = "Please confirm that you have saved your 8 recovery codes first.";
            return;
        }

        var result = await _authService.ActivateSetupAsync(_pendingSetupChallenge, SetupVerificationCode);
        if (!result.Success)
        {
            SetupError = result.ErrorMessage ?? "Verification failed.";
            return;
        }

        _pendingSetupChallenge = null;
        await EnterDashboardAsync();
    }

    [RelayCommand]
    private void ToggleRecoveryMode()
    {
        IsRecoveryCodeMode = !IsRecoveryCodeMode;
        LoginCode = string.Empty;
        LoginError = string.Empty;
    }

    [RelayCommand]
    private async Task UnlockAsync()
    {
        var result = IsRecoveryCodeMode
            ? await _authService.LoginWithRecoveryCodeAsync(LoginCode)
            : await _authService.LoginWithTotpAsync(LoginCode);

        if (result.Success)
        {
            LoginError = string.Empty;
            IsLockedOut = false;
            _lockoutUntilUtc = null;
            await EnterDashboardAsync();
            return;
        }

        LoginError = result.ErrorMessage ?? "Authentication failed.";
        IsLockedOut = result.IsLockedOut;
        _lockoutUntilUtc = result.LockoutUntilUtc;
        UpdateLockoutText();
    }

    [RelayCommand]
    private async Task RefreshDashboardDataAsync()
    {
        if (!RequireActiveSession()) return;
        DailyTasks = new ObservableCollection<DailyTaskEntity>(await _taskService.GetAllTasksAsync());
        Announcements = new ObservableCollection<AdminAnnouncementEntity>(await _announcementService.GetAllAsync());
        FeatureFlags = new ObservableCollection<FeatureFlagEntity>(await _featureRegistry.GetAllFlagsAsync());
        CanRollback = _featureRegistry.CanRollbackLastChange;
        AuditLogs = new ObservableCollection<AuditLogEntity>(await _auditLogger.GetLogsAsync(limit: 150));
    }

    partial void OnSelectedTaskChanged(DailyTaskEntity? value)
    {
        if (value is null) return;
        EditTaskId = value.Id;
        EditTaskTitle = value.Title;
        EditTaskDescription = value.Description;
        EditTaskPointsLabel = value.PointsLabel;
        EditTaskPlatform = value.Platform;
        EditTaskTargetUrl = value.TargetUrl ?? string.Empty;
        EditTaskRefreshDate = value.RefreshDate;
        EditTaskEnabled = value.IsEnabled;
    }

    [RelayCommand]
    private void PrepareNewTaskForm()
    {
        SelectedTask = null;
        EditTaskId = string.Empty;
        EditTaskTitle = string.Empty;
        EditTaskDescription = string.Empty;
        EditTaskPointsLabel = "+10 LBG";
        EditTaskPlatform = "General";
        EditTaskTargetUrl = string.Empty;
        EditTaskRefreshDate = DateTimeOffset.UtcNow.ToString("yyyy-MM-dd");
        EditTaskEnabled = true;
    }

    [RelayCommand]
    private async Task SaveTaskAsync()
    {
        if (!RequireActiveSession()) return;
        try
        {
            var entity = new DailyTaskEntity
            {
                Id = EditTaskId,
                Title = EditTaskTitle,
                Description = EditTaskDescription,
                PointsLabel = EditTaskPointsLabel,
                Platform = EditTaskPlatform,
                TargetUrl = string.IsNullOrWhiteSpace(EditTaskTargetUrl) ? null : EditTaskTargetUrl,
                RefreshDate = EditTaskRefreshDate,
                IsEnabled = EditTaskEnabled,
                SortOrder = SelectedTask?.SortOrder ?? 0
            };

            await _taskService.SaveTaskAsync(entity, "admin");
            await RefreshDashboardDataAsync();
            PrepareNewTaskForm();
            StatusBanner = "Daily task saved and homepage tasks-feed.json updated.";
        }
        catch (Exception ex)
        {
            StatusBanner = $"Error saving task: {ex.Message}";
        }
    }

    [RelayCommand]
    private async Task DeleteTaskAsync(DailyTaskEntity? task)
    {
        if (task is null) return;
        if (!RequireActiveSession()) return;
        await _taskService.DeleteTaskAsync(task.Id, "admin");
        await RefreshDashboardDataAsync();
        PrepareNewTaskForm();
        StatusBanner = $"Deleted task '{task.Title}' and updated tasks-feed.json.";
    }

    [RelayCommand]
    private async Task ToggleTaskEnabledAsync(DailyTaskEntity? task)
    {
        if (task is null) return;
        if (!RequireActiveSession()) return;
        task.IsEnabled = !task.IsEnabled;
        await _taskService.SaveTaskAsync(task, "admin");
        await RefreshDashboardDataAsync();
        StatusBanner = $"Task '{task.Title}' {(task.IsEnabled ? "enabled" : "disabled")}.";
    }

    [RelayCommand]
    private async Task MoveTaskUpAsync(DailyTaskEntity? task)
    {
        if (task is null) return;
        if (!RequireActiveSession()) return;
        await _taskService.MoveTaskAsync(task.Id, -1, "admin");
        await RefreshDashboardDataAsync();
    }

    [RelayCommand]
    private async Task MoveTaskDownAsync(DailyTaskEntity? task)
    {
        if (task is null) return;
        if (!RequireActiveSession()) return;
        await _taskService.MoveTaskAsync(task.Id, 1, "admin");
        await RefreshDashboardDataAsync();
    }

    [RelayCommand]
    private async Task ExportTasksFeedAsync()
    {
        if (!RequireActiveSession()) return;
        var path = SaveJsonFilePicker?.Invoke("Export Daily Tasks Feed JSON", "tasks-feed.json");
        if (string.IsNullOrWhiteSpace(path)) return;
        var saved = await _taskService.ExportTasksFeedAsync(path);
        StatusBanner = $"Exported tasks feed to {saved}";
    }

    partial void OnSelectedAnnouncementChanged(AdminAnnouncementEntity? value)
    {
        if (value is null) return;
        EditAnnouncementId = value.Id;
        EditAnnouncementTitle = value.Title;
        EditAnnouncementMessage = value.Message;
        EditAnnouncementVersion = value.VersionTag;
        EditAnnouncementLinkUrl = value.LinkUrl ?? string.Empty;
        EditAnnouncementActive = value.IsActive;
    }

    [RelayCommand]
    private void PrepareNewAnnouncementForm()
    {
        SelectedAnnouncement = null;
        EditAnnouncementId = 0;
        EditAnnouncementTitle = string.Empty;
        EditAnnouncementMessage = string.Empty;
        EditAnnouncementVersion = "1.0.0";
        EditAnnouncementLinkUrl = string.Empty;
        EditAnnouncementActive = true;
    }

    [RelayCommand]
    private async Task SaveAnnouncementAsync()
    {
        if (!RequireActiveSession()) return;
        try
        {
            var entity = new AdminAnnouncementEntity
            {
                Id = EditAnnouncementId,
                Title = EditAnnouncementTitle,
                Message = EditAnnouncementMessage,
                VersionTag = EditAnnouncementVersion,
                LinkUrl = string.IsNullOrWhiteSpace(EditAnnouncementLinkUrl) ? null : EditAnnouncementLinkUrl,
                IsActive = EditAnnouncementActive
            };
            await _announcementService.SaveAnnouncementAsync(entity, "admin");
            await RefreshDashboardDataAsync();
            PrepareNewAnnouncementForm();
            StatusBanner = "Announcement saved.";
        }
        catch (Exception ex)
        {
            StatusBanner = $"Error saving announcement: {ex.Message}";
        }
    }

    [RelayCommand]
    private async Task DeleteAnnouncementAsync(AdminAnnouncementEntity? item)
    {
        if (item is null) return;
        if (!RequireActiveSession()) return;
        await _announcementService.DeleteAnnouncementAsync(item.Id, "admin");
        await RefreshDashboardDataAsync();
        PrepareNewAnnouncementForm();
        StatusBanner = "Announcement deleted.";
    }

    [RelayCommand]
    private async Task ToggleAnnouncementActiveAsync(AdminAnnouncementEntity? item)
    {
        if (item is null) return;
        if (!RequireActiveSession()) return;
        item.IsActive = !item.IsActive;
        await _announcementService.SaveAnnouncementAsync(item, "admin");
        await RefreshDashboardDataAsync();
    }

    [RelayCommand]
    private async Task ExportUpdatesFeedAsync()
    {
        if (!RequireActiveSession()) return;
        var path = SaveJsonFilePicker?.Invoke("Export Updates & Announcements JSON", "updates-feed.json");
        if (string.IsNullOrWhiteSpace(path)) return;
        var saved = await _announcementService.ExportAnnouncementsFeedAsync(path);
        StatusBanner = $"Exported updates feed to {saved}";
    }

    [RelayCommand]
    private async Task ToggleFlagAsync(FeatureFlagEntity? flag)
    {
        if (flag is null) return;
        if (!RequireActiveSession()) return;
        var changed = await _featureRegistry.SetFlagEnabledAsync(flag.FeatureId, !flag.Enabled, "admin");
        StatusBanner = changed
            ? $"Updated feature flag '{flag.FeatureId}'."
            : $"Security flag '{flag.FeatureId}' is mandatory and cannot be disabled.";
        await RefreshDashboardDataAsync();
    }

    [RelayCommand]
    private async Task RollbackLastFlagAsync()
    {
        if (!RequireActiveSession()) return;
        await _featureRegistry.RollbackLastChangeAsync("admin");
        await RefreshDashboardDataAsync();
        StatusBanner = "Rolled back last feature flag change.";
    }

    [RelayCommand]
    private void OpenControlCenter()
    {
        if (!RequireActiveSession()) return;
        _windowService.OpenControlCenterWindow();
    }

    [RelayCommand]
    private async Task LockNowAsync()
    {
        await _authService.LockSessionAsync("manual");
        await EnterLoginGateAsync();
    }

    [RelayCommand]
    private async Task RegenerateRecoveryCodesAsync()
    {
        if (!RequireActiveSession()) return;
        var codes = await _authService.RegenerateRecoveryCodesAsync(SecurityCurrentTotpCode);
        if (codes is null)
        {
            SecurityFeedback = "Invalid current 6-digit TOTP code.";
            return;
        }

        RegeneratedCodes = new ObservableCollection<string>(codes);
        HasRegeneratedCodes = true;
        SecurityCurrentTotpCode = string.Empty;
        SecurityFeedback = "New recovery codes generated. Save them now — they are shown only once.";
        await RefreshDashboardDataAsync();
    }

    [RelayCommand]
    private void CopyRegeneratedCodes()
    {
        if (RegeneratedCodes.Count > 0)
        {
            Clipboard.SetText(string.Join(Environment.NewLine, RegeneratedCodes));
            SecurityFeedback = "Regenerated recovery codes copied to clipboard.";
        }
    }

    [RelayCommand]
    private void StartRebindTotp()
    {
        if (!RequireActiveSession()) return;
        _pendingRebindChallenge = _authService.CreateSetupChallenge();
        RebindSecretKey = _pendingRebindChallenge.Base32Secret;
        RebindQrImage = ToBitmapImage(_pendingRebindChallenge.QrPngBytes);
        RebindRecoveryCodes = new ObservableCollection<string>(_pendingRebindChallenge.RecoveryCodes);
        RebindNewTotpCode = string.Empty;
        IsRebindMode = true;
        SecurityFeedback = "Scan the new QR code, enter your current TOTP code and the new TOTP code, then click Confirm Re-bind.";
    }

    [RelayCommand]
    private async Task ConfirmRebindTotpAsync()
    {
        if (_pendingRebindChallenge is null) return;
        if (!RequireActiveSession()) return;

        var result = await _authService.RebindTotpAsync(SecurityCurrentTotpCode, _pendingRebindChallenge, RebindNewTotpCode);
        if (!result.Success)
        {
            SecurityFeedback = result.ErrorMessage ?? "Re-bind failed.";
            return;
        }

        _pendingRebindChallenge = null;
        IsRebindMode = false;
        SecurityCurrentTotpCode = string.Empty;
        RebindNewTotpCode = string.Empty;
        SecurityFeedback = "Google Authenticator re-bound and new recovery codes saved.";
        await RefreshDashboardDataAsync();
    }

    [RelayCommand]
    private void CancelRebindTotp()
    {
        _pendingRebindChallenge = null;
        IsRebindMode = false;
    }

    public async Task OnWindowClosingAsync()
    {
        _timer.Stop();
        await _authService.LockSessionAsync("window_closed");
    }

    private void OnTimerTick(object? sender, EventArgs e)
    {
        if (IsLoginState && IsLockedOut)
        {
            UpdateLockoutText();
        }
        else if (IsDashboardState && _authService.CheckAndEnforceInactivityTimeout())
        {
            _ = EnterLoginGateAsync();
            LoginError = "Session locked automatically after 30 minutes of inactivity.";
        }
    }

    private bool RequireActiveSession()
    {
        if (_authService.TryTouchActivity())
        {
            return true;
        }

        _timer.Stop();
        IsSetupState = false;
        IsDashboardState = false;
        IsLoginState = true;
        LoginCode = string.Empty;
        LoginError = "Admin session expired. Enter your TOTP code to continue.";
        return false;
    }

    private void UpdateLockoutText()
    {
        if (_lockoutUntilUtc is null)
        {
            IsLockedOut = false;
            LockoutCountdownText = string.Empty;
            return;
        }

        var remaining = _lockoutUntilUtc.Value - DateTimeOffset.UtcNow;
        if (remaining <= TimeSpan.Zero)
        {
            IsLockedOut = false;
            _lockoutUntilUtc = null;
            LockoutCountdownText = string.Empty;
            LoginError = string.Empty;
            return;
        }

        LockoutCountdownText = $"Locked out: retry in {remaining:mm\\:ss}";
    }

    private static BitmapImage ToBitmapImage(byte[] pngBytes)
    {
        using var ms = new MemoryStream(pngBytes);
        var image = new BitmapImage();
        image.BeginInit();
        image.CacheOption = BitmapCacheOption.OnLoad;
        image.StreamSource = ms;
        image.EndInit();
        image.Freeze();
        return image;
    }

    public void Dispose()
    {
        _timer.Stop();
    }
}
