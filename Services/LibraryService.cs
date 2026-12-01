using IskolarTunes.Data;
using IskolarTunes.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace IskolarTunes.Services;

public sealed record LibraryCreateResult(bool Success, string Message);

public sealed class LibraryService
{
    private const int MaxItems = 60;
    private const int MaxNameLength = 40;
    private const int MaxQueryLength = 100;
    private static readonly string[] Filters = ["all", "playlists", "albums", "singles", "extended-plays", "mixtapes", "artists"];
    private static readonly string[] Sorts = ["recents", "recently-added", "release-date", "alphabetical", "creator"];
    private static readonly string[] Views = ["default-list", "compact-list", "compact-grid", "default-grid"];

    private readonly ApplicationDbContext _db;
    private readonly UserSettingsService _settings;

    public LibraryService(ApplicationDbContext db, UserSettingsService settings)
    {
        _db = db;
        _settings = settings;
    }

    public async Task<LibraryViewModel> GetItemsAsync(
        string userId,
        string? filter,
        string? sort,
        string? view,
        string? query)
    {
        var settings = await _settings.GetAllAsync(userId);
        var selectedFilter = Normalize(filter, Filters, "all");
        var selectedSort = Normalize(sort, Sorts, ResolveDefaultSort(settings));
        var selectedView = Normalize(view, Views, settings.GetValueOrDefault("libv") == "0" ? "default-grid" : "default-list");
        var search = string.IsNullOrWhiteSpace(query) ? string.Empty : query.Trim();
        if (search.Length > MaxQueryLength) search = search[..MaxQueryLength];
        var pattern = search.Length == 0 ? null : ToLikePattern(search);
        var includePlaylists = selectedFilter is "all" or "playlists";
        var items = new List<LibraryItemViewModel>();
        var likedTracks = new List<LikedTrackViewModel>();

        if (includePlaylists)
        {
            var playlistsQuery = _db.Playlists.AsNoTracking().Where(playlist => playlist.OwnerId == userId);
            if (pattern is not null)
            {
                playlistsQuery = playlistsQuery.Where(playlist =>
                    EF.Functions.Like(playlist.Name, pattern, "\\")
                    || EF.Functions.Like(playlist.Owner!.FullName, pattern, "\\"));
            }

            var playlists = ApplyPlaylistSort(playlistsQuery, selectedSort);
            items.AddRange(await playlists.Take(MaxItems).Select(playlist => new LibraryItemViewModel
            {
                Id = playlist.Id,
                Kind = LibraryItemKind.Playlist,
                Name = playlist.Name,
                Creator = playlist.Owner!.FullName,
                Count = playlist.PlaylistTracks.Count(link => link.Track != null
                    && link.Track.Visibility == TrackVisibility.Public
                    && link.Track.Uploader!.ArtistProfile != null
                    && link.Track.Uploader.ArtistProfile.Status == ArtistStatus.Approved),
                AddedAt = playlist.CreatedAt
            }).ToListAsync());

            var foldersQuery = _db.Folders.AsNoTracking().Where(folder => folder.OwnerId == userId);
            if (pattern is not null)
            {
                foldersQuery = foldersQuery.Where(folder =>
                    EF.Functions.Like(folder.Name, pattern, "\\")
                    || EF.Functions.Like(folder.Owner!.FullName, pattern, "\\"));
            }

            var folders = ApplyFolderSort(foldersQuery, selectedSort);
            items.AddRange(await folders.Take(MaxItems).Select(folder => new LibraryItemViewModel
            {
                Id = folder.Id,
                Kind = LibraryItemKind.Folder,
                Name = folder.Name,
                Creator = folder.Owner!.FullName,
                Count = 0,
                AddedAt = folder.CreatedAt
            }).ToListAsync());

            var userName = await _db.Users.AsNoTracking()
                .Where(user => user.Id == userId)
                .Select(user => user.FullName)
                .FirstOrDefaultAsync() ?? "You";

            if (search.Length == 0
                || "Liked songs".Contains(search, StringComparison.OrdinalIgnoreCase)
                || userName.Contains(search, StringComparison.OrdinalIgnoreCase))
            {
                var likes = PublicLikes(userId);
                var likedCount = await likes.CountAsync();
                var latestLike = await likes.Select(like => (DateTime?)like.LikedAt).MaxAsync();
                items.Add(new LibraryItemViewModel
                {
                    Kind = LibraryItemKind.LikedSongs,
                    Name = "Liked songs",
                    Creator = userName,
                    Count = likedCount,
                    AddedAt = latestLike ?? DateTime.MinValue
                });

                if (search.Length == 0)
                {
                    likedTracks = await likes
                        .OrderByDescending(like => like.LikedAt)
                        .Take(MaxItems)
                        .Select(like => new LikedTrackViewModel
                        {
                            Id = like.Track!.Id,
                            Title = like.Track.Title,
                            ArtistName = like.Track.Uploader!.ArtistProfile!.StageName,
                            HasCover = like.Track.CoverImagePath != null
                        })
                        .ToListAsync();
                }
            }
        }

        items.Sort((left, right) => CompareItems(left, right, selectedSort));
        if (settings.GetValueOrDefault("favfirst") == "1")
        {
            var likedItem = items.FirstOrDefault(item => item.Kind == LibraryItemKind.LikedSongs);
            if (likedItem is not null)
            {
                items.Remove(likedItem);
                items.Insert(0, likedItem);
            }
        }

        return new LibraryViewModel
        {
            Items = items.Take(MaxItems).ToList(),
            LikedTracks = likedTracks,
            Filter = selectedFilter,
            Sort = selectedSort,
            View = selectedView,
            Query = search,
            LikedFirst = settings.GetValueOrDefault("favfirst") == "1"
        };
    }

    public async Task<LibraryCreateResult> CreatePlaylistAsync(string userId, string? name)
    {
        var normalizedName = NormalizeName(name);
        if (normalizedName is null)
            return new LibraryCreateResult(false, "Enter a playlist name with 1 to 40 characters.");

        _db.Playlists.Add(new Playlist { Name = normalizedName, OwnerId = userId });
        await _db.SaveChangesAsync();
        return new LibraryCreateResult(true, "Playlist created.");
    }

    public async Task<LibraryCreateResult> CreateFolderAsync(string userId, string? name)
    {
        var normalizedName = NormalizeName(name);
        if (normalizedName is null)
            return new LibraryCreateResult(false, "Enter a folder name with 1 to 40 characters.");

        _db.Folders.Add(new Folder { Name = normalizedName, OwnerId = userId });
        await _db.SaveChangesAsync();
        return new LibraryCreateResult(true, "Folder created.");
    }

    private IQueryable<TrackLike> PublicLikes(string userId) => _db.TrackLikes.AsNoTracking()
        .Where(like => like.UserId == userId
            && like.Track != null
            && like.Track.Visibility == TrackVisibility.Public
            && like.Track.Uploader!.ArtistProfile != null
            && like.Track.Uploader.ArtistProfile.Status == ArtistStatus.Approved);

    private static IQueryable<Playlist> ApplyPlaylistSort(IQueryable<Playlist> query, string sort) => sort switch
    {
        "alphabetical" or "creator" => query.OrderBy(playlist => playlist.Name),
        _ => query.OrderByDescending(playlist => playlist.CreatedAt)
    };

    private static IQueryable<Folder> ApplyFolderSort(IQueryable<Folder> query, string sort) => sort switch
    {
        "alphabetical" or "creator" => query.OrderBy(folder => folder.Name),
        _ => query.OrderByDescending(folder => folder.CreatedAt)
    };

    private static int CompareItems(LibraryItemViewModel left, LibraryItemViewModel right, string sort)
    {
        var comparison = sort switch
        {
            "alphabetical" => StringComparer.OrdinalIgnoreCase.Compare(left.Name, right.Name),
            "creator" => StringComparer.OrdinalIgnoreCase.Compare(left.Creator, right.Creator),
            "release-date" => (right.ReleaseYear ?? 0).CompareTo(left.ReleaseYear ?? 0),
            _ => right.AddedAt.CompareTo(left.AddedAt)
        };

        if (comparison == 0 && sort == "creator")
            comparison = StringComparer.OrdinalIgnoreCase.Compare(left.Name, right.Name);
        if (comparison == 0)
            comparison = StringComparer.OrdinalIgnoreCase.Compare(left.Name, right.Name);
        return comparison;
    }

    private static string ResolveDefaultSort(IReadOnlyDictionary<string, string> settings) =>
        settings.GetValueOrDefault("sort") switch
        {
            "1" => "alphabetical",
            "2" => "creator",
            _ => "recents"
        };

    private static string Normalize(string? value, IReadOnlyCollection<string> allowed, string fallback)
    {
        var normalized = value?.Trim().ToLowerInvariant();
        return normalized is not null && allowed.Contains(normalized) ? normalized : fallback;
    }

    private static string? NormalizeName(string? name)
    {
        var normalized = name?.Trim();
        return string.IsNullOrEmpty(normalized) || normalized.Length > MaxNameLength ? null : normalized;
    }

    private static string ToLikePattern(string value)
    {
        var escaped = value.Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("%", "\\%", StringComparison.Ordinal)
            .Replace("_", "\\_", StringComparison.Ordinal)
            .Replace("[", "\\[", StringComparison.Ordinal);
        return $"%{escaped}%";
    }
}
