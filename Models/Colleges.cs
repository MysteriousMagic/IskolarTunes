namespace IskolarTunes.Models;

public static class Colleges
{
    public const string Other = "Other";
    public const string None = "None";

    // Chips on Home (matches the mockup)
    public static readonly string[] Filters = { "CCIS", "CAL", "CE", "COC" };

    // Options in the Profile dropdown
    public static readonly string[] Choices = { "CCIS", "CAL", "CE", "COC", Other };
    public static readonly string[] ArtistRegistrationChoices = { "CCIS", "CAL", "CE", "COC", None, Other };

    public static string ForTrackMetadata(string? college) =>
        college != null && Choices.Contains(college, StringComparer.Ordinal) ? college : Other;
}