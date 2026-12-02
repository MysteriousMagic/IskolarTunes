using IskolarTunes.Models;

namespace IskolarTunes.Data;

public static class TrackQueries
{
    public static IQueryable<Track> PublicTracks(this IQueryable<Track> tracks) =>
        tracks.Where(track => track.AdminDeletedAt == null
            && track.Visibility == TrackVisibility.Public
            && track.Uploader != null
            && track.Uploader.AdminSuspendedAt == null
            && track.Uploader.AdminArchivedAt == null
            && track.Uploader.ArtistProfile != null
            && track.Uploader.ArtistProfile.Status == ArtistStatus.Approved);
}
