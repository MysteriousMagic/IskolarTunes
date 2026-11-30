using System.ComponentModel.DataAnnotations;

namespace IskolarTunes.Models;

public class DedicationReport
{
    public int Id { get; set; }

    public int DedicationId { get; set; }
    public Dedication? Dedication { get; set; }

    public string? ReporterUserId { get; set; }
    public ApplicationUser? Reporter { get; set; }

    [Required, StringLength(300)]
    public string Reason { get; set; } = string.Empty;

    public ModerationReportStatus Status { get; set; } = ModerationReportStatus.Open;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
