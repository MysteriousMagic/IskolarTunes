using System.Security.Claims;
using IskolarTunes.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;

namespace IskolarTunes.Authorization;

public sealed class ApprovedArtistRequirement : IAuthorizationRequirement
{
}

public sealed class ApprovedArtistHandler : AuthorizationHandler<ApprovedArtistRequirement>
{
    private readonly ApplicationDbContext _db;

    public ApprovedArtistHandler(ApplicationDbContext db) => _db = db;

    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        ApprovedArtistRequirement requirement)
    {
        var userId = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null) return;

        var approved = await _db.ArtistProfiles.AsNoTracking()
            .AnyAsync(profile => profile.UserId == userId && profile.Status == ArtistStatus.Approved);
        if (approved)
            context.Succeed(requirement);
    }
}
