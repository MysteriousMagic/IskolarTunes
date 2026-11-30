using IskolarTunes.Models;

namespace IskolarTunes.ViewModels;

public sealed class PendingArtistViewModel
{
    public int ProfileId { get; init; }
    public string UserId { get; init; } = string.Empty;
    public string StageName { get; init; } = string.Empty;
    public string? Email { get; init; }
    public string? College { get; init; }
    public DateTime CreatedAt { get; init; }
}

public sealed class AdminArtistsViewModel
{
    public IReadOnlyList<PendingArtistViewModel> Artists { get; init; } = [];
}

public sealed class AdminReportsViewModel
{
    public IReadOnlyList<TakedownReport> TakedownReports { get; init; } = [];
    public IReadOnlyList<DedicationReport> DedicationReports { get; init; } = [];
}

public sealed class SettingsReportViewModel
{
    public IReadOnlyList<TrackReportOptionViewModel> ReportableTracks { get; init; } = [];
}

public sealed class TrackReportOptionViewModel
{
    public int Id { get; init; }
    public string Title { get; init; } = string.Empty;
    public string ArtistName { get; init; } = string.Empty;
}
