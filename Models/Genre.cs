using System.ComponentModel.DataAnnotations;

namespace IskolarTunes.Models;

public class Genre
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    public string Name { get; set; } = string.Empty;

    public ICollection<TrackGenre> TrackGenres { get; set; } = new List<TrackGenre>();
}
