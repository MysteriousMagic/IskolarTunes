using System.ComponentModel.DataAnnotations;

namespace IskolarTunes.Models;

public class TrackGenre
{
    public int TrackId { get; set; }
    public Track Track { get; set; } = null!;

    public int GenreId { get; set; }
    public Genre Genre { get; set; } = null!;

    [StringLength(40)]
    public string? CustomName { get; set; }
}
