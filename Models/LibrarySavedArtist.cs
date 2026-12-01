namespace IskolarTunes.Models;

public sealed class LibrarySavedArtist
{
    public string UserId { get; set; } = string.Empty;
    public ApplicationUser? User { get; set; }
    public int ArtistProfileId { get; set; }
    public ArtistProfile? ArtistProfile { get; set; }
    public DateTime SavedAt { get; set; } = DateTime.UtcNow;
}
