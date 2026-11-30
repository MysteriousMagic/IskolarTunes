using System.ComponentModel.DataAnnotations;

namespace IskolarTunes.Models;

public class ArtistProfile
{
    public int Id { get; set; }

    [Required]
    public string UserId { get; set; } = string.Empty;
    public ApplicationUser User { get; set; } = null!;

    [Required, StringLength(60)]
    public string StageName { get; set; } = string.Empty;

    public ArtistStatus Status { get; set; } = ArtistStatus.Pending;
    public bool IsVerified { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
