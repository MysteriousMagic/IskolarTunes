namespace IskolarTunes.Models;

public sealed class FolderItem
{
    public int Id { get; set; }
    public int FolderId { get; set; }
    public Folder? Folder { get; set; }
    public int? TrackId { get; set; }
    public Track? Track { get; set; }
    public int? PlaylistId { get; set; }
    public Playlist? Playlist { get; set; }
    public int? ReleaseId { get; set; }
    public Release? Release { get; set; }
    public DateTime AddedAt { get; set; } = DateTime.UtcNow;
}
