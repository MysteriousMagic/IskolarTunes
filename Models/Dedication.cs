using System.ComponentModel.DataAnnotations;

namespace IskolarTunes.Models;

public class Dedication
{
    public int Id { get; set; }

    public string? FromUserId { get; set; }
    public ApplicationUser? FromUser { get; set; }

    [Required, StringLength(40)]
    public string FromName { get; set; } = string.Empty;

    public bool IsAnonymous { get; set; }

    [Required, StringLength(40)]
    public string ToName { get; set; } = string.Empty;

    public int? TrackId { get; set; }
    public Track? Track { get; set; }

    [Required, StringLength(140)]
    public string Message { get; set; } = string.Empty;

    public bool IsHidden { get; set; }
    public DateTime? AdminDeletedAt { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
