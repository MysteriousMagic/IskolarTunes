using IskolarTunes.Data;
using IskolarTunes.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace IskolarTunes.Services;

public sealed record TrackGenreUpdateResult(bool Ok, string? Message)
{
    public static TrackGenreUpdateResult Success() => new(true, null);
    public static TrackGenreUpdateResult Fail(string message) => new(false, message);
}

public class TrackMetadataService
{
    private const int MaxGenresPerTrack = 5;
    private readonly ApplicationDbContext _db;

    public TrackMetadataService(ApplicationDbContext db) => _db = db;

    public async Task<TrackGenreUpdateResult> ReplaceGenresAsync(
        Track track,
        IReadOnlyCollection<TrackGenreSelection> selections)
    {
        if (selections.Count > MaxGenresPerTrack)
            return TrackGenreUpdateResult.Fail("You can pick up to 5 genres.");

        if (selections.Select(selection => selection.GenreId).Distinct().Count() != selections.Count)
            return TrackGenreUpdateResult.Fail("Choose each genre only once.");

        if (selections.Any(selection => selection.CustomName?.Trim().Length > 40))
            return TrackGenreUpdateResult.Fail("Custom genre names must be 40 characters or fewer.");

        var genreIds = selections.Select(selection => selection.GenreId).ToArray();
        var existingGenreIds = await _db.Genres.AsNoTracking()
            .Where(genre => genreIds.Contains(genre.Id))
            .Select(genre => genre.Id)
            .ToListAsync();
        if (existingGenreIds.Count != genreIds.Length)
            return TrackGenreUpdateResult.Fail("One or more selected genres are unavailable.");

        if (track.Id != 0)
        {
            var existingLinks = await _db.TrackGenres
                .Where(link => link.TrackId == track.Id)
                .ToListAsync();
            _db.TrackGenres.RemoveRange(existingLinks);
        }

        track.TrackGenres.Clear();
        foreach (var selection in selections)
        {
            var customName = string.IsNullOrWhiteSpace(selection.CustomName)
                ? null
                : selection.CustomName.Trim();
            track.TrackGenres.Add(new TrackGenre
            {
                Track = track,
                GenreId = selection.GenreId,
                CustomName = customName
            });
        }

        return TrackGenreUpdateResult.Success();
    }
}
