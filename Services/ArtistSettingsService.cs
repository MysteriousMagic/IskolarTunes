using IskolarTunes.Data;
using IskolarTunes.Models;
using IskolarTunes.ViewModels;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace IskolarTunes.Services;

public sealed record ArtistSettingsSaveResult(IReadOnlyList<FieldError> Errors, string? PreviousPhotoPath)
{
    public bool Succeeded => Errors.Count == 0;
}

public class ArtistSettingsService
{
    private const int MaxLinks = 5;
    private readonly ApplicationDbContext _db;

    public ArtistSettingsService(ApplicationDbContext db) => _db = db;

    public async Task<ArtistSettingsProfileViewModel?> LoadProfileAsync(string userId)
    {
        var profile = await _db.ArtistProfiles.AsNoTracking()
            .Include(artist => artist.User)
                .ThenInclude(user => user.SocialLinks)
            .Where(artist => artist.UserId == userId)
            .Select(artist => new ArtistSettingsProfileViewModel
            {
                StageName = artist.StageName,
                College = artist.User.College,
                Bio = artist.User.Bio,
                ProfilePhotoPath = artist.ProfilePhotoPath,
                Links = artist.User.SocialLinks.OrderBy(link => link.Id)
                    .Select(link => new ArtistSettingsLinkViewModel
                    {
                        Platform = link.Platform.ToString(),
                        Label = link.Label,
                        Value = link.Value,
                        IsPublic = link.IsPublic
                    })
                    .ToList()
            })
            .SingleOrDefaultAsync();

        return profile;
    }

    public async Task<ArtistSettingsSaveResult> SaveProfileAsync(
        string userId,
        ArtistSettingsUpdateInput input,
        string? newPhotoPath,
        bool removePhoto)
    {
        var errors = new List<FieldError>();
        var stageName = input.StageName?.Trim() ?? string.Empty;
        var college = Clean(input.College);
        var bio = Clean(input.Bio);

        if (stageName.Length is < 2 or > 60)
            errors.Add(new FieldError("Profile.StageName", "Use 2 to 60 characters for your stage name."));
        else if (await _db.ArtistProfiles.AnyAsync(profile =>
                     profile.UserId != userId && profile.StageName == stageName))
            errors.Add(new FieldError("Profile.StageName", "That stage name is taken."));

        if (college?.Length > 100)
            errors.Add(new FieldError("Profile.College", "Use at most 100 characters."));
        if (bio?.Length > 500)
            errors.Add(new FieldError("Profile.Bio", "Use at most 500 characters."));

        var links = ValidateLinks(userId, input.Links, errors);
        if (errors.Count > 0) return new ArtistSettingsSaveResult(errors, null);

        var artist = await _db.ArtistProfiles
            .Include(profile => profile.User)
                .ThenInclude(user => user.SocialLinks)
            .SingleOrDefaultAsync(profile => profile.UserId == userId);
        if (artist == null)
            return new ArtistSettingsSaveResult([new FieldError(string.Empty, "Artist account not found.")], null);

        var previousPhotoPath = artist.ProfilePhotoPath;
        artist.StageName = stageName;
        if (newPhotoPath != null) artist.ProfilePhotoPath = newPhotoPath;
        else if (removePhoto) artist.ProfilePhotoPath = null;
        artist.User.College = college;
        artist.User.Bio = bio;
        artist.User.PublicFields |= ProfileField.FullName | ProfileField.College | ProfileField.Bio;
        _db.UserSocialLinks.RemoveRange(artist.User.SocialLinks);
        _db.UserSocialLinks.AddRange(links);

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException exception) when (IsUniqueConstraintViolation(exception))
        {
            if (await _db.ArtistProfiles.AsNoTracking()
                    .AnyAsync(profile => profile.UserId != userId && profile.StageName == stageName))
            {
                return new ArtistSettingsSaveResult(
                    [new FieldError("Profile.StageName", "That stage name is taken.")], null);
            }

            throw;
        }

        return new ArtistSettingsSaveResult([], previousPhotoPath);
    }

    private static List<UserSocialLink> ValidateLinks(
        string userId,
        List<LinkInput>? input,
        List<FieldError> errors)
    {
        var links = new List<UserSocialLink>();
        if (input == null)
        {
            errors.Add(new FieldError("Profile.Links", "The links list is required."));
            return links;
        }

        if (input.Count > MaxLinks)
        {
            errors.Add(new FieldError("Profile.Links", $"You can add up to {MaxLinks} links."));
            return links;
        }

        var seen = new HashSet<SocialPlatform>();
        var otherCount = 0;
        for (var index = 0; index < input.Count; index++)
        {
            var link = input[index];
            if (link == null)
            {
                errors.Add(new FieldError($"Profile.Links[{index}]", "The link entry is required."));
                continue;
            }

            if (!Enum.TryParse<SocialPlatform>(link.Platform, true, out var platform)
                || !Enum.IsDefined(platform))
            {
                errors.Add(new FieldError($"Profile.Links[{index}].Platform", "Choose a valid platform."));
                continue;
            }

            if (platform == SocialPlatform.Other)
            {
                if (++otherCount > SocialLinkRules.MaxOtherLinks)
                {
                    errors.Add(new FieldError($"Profile.Links[{index}].Platform",
                        $"You can add up to {SocialLinkRules.MaxOtherLinks} Other links."));
                    continue;
                }
            }
            else if (!seen.Add(platform))
            {
                errors.Add(new FieldError($"Profile.Links[{index}].Platform",
                    $"You already added {SocialLinkRules.DisplayName(platform)}."));
                continue;
            }

            var label = Clean(link.Label);
            if (platform == SocialPlatform.Other
                && (label == null || label.Length > 30 || label.Any(char.IsControl)))
            {
                errors.Add(new FieldError($"Profile.Links[{index}].Label", "Give this link a label (up to 30 characters)."));
                continue;
            }

            if (platform != SocialPlatform.Other && label != null)
            {
                errors.Add(new FieldError($"Profile.Links[{index}].Label", "Only Other links can have a custom label."));
                continue;
            }

            if (!SocialLinkRules.TryNormalize(platform, link.Value, out var normalized, out var error, allowHttp: true))
            {
                errors.Add(new FieldError($"Profile.Links[{index}].Value", error));
                continue;
            }

            links.Add(new UserSocialLink
            {
                UserId = userId,
                Platform = platform,
                Label = label,
                Value = normalized,
                IsPublic = link.IsPublic
            });
        }

        return links;
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static bool IsUniqueConstraintViolation(DbUpdateException exception)
    {
        for (Exception? cause = exception; cause != null; cause = cause.InnerException)
        {
            if (cause is SqlException sqlException && sqlException.Number is 2601 or 2627)
                return true;
        }

        return false;
    }
}
