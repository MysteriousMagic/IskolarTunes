namespace IskolarTunes.ViewModels;

public class PublicLinkViewModel
{
    public string Name { get; set; } = string.Empty;
    public string Text { get; set; } = string.Empty;
    public string? Href { get; set; }
}

// Everything another person is allowed to see. There is no email, phone or username here on purpose.
public class PublicProfileViewModel
{
    public string? College { get; set; }
    public string? Program { get; set; }
    public string? Pronouns { get; set; }
    public string? Location { get; set; }
    public string? Birthdate { get; set; }
    public string? Bio { get; set; }
    public string? Website { get; set; }
    public List<PublicLinkViewModel> Links { get; set; } = new();
    public bool ShowPlays { get; set; } = true;

    public bool HasDetails =>
        Program != null || Pronouns != null || Location != null || Birthdate != null
        || Bio != null || Website != null || Links.Count > 0;
}