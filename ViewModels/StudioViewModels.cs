using IskolarTunes.Models;

namespace IskolarTunes.ViewModels;

public sealed class StudioDashboardViewModel
{
    public string StageName { get; set; } = string.Empty;
    public int TrackCount { get; set; }
    public int PublicTrackCount { get; set; }
    public long TotalPlays { get; set; }
    public int FollowerCount { get; set; }
    public IReadOnlyList<Track> RecentUploads { get; set; } = [];
    public IReadOnlyList<StudioActivityViewModel> RecentActivity { get; set; } = [];
}

public sealed class StudioActivityViewModel
{
    public string TrackTitle { get; set; } = string.Empty;
    public DateTime PlayedAt { get; set; }
}

public sealed class StudioPreviewViewModel
{
    public string Search { get; set; } = string.Empty;
    public IReadOnlyList<Track> Tracks { get; set; } = [];
}
