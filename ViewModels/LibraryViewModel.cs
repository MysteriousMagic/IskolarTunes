using IskolarTunes.Models;

namespace IskolarTunes.ViewModels;

public class LikedTrackViewModel
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string ArtistName { get; set; } = string.Empty;
    public bool HasCover { get; set; }
}

public class LibraryViewModel
{
    public List<Playlist> Playlists { get; set; } = new();
    public List<LikedTrackViewModel> Liked { get; set; } = new();
    public bool Grid { get; set; }
    public bool LikedFirst { get; set; }
}