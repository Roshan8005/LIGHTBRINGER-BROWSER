using Lightbringer.Core.Entities;
using Lightbringer.Core.Services;

namespace Lightbringer.Mobile;

public partial class AdminPage : ContentPage
{
    private readonly IAdminAuthService _authService;
    private readonly IDailyTaskAdminService _taskService;
    private AdminSetupChallenge? _pendingSetup;
    private bool _recoveryMode;

    public AdminPage(IAdminAuthService authService, IDailyTaskAdminService taskService)
    {
        InitializeComponent();
        _authService = authService;
        _taskService = taskService;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await RefreshAuthenticationStateAsync();
    }

    public void OnAppResume()
    {
        _ = RefreshAuthenticationStateAsync();
    }

    private async Task RefreshAuthenticationStateAsync()
    {
        if (!await _authService.IsConfiguredAsync())
        {
            _pendingSetup ??= _authService.CreateSetupChallenge();
            SetupQrImage.Source = ImageSource.FromStream(() => new MemoryStream(_pendingSetup.QrPngBytes));
            SetupKeyLabel.Text = _pendingSetup.Base32Secret;
            RecoveryCodesLabel.Text = string.Join("   ", _pendingSetup.RecoveryCodes);
            ShowView(setup: true);
            return;
        }

        if (_authService.TryTouchActivity())
        {
            await LoadDashboardAsync();
            return;
        }

        LoginCodeEntry.Text = string.Empty;
        ShowView(login: true);
    }

    private void ShowView(bool setup = false, bool login = false, bool dashboard = false)
    {
        SetupView.IsVisible = setup;
        LoginView.IsVisible = login;
        DashboardView.IsVisible = dashboard;
    }

    private async Task LoadDashboardAsync()
    {
        ShowView(dashboard: true);
        TasksCollection.ItemsSource = await _taskService.GetAllTasksAsync();
    }

    private async void OnCopySetupKeyClicked(object? sender, EventArgs e)
    {
        if (_pendingSetup is not null)
        {
            await Clipboard.Default.SetTextAsync(_pendingSetup.Base32Secret);
            SetupErrorLabel.Text = "Setup key copied.";
        }
    }

    private async void OnCopyRecoveryClicked(object? sender, EventArgs e)
    {
        if (_pendingSetup is not null)
        {
            await Clipboard.Default.SetTextAsync(string.Join(Environment.NewLine, _pendingSetup.RecoveryCodes));
            SetupErrorLabel.Text = "Recovery codes copied.";
        }
    }

    private async void OnActivateSetupClicked(object? sender, EventArgs e)
    {
        if (_pendingSetup is null) return;
        if (!SavedCodesCheckBox.IsChecked)
        {
            SetupErrorLabel.Text = "Please confirm you have saved your recovery codes.";
            return;
        }

        var result = await _authService.ActivateSetupAsync(_pendingSetup, SetupCodeEntry.Text ?? string.Empty);
        if (!result.Success)
        {
            SetupErrorLabel.Text = result.ErrorMessage ?? "Verification failed.";
            return;
        }

        _pendingSetup = null;
        await LoadDashboardAsync();
    }

    private void OnToggleRecoveryModeClicked(object? sender, EventArgs e)
    {
        _recoveryMode = !_recoveryMode;
        RecoveryToggleButton.Text = _recoveryMode ? "Use 6-digit TOTP code" : "Use a recovery code";
        LoginCodeEntry.Text = string.Empty;
        LoginErrorLabel.Text = string.Empty;
    }

    private async void OnUnlockClicked(object? sender, EventArgs e)
    {
        var code = LoginCodeEntry.Text ?? string.Empty;
        var result = _recoveryMode
            ? await _authService.LoginWithRecoveryCodeAsync(code)
            : await _authService.LoginWithTotpAsync(code);

        if (!result.Success)
        {
            LoginErrorLabel.Text = result.ErrorMessage ?? "Authentication failed.";
            return;
        }

        await LoadDashboardAsync();
    }

    private async void OnLockNowClicked(object? sender, EventArgs e)
    {
        await _authService.LockSessionAsync("manual");
        LoginCodeEntry.Text = string.Empty;
        ShowView(login: true);
    }

    private async void OnToggleTaskClicked(object? sender, EventArgs e)
    {
        if ((sender as Button)?.CommandParameter is not DailyTaskEntity task) return;
        if (!EnsureAdminSession()) return;
        task.IsEnabled = !task.IsEnabled;
        await _taskService.SaveTaskAsync(task, "admin");
        TasksCollection.ItemsSource = await _taskService.GetAllTasksAsync();
    }

    private bool EnsureAdminSession()
    {
        if (_authService.TryTouchActivity())
        {
            return true;
        }

        LoginCodeEntry.Text = string.Empty;
        LoginErrorLabel.Text = "Admin session expired. Enter your TOTP code to continue.";
        ShowView(login: true);
        return false;
    }
}
