using System.ComponentModel.DataAnnotations;

namespace IskolarTunes.ViewModels;

public class ArtistBecomeViewModel
{
    [Required, StringLength(60)]
    public string StageName { get; set; } = string.Empty;

    [Required, StringLength(10)]
    public string College { get; set; } = Colleges.Other;

    public bool RightsConfirmed { get; set; }
}
