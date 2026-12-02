using System.ComponentModel.DataAnnotations;

namespace IskolarTunes.Models;

public class Release
{
    public int Id { get; set; }

    [Required]
    public string OwnerId { get; set; } = string.Empty;
    public ApplicationUser? Owner { get; set; }

    [Required, StringLength(80)]
    public string Title { get; set; } = string.Empty;

    public ReleaseType ReleaseType { get; set; }

    [StringLength(40)]
    public string? CustomTypeName { get; set; }

    public int Year { get; set; } = DateTime.UtcNow.Year;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? AdminDeletedAt { get; set; }

    public ICollection<Track> Tracks { get; set; } = new List<Track>();
}
