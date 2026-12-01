namespace IskolarTunes.Models;

public sealed class LibrarySavedRelease
{
    public string UserId { get; set; } = string.Empty;
    public ApplicationUser? User { get; set; }
    public int ReleaseId { get; set; }
    public Release? Release { get; set; }
    public DateTime SavedAt { get; set; } = DateTime.UtcNow;
}
