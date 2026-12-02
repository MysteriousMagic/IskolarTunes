using System.ComponentModel.DataAnnotations;

namespace IskolarTunes.Models;

public sealed class AdminAccountTransfer
{
    public int Id { get; set; }

    [Required]
    public string SourceUserId { get; set; } = string.Empty;

    [Required]
    public string DestinationUserId { get; set; } = string.Empty;

    [Required]
    public string InitiatedByUserId { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [Required]
    public string DetailsJson { get; set; } = "{}";
}
