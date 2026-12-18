using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Lightbringer.Core.Entities;
using Lightbringer.Core.Services;
using Lightbringer.Desktop.Services;

namespace Lightbringer.Desktop.ViewModels;

public sealed partial class ManageProfilesViewModel : ObservableObject
{
    private readonly IProfileService _profileService;
    private readonly IDialogService _dialogService;

    public ManageProfilesViewModel(IProfileService profileService, IDialogService dialogService)
    {
        _profileService = profileService;
        _dialogService = dialogService;
    }

    public ObservableCollection<ProfileEntity> Profiles { get; } = new();

    public IReadOnlyList<string> AccentColors { get; } =
    [
        "#0f2b4c",
        "#0369a1",
        "#047857",
        "#b45309",
        "#991b1b",
        "#6d28d9"
    ];

    [ObservableProperty]
    private ProfileEntity? _selectedProfile;

    [ObservableProperty]
    private string _newProfileName = string.Empty;

    [ObservableProperty]
    private string _newProfileAccent = "#0369a1";

    [ObservableProperty]
    private string _editName = string.Empty;

    [ObservableProperty]
    private string _editAccent = "#0f2b4c";

    [ObservableProperty]
    private string _statusMessage = string.Empty;

    partial void OnSelectedProfileChanged(ProfileEntity? value)
    {
        if (value is not null)
        {
            EditName = value.Name;
            EditAccent = value.AccentColor;
        }
    }

    public async Task LoadAsync()
    {
        var list = await _profileService.GetProfilesAsync();
        Profiles.Clear();
        foreach (var p in list)
        {
            Profiles.Add(p);
        }

        SelectedProfile ??= Profiles.FirstOrDefault();
    }

    [RelayCommand]
    private async Task CreateProfileAsync()
    {
        if (string.IsNullOrWhiteSpace(NewProfileName))
        {
            StatusMessage = "Enter a profile name.";
            return;
        }

        var created = await _profileService.CreateProfileAsync(NewProfileName, "globe", NewProfileAccent);
        NewProfileName = string.Empty;
        StatusMessage = $"Created profile '{created.Name}'.";
        await LoadAsync();
        SelectedProfile = Profiles.FirstOrDefault(p => p.Id == created.Id);
    }

    [RelayCommand]
    private async Task SaveSelectedAsync()
    {
        if (SelectedProfile is null || string.IsNullOrWhiteSpace(EditName))
        {
            return;
        }

        await _profileService.UpdateProfileAsync(SelectedProfile.Id, EditName, SelectedProfile.Icon, EditAccent);
        StatusMessage = $"Updated '{EditName}'.";
        var id = SelectedProfile.Id;
        await LoadAsync();
        SelectedProfile = Profiles.FirstOrDefault(p => p.Id == id);
    }

    [RelayCommand]
    private async Task SetDefaultAsync()
    {
        if (SelectedProfile is null)
        {
            return;
        }

        await _profileService.SetDefaultProfileAsync(SelectedProfile.Id);
        StatusMessage = $"'{SelectedProfile.Name}' is now the default profile.";
        var id = SelectedProfile.Id;
        await LoadAsync();
        SelectedProfile = Profiles.FirstOrDefault(p => p.Id == id);
    }

    [RelayCommand]
    private async Task DeleteSelectedAsync()
    {
        if (SelectedProfile is null)
        {
            return;
        }

        if (Profiles.Count <= 1)
        {
            StatusMessage = "Cannot delete the last remaining profile.";
            return;
        }

        if (!_dialogService.ConfirmDeleteProfile(SelectedProfile.Name))
        {
            return;
        }

        var targetName = SelectedProfile.Name;
        await _profileService.DeleteProfileAsync(SelectedProfile.Id, deleteDiskData: true);
        StatusMessage = $"Deleted '{targetName}'.";
        await LoadAsync();
    }
}
