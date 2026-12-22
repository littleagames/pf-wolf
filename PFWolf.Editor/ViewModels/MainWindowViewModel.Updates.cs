using System.ComponentModel;
using System.Diagnostics;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PFWolf.Updates;

namespace PFWolf.Editor.ViewModels;

// The banner saying a newer PFWolf is out (PFWolf.Common/Updates), and Help's update items
public sealed partial class MainWindowViewModel
{
    private Release? _newRelease;

    /// <summary>The banner over the editor: a newer version is out; null for none</summary>
    [ObservableProperty]
    private string? _updateMessage;

    /// <summary>Whether the editor looks for a newer version as it starts</summary>
    public bool ChecksForUpdates
    {
        get => _settings.CheckForUpdates;
        set
        {
            if (_settings.CheckForUpdates == value)
                return;
            _settings.CheckForUpdates = value;
            _settings.Save();
            OnPropertyChanged();
        }
    }

    /// <summary>Looks for a newer version as the editor starts, unless that's off; says nothing when there's none</summary>
    public async Task CheckForUpdatesAtStartAsync(UpdateCheck check, ReleaseVersion? current)
    {
        if (ChecksForUpdates && await check.FindNewer(current) is { } release && release.Tag != _settings.SkippedVersion)
            ShowUpdate(release);
    }

    /// <summary>Help, Check for updates now: asks however lately it was asked, and says what it finds</summary>
    [RelayCommand]
    private Task CheckForUpdatesNowAsync() => CheckForUpdatesNowAsync(UpdateCheck.Default, UpdateCheck.VersionOf(typeof(EditorInfo).Assembly));

    internal async Task CheckForUpdatesNowAsync(UpdateCheck check, ReleaseVersion? current)
    {
        Status = "Looking for a newer version…";
        var (release, answered) = await check.Check(current, force: true);
        if (release != null)
        {
            Status = "";
            ShowUpdate(release);
        }
        else
            Status = answered ? $"PFWolf {current} is the newest version." : "Couldn't look for a newer version: GitHub didn't answer.";
    }

    private void ShowUpdate(Release release)
    {
        _newRelease = release;
        UpdateMessage = $"PFWolf {release.Version} is available. What's new says what changes for mods.";
    }

    [RelayCommand]
    private void ShowWhatsNew() => OpenPage(_newRelease?.PageUrl);

    [RelayCommand]
    private void DownloadUpdate() => OpenPage(_newRelease?.DownloadUrl(UpdateCheck.Platform));

    /// <summary>Hides the banner, for good: until a version after this one is out</summary>
    [RelayCommand]
    private void SkipUpdate()
    {
        _settings.SkippedVersion = _newRelease?.Tag ?? "";
        _settings.Save();
        UpdateMessage = null;
    }

    /// <summary>Hides the banner until the editor starts again</summary>
    [RelayCommand]
    private void DismissUpdate() => UpdateMessage = null;

    private void OpenPage(string? url)
    {
        if (url == null)
            return;
        try
        {
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true })?.Dispose();
        }
        catch (Exception e) when (e is Win32Exception or InvalidOperationException or PlatformNotSupportedException)
        {
            Status = $"No browser could be opened. The page is at {url}";
        }
    }
}
