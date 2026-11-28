using IskolarTunes.Data;
using IskolarTunes.Models;
using IskolarTunes.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace IskolarTunes.Services;

public record FieldError(string Field, string Message);

public class ProfileService
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _users;

    public ProfileService(ApplicationDbContext db, UserManager<ApplicationUser> users)
    {
        _db = db;
        _users = users;
    }

    private static string? Clean(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

    public async Task<ProfileEditViewModel?> LoadAsync(string userId)
    {
        var u = await _db.Users.AsNoTracking()
            .Include(x => x.SocialLinks)
            .FirstOrDefaultAsync(x => x.Id == userId);
        if (u == null) return null;

        return new ProfileEditViewModel
        {
            Username = u.UserName ?? string.Empty,
            Email = u.Email ?? string.Empty,
            PhoneNumber = u.PhoneNumber,
            FullName = u.FullName ?? string.Empty,
            College = u.College,
            Program = u.Program,
            Birthdate = u.Birthdate,
            Bio = u.Bio,
            Location = u.Location,
            Website = u.Website,
            Pronouns = u.Pronouns,
            PublicFields = u.PublicFields | ProfileField.FullName,
            Links = u.SocialLinks.OrderBy(l => l.Id).ToList()
        };
    }

    // Returns the list of problems. An empty list means everything was saved.
    public async Task<List<FieldError>> SaveAsync(string userId, ProfileInput input)
    {
        var errors = new List<FieldError>();

        var college = Clean(input.College);
        if (college != null && !Colleges.Choices.Contains(college))
            errors.Add(new FieldError("College", "Choose a college from the list."));

        if (input.Birthdate is { } b && (b.Year < 1900 || b > DateOnly.FromDateTime(DateTime.UtcNow.AddDays(1))))
            errors.Add(new FieldError("Birthdate", "Enter a real birthdate."));

        string? website = null;
        if (Clean(input.Website) is { } rawWebsite)
        {
            if (!SocialLinkRules.TryNormalize(SocialPlatform.Website, rawWebsite, out var w, out var werr))
                errors.Add(new FieldError("Website", werr));
            else if (w.Length > 200)
                errors.Add(new FieldError("Website", "Use at most 200 characters."));
            else
                website = w;
        }

        var links = new List<UserSocialLink>();
        if (input.Links.Count > SocialLinkRules.MaxLinks)
        {
            errors.Add(new FieldError("Links", $"You can add up to {SocialLinkRules.MaxLinks} links."));
        }
        else
        {
            var seen = new HashSet<SocialPlatform>();
            var others = 0;

            for (var i = 0; i < input.Links.Count; i++)
            {
                var l = input.Links[i];

                if (!Enum.TryParse<SocialPlatform>(l.Platform, true, out var platform)
                    || !Enum.IsDefined(platform) || platform == SocialPlatform.Website)
                {
                    errors.Add(new FieldError($"Links[{i}].Platform", "Choose a platform."));
                    continue;
                }

                if (platform == SocialPlatform.Other)
                {
                    if (++others > SocialLinkRules.MaxOtherLinks)
                    {
                        errors.Add(new FieldError($"Links[{i}].Platform",
                            $"You can add up to {SocialLinkRules.MaxOtherLinks} Other links."));
                        continue;
                    }
                }
                else if (!seen.Add(platform))
                {
                    errors.Add(new FieldError($"Links[{i}].Platform",
                        $"You already added {SocialLinkRules.DisplayName(platform)}. Use Other for more."));
                    continue;
                }

                string? label = null;
                if (platform == SocialPlatform.Other)
                {
                    label = Clean(l.Label);
                    if (label == null || label.Length > 30 || label.Any(char.IsControl))
                    {
                        errors.Add(new FieldError($"Links[{i}].Label", "Give this link a label (up to 30 characters)."));
                        continue;
                    }
                }

                if (!SocialLinkRules.TryNormalize(platform, l.Value, out var normalized, out var err))
                {
                    errors.Add(new FieldError($"Links[{i}].Value", err));
                    continue;
                }

                links.Add(new UserSocialLink
                {
                    UserId = userId,
                    Platform = platform,
                    Label = label,
                    Value = normalized,
                    IsPublic = l.IsPublic
                });
            }
        }

        if (errors.Count > 0) return errors;

        var user = await _db.Users.Include(u => u.SocialLinks).FirstOrDefaultAsync(u => u.Id == userId);
        if (user == null)
        {
            errors.Add(new FieldError(string.Empty, "Account not found."));
            return errors;
        }

        user.FullName = input.FullName.Trim();
        user.College = college;
        user.Program = Clean(input.Program);
        user.Birthdate = input.Birthdate;
        user.Bio = Clean(input.Bio);
        user.Location = Clean(input.Location);
        user.Website = website;
        user.Pronouns = Clean(input.Pronouns);

        // Full name is always public. Email, phone and security data are not in ProfileField at all.
        var pub = ProfileField.FullName;
        foreach (var name in input.PublicFields)
        {
            if (Enum.IsDefined(typeof(ProfileField), name))
                pub |= (ProfileField)Enum.Parse(typeof(ProfileField), name);
        }
        user.PublicFields = pub;

        _db.UserSocialLinks.RemoveRange(user.SocialLinks.ToList());
        _db.UserSocialLinks.AddRange(links);
        await _db.SaveChangesAsync();

        var phone = Clean(input.PhoneNumber);
        if (phone != user.PhoneNumber)
        {
            var result = await _users.SetPhoneNumberAsync(user, phone);
            if (!result.Succeeded)
                errors.Add(new FieldError("PhoneNumber", string.Join(" ", result.Errors.Select(e => e.Description))));
        }

        return errors;
    }
}