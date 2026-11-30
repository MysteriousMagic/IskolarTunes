using IskolarTunes.Data;
using IskolarTunes.Services;
using IskolarTunes.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace IskolarTunes.Controllers;

[Authorize]
public class TracksController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<TracksController> _logger;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IWebHostEnvironment _env;
    private readonly DedicationService _dedications;
    private readonly ArtistAccountService _artistAccounts;
    private readonly TrackMetadataService _trackMetadata;
    private readonly TrackUploadService _trackUploads;
    private readonly long _maxAudioBytes;

    private static readonly string[] ImageExtensions = { ".jpg", ".jpeg", ".png", ".webp" };
    private const long MaxImageBytes = 3 * 1024 * 1024;

    public TracksController(ApplicationDbContext context,
        UserManager<ApplicationUser> userManager,
        IWebHostEnvironment env,
        DedicationService dedications,
        ArtistAccountService artistAccounts,
        TrackMetadataService trackMetadata,
        TrackUploadService trackUploads,
        IConfiguration configuration,
        ILogger<TracksController> logger)
    {
        _context = context;
        _logger = logger;
        _userManager = userManager;
        _env = env;
        _dedications = dedications;
        _artistAccounts = artistAccounts;
        _trackMetadata = trackMetadata;
        _trackUploads = trackUploads;
        _maxAudioBytes = configuration.GetValue<long?>("Uploads:MaxBytes") ?? 30 * 1024 * 1024;
    }

    [HttpGet]
    public async Task<IActionResult> Trending()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var since = DateTime.UtcNow.AddDays(-7);

        var items = await _context.Tracks.PublicTracks()
            .Select(t => new TrendingTrackViewModel
            {
                Id = t.Id,
                Title = t.Title,
                ArtistName = t.Uploader!.ArtistProfile!.StageName,
                WeeklyPlays = t.Plays.Count(p => p.PlayedAt >= since),
                LikeCount = t.Likes.Count(),
                LikedByMe = t.Likes.Any(l => l.UserId == userId)
            })
            .Where(x => x.WeeklyPlays > 0)
            .OrderByDescending(x => x.WeeklyPlays)
            .ThenByDescending(x => x.LikeCount)
            .Take(20)
            .ToListAsync();

        return View(items);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleLike(int id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null) return Challenge();
        if (!await _context.Tracks.PublicTracks().AnyAsync(t => t.Id == id)) return NotFound();

        var like = await _context.TrackLikes
            .FirstOrDefaultAsync(l => l.TrackId == id && l.UserId == userId);

        TrackLike? likeToAdd = null;
        if (like == null)
        {
            likeToAdd = new TrackLike { TrackId = id, UserId = userId };
            _context.TrackLikes.Add(likeToAdd);
        }
        else
        {
            _context.TrackLikes.Remove(like);
        }

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (likeToAdd != null && IsUniqueConstraintViolation(ex))
        {
            _context.Entry(likeToAdd).State = EntityState.Detached;
        }

        var liked = await _context.TrackLikes.AnyAsync(l => l.TrackId == id && l.UserId == userId);
        var count = await _context.TrackLikes.CountAsync(l => l.TrackId == id);
        return Json(new { liked, count });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> RecordPlay(int id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null) return Challenge();

        await using var transaction = await _context.Database.BeginTransactionAsync();

        // Lock this track row so simultaneous play requests for it run one at a time.
        var trackFound = await _context.Tracks
            .PublicTracks()
            .Where(t => t.Id == id)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.PlayCount, t => t.PlayCount));

        if (trackFound == 0) return NotFound();

        var recent = DateTime.UtcNow.AddSeconds(-30);
        var alreadyRecorded = await _context.TrackPlays.AnyAsync(
            p => p.TrackId == id && p.UserId == userId && p.PlayedAt > recent);

        if (alreadyRecorded)
        {
            await transaction.CommitAsync();
            return NoContent();
        }

        _context.TrackPlays.Add(new TrackPlay { TrackId = id, UserId = userId });
        await _context.SaveChangesAsync();

        await _context.Tracks
            .Where(t => t.Id == id)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.PlayCount, t => t.PlayCount + 1));

        await transaction.CommitAsync();
        return NoContent();
    }

    // READ (list + search)
    public async Task<IActionResult> Index(string? search)
    {
        var query = _context.Tracks
            .PublicTracks()
            .Include(t => t.Uploader!)
                .ThenInclude(u => u.ArtistProfile)
            .Include(t => t.Likes)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(t =>
                t.Title.Contains(search) ||
                (t.Genre != null && t.Genre.Contains(search)) ||
                t.Uploader!.ArtistProfile!.StageName.Contains(search));
        }

        ViewData["Search"] = search;
        ViewData["UserId"] = _userManager.GetUserId(User);
        var tracks = await query.OrderByDescending(t => t.UploadedAt).ToListAsync();
        return View(tracks);
    }

    // READ (one)
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();

        var track = await _context.Tracks
            .PublicTracks()
            .Include(t => t.Uploader!)
                .ThenInclude(u => u.ArtistProfile)
            .Include(t => t.Likes)
            .FirstOrDefaultAsync(t => t.Id == id);

        if (track == null) return NotFound();
        ViewData["UserId"] = _userManager.GetUserId(User);
        return View(track);
    }

    // CREATE
    public async Task<IActionResult> Create()
    {
        var artistStatus = await GetCurrentArtistStatusAsync();
        if (artistStatus is not (ArtistStatus.Pending or ArtistStatus.Approved)) return Forbid();

        var user = await _userManager.GetUserAsync(User);
        var vm = new TrackFormViewModel
        {
            College = Colleges.ForTrackMetadata(user?.College),
            Visibility = artistStatus == ArtistStatus.Pending ? TrackVisibility.Draft : TrackVisibility.Public
        };
        await PrepareUploadFormAsync(vm, artistStatus);
        return View(vm);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(TrackFormViewModel vm)
    {
        var artistStatus = await GetCurrentArtistStatusAsync();
        if (artistStatus is not (ArtistStatus.Pending or ArtistStatus.Approved)) return Forbid();

        NormalizeUploadInput(vm);
        await PrepareUploadFormAsync(vm, artistStatus);
        var validation = _trackUploads.Validate(vm, vm.AvailableGenres, _maxAudioBytes, audioRequired: true);
        vm.UploadErrors.AddRange(validation.Errors);
        if (vm.CoverImage != null)
            await ValidateFileAsync(vm.CoverImage, nameof(vm.CoverImage), ImageExtensions, MaxImageBytes, "image");
        AddModelStateErrors(vm);
        if (vm.UploadErrors.Count > 0) return View(vm);

        var ownerId = _userManager.GetUserId(User)!;
        var visibility = artistStatus == ArtistStatus.Pending ? TrackVisibility.Draft : vm.Visibility;
        var now = DateTime.UtcNow;
        var track = new Track
        {
            Title = vm.Title,
            Description = vm.Description,
            FeaturedArtists = vm.FeaturedArtists,
            College = vm.College,
            Visibility = visibility,
            IsExplicit = vm.IsExplicit,
            RightsConfirmed = true,
            RightsConfirmedAt = now,
            DurationSeconds = validation.DurationSeconds ?? 180,
            FileFormat = validation.FileFormat!,
            OriginalFileName = Path.GetFileName(vm.AudioFile!.FileName)[..Math.Min(Path.GetFileName(vm.AudioFile.FileName).Length, 255)],
            FirstPublishedAt = visibility == TrackVisibility.Public ? now : null,
            UploaderId = ownerId
        };

        var genreResult = await _trackMetadata.ReplaceGenresAsync(track, BuildGenreSelections(vm));
        if (!genreResult.Ok)
        {
            vm.UploadErrors.Add(genreResult.Message!);
            return View(vm);
        }
        SetLegacyGenre(track, vm);

        var savedFiles = new List<(string FileName, string Folder)>();
        await using var transaction = await _context.Database.BeginTransactionAsync();
        try
        {
            track.AudioFilePath = await SaveFileAsync(vm.AudioFile, "audio");
            savedFiles.Add((track.AudioFilePath, "audio"));
            if (vm.CoverImage != null)
            {
                track.CoverImagePath = await SaveFileAsync(vm.CoverImage, "covers");
                savedFiles.Add((track.CoverImagePath, "covers"));
            }

            await SetReleaseAsync(track, vm, ownerId);
            _context.Tracks.Add(track);
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
        }
        catch (Exception operationException)
        {
            CleanupFilesAfterFailure(savedFiles, operationException);
            throw;
        }

        TempData["UploadSuccess"] = SuccessMessage(track);
        return track.Visibility == TrackVisibility.Public
            ? RedirectToAction(nameof(Details), new { id = track.Id })
            : RedirectToAction(nameof(Edit), new { id = track.Id });
    }

    // UPDATE
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();

        var track = await LoadTrackForEditingAsync(id.Value);
        if (track == null || !IsOwner(track)) return NotFound();
        var artistStatus = await GetCurrentArtistStatusAsync();
        if (artistStatus is not (ArtistStatus.Pending or ArtistStatus.Approved)) return Forbid();

        var vm = CreateUploadViewModel(track);
        await PrepareUploadFormAsync(vm, artistStatus);
        return View(vm);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, TrackFormViewModel vm)
    {
        if (id != vm.Id) return NotFound();

        var track = await LoadTrackForEditingAsync(id);
        if (track == null || !IsOwner(track)) return NotFound();
        var artistStatus = await GetCurrentArtistStatusAsync();
        if (artistStatus is not (ArtistStatus.Pending or ArtistStatus.Approved)) return Forbid();

        NormalizeUploadInput(vm);
        vm.ExistingAudioPath = track.AudioFilePath;
        vm.ExistingCoverPath = track.CoverImagePath;
        vm.ExistingDurationSeconds = track.DurationSeconds;
        vm.ExistingFileFormat = track.FileFormat;
        await PrepareUploadFormAsync(vm, artistStatus);
        var validation = _trackUploads.Validate(vm, vm.AvailableGenres, _maxAudioBytes, audioRequired: false);
        vm.UploadErrors.AddRange(validation.Errors);
        if (vm.CoverImage != null)
            await ValidateFileAsync(vm.CoverImage, nameof(vm.CoverImage), ImageExtensions, MaxImageBytes, "image");
        AddModelStateErrors(vm);
        if (vm.UploadErrors.Count > 0) return View(vm);

        var genreResult = await _trackMetadata.ReplaceGenresAsync(track, BuildGenreSelections(vm));
        if (!genreResult.Ok)
        {
            vm.UploadErrors.Add(genreResult.Message!);
            return View(vm);
        }

        var oldAudioFilePath = track.AudioFilePath;
        var oldCoverImagePath = track.CoverImagePath;
        var savedFiles = new List<(string FileName, string Folder)>();
        var ownerId = _userManager.GetUserId(User)!;
        var visibility = artistStatus == ArtistStatus.Pending ? TrackVisibility.Draft : vm.Visibility;
        var now = DateTime.UtcNow;
        await using var transaction = await _context.Database.BeginTransactionAsync();
        try
        {
            track.Title = vm.Title;
            track.Description = vm.Description;
            track.FeaturedArtists = vm.FeaturedArtists;
            track.College = vm.College;
            track.Visibility = visibility;
            track.IsExplicit = vm.IsExplicit;
            track.RightsConfirmed = true;
            track.RightsConfirmedAt ??= now;
            track.FirstPublishedAt ??= visibility == TrackVisibility.Public ? now : null;
            SetLegacyGenre(track, vm);

            if (vm.AudioFile != null)
            {
                track.AudioFilePath = await SaveFileAsync(vm.AudioFile, "audio");
                track.FileFormat = validation.FileFormat!;
                var originalFileName = Path.GetFileName(vm.AudioFile.FileName);
                track.OriginalFileName = originalFileName[..Math.Min(originalFileName.Length, 255)];
                track.DurationSeconds = validation.DurationSeconds ?? 180;
                savedFiles.Add((track.AudioFilePath, "audio"));
            }

            if (vm.CoverImage != null)
            {
                track.CoverImagePath = await SaveFileAsync(vm.CoverImage, "covers");
                savedFiles.Add((track.CoverImagePath, "covers"));
            }

            await SetReleaseAsync(track, vm, ownerId);
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
        }
        catch (Exception operationException)
        {
            CleanupFilesAfterFailure(savedFiles, operationException);
            throw;
        }

        if (vm.AudioFile != null) DeleteFile(oldAudioFilePath, "audio");
        if (vm.CoverImage != null) DeleteFile(oldCoverImagePath, "covers");

        TempData["UploadSuccess"] = SuccessMessage(track);
        return track.Visibility == TrackVisibility.Public
            ? RedirectToAction(nameof(Details), new { id = track.Id })
            : RedirectToAction(nameof(Edit), new { id = track.Id });
    }

    // DELETE
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();

        var track = await _context.Tracks
            .Include(t => t.Uploader)
            .FirstOrDefaultAsync(t => t.Id == id);

        if (track == null) return NotFound();
        if (!IsOwner(track)) return Forbid();

        return View(track);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var track = await _context.Tracks.FindAsync(id);
        if (track == null) return RedirectToAction(nameof(Index));
        if (!IsOwner(track)) return Forbid();

        var audioPath = track.AudioFilePath;
        var coverPath = track.CoverImagePath;

        await using (var transaction = await _context.Database.BeginTransactionAsync())
        {
            await _dedications.HideForTrackAsync(id);
            _context.Tracks.Remove(track);
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
        }

        DeleteFile(audioPath, "audio");
        DeleteFile(coverPath, "covers");

        TempData["Success"] = "Track deleted.";
        return RedirectToAction(nameof(Index));
    }

    // Helpers
    private static bool IsUniqueConstraintViolation(DbUpdateException exception)
    {
        for (Exception? cause = exception; cause != null; cause = cause.InnerException)
        {
            if (cause is SqlException sqlException && sqlException.Number is 2601 or 2627)
                return true;
        }

        return false;
    }

    private bool IsOwner(Track track) => track.UploaderId == _userManager.GetUserId(User);

    private async Task<ArtistStatus?> GetCurrentArtistStatusAsync()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null || !await _userManager.IsInRoleAsync(user, RoleNames.Artist)) return null;
        return await _artistAccounts.GetStatusAsync(user.Id);
    }

    private void SetCreateNotice(ArtistStatus? status)
    {
        if (status == ArtistStatus.Pending)
            ViewData["DraftOnly"] = true;
    }

    private async Task PrepareUploadFormAsync(TrackFormViewModel vm, ArtistStatus? status)
    {
        vm.AvailableGenres = await _context.Genres.AsNoTracking()
            .OrderBy(genre => genre.Id)
            .Select(genre => new TrackGenreOptionViewModel { Id = genre.Id, Name = genre.Name })
            .ToListAsync();
        ViewData["CollegeChoices"] = Colleges.Choices;
        ViewData["ReleaseTypes"] = Enum.GetValues<ReleaseType>();
        SetCreateNotice(status);
        if (status == ArtistStatus.Pending)
            vm.Visibility = TrackVisibility.Draft;
    }

    private static void NormalizeUploadInput(TrackFormViewModel vm)
    {
        vm.Title = vm.Title?.Trim() ?? string.Empty;
        vm.FeaturedArtists = string.IsNullOrWhiteSpace(vm.FeaturedArtists) ? null : vm.FeaturedArtists.Trim();
        vm.ReleaseTitle = string.IsNullOrWhiteSpace(vm.ReleaseTitle) ? null : vm.ReleaseTitle.Trim();
        vm.CustomReleaseType = string.IsNullOrWhiteSpace(vm.CustomReleaseType) ? null : vm.CustomReleaseType.Trim();
        vm.CustomGenreName = string.IsNullOrWhiteSpace(vm.CustomGenreName) ? null : vm.CustomGenreName.Trim();
        vm.Description = string.IsNullOrWhiteSpace(vm.Description) ? null : vm.Description.Trim();
    }

    private void AddModelStateErrors(TrackFormViewModel vm)
    {
        foreach (var error in ModelState.Values.SelectMany(value => value.Errors)
                     .Select(error => error.ErrorMessage)
                     .Where(message => !string.IsNullOrWhiteSpace(message)))
        {
            if (!vm.UploadErrors.Contains(error, StringComparer.Ordinal))
                vm.UploadErrors.Add(error);
        }
    }

    private static IReadOnlyCollection<TrackGenreSelection> BuildGenreSelections(TrackFormViewModel vm)
    {
        var otherGenreId = vm.AvailableGenres
            .FirstOrDefault(genre => genre.Name.Equals("Other", StringComparison.OrdinalIgnoreCase))?.Id;
        return vm.GenreIds.Select(id => new TrackGenreSelection(
            id,
            id == otherGenreId ? vm.CustomGenreName : null)).ToArray();
    }

    private static void SetLegacyGenre(Track track, TrackFormViewModel vm)
    {
        var firstGenreId = vm.GenreIds.FirstOrDefault();
        var firstGenre = vm.AvailableGenres.FirstOrDefault(genre => genre.Id == firstGenreId);
        track.Genre = firstGenre == null
            ? null
            : firstGenre.Name.Equals("Other", StringComparison.OrdinalIgnoreCase)
                ? vm.CustomGenreName ?? firstGenre.Name
                : firstGenre.Name;
    }

    private async Task SetReleaseAsync(Track track, TrackFormViewModel vm, string ownerId)
    {
        if (string.IsNullOrWhiteSpace(vm.ReleaseTitle))
        {
            track.Release = null;
            track.ReleaseId = null;
            return;
        }

        var release = await _context.Releases
            .FirstOrDefaultAsync(item => item.OwnerId == ownerId && item.Title == vm.ReleaseTitle);
        if (release == null)
        {
            release = new Release { OwnerId = ownerId, Title = vm.ReleaseTitle };
            _context.Releases.Add(release);
        }

        release.ReleaseType = vm.ReleaseType;
        release.CustomTypeName = vm.ReleaseType == ReleaseType.Others ? vm.CustomReleaseType : null;
        track.Release = release;
    }

    private async Task<Track?> LoadTrackForEditingAsync(int id) => await _context.Tracks
        .Include(track => track.TrackGenres)
            .ThenInclude(link => link.Genre)
        .Include(track => track.Release)
        .FirstOrDefaultAsync(track => track.Id == id);

    private static TrackFormViewModel CreateUploadViewModel(Track track) => new()
    {
        Id = track.Id,
        Title = track.Title,
        Genre = track.Genre,
        Description = track.Description,
        FeaturedArtists = track.FeaturedArtists,
        ReleaseTitle = track.Release?.Title,
        ReleaseType = track.Release?.ReleaseType ?? ReleaseType.Single,
        CustomReleaseType = track.Release?.CustomTypeName,
        College = track.College,
        Visibility = track.Visibility,
        IsExplicit = track.IsExplicit,
        RightsConfirmed = track.RightsConfirmed,
        GenreIds = track.TrackGenres.Select(link => link.GenreId).ToList(),
        CustomGenreName = track.TrackGenres
            .FirstOrDefault(link => link.Genre.Name.Equals("Other", StringComparison.OrdinalIgnoreCase))?.CustomName,
        ExistingAudioPath = track.AudioFilePath,
        ExistingCoverPath = track.CoverImagePath,
        ExistingDurationSeconds = track.DurationSeconds,
        ExistingFileFormat = track.FileFormat
    };

    private static string SuccessMessage(Track track) => track.Visibility == TrackVisibility.Public
        ? $"“{track.Title}” is live. It now shows in Browse and Search."
        : $"“{track.Title}” was saved but is not listed publicly.";

    private async Task ValidateFileAsync(IFormFile file, string field, string[] allowed, long maxBytes, string kind)
    {
        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();

        if (!allowed.Contains(ext))
        {
            ModelState.AddModelError(field, $"Allowed {kind} types: {string.Join(", ", allowed)}");
            return;
        }
        if (file.Length == 0)
        {
            ModelState.AddModelError(field, "The file is empty.");
            return;
        }
        if (file.Length > maxBytes)
        {
            ModelState.AddModelError(field, $"The {kind} file must be {maxBytes / (1024 * 1024)} MB or smaller.");
            return;
        }

        var header = new byte[12];
        int read;
        await using (var stream = file.OpenReadStream())
        {
            read = await stream.ReadAtLeastAsync(header, header.Length, throwOnEndOfStream: false);
        }

        if (!HasValidSignature(ext, header, read))
            ModelState.AddModelError(field, $"This file does not look like a real {kind} file.");
    }

    private static bool HasValidSignature(string ext, byte[] h, int len)
    {
        if (len < 4) return false;

        bool Ascii(int offset, string text) =>
            len >= offset + text.Length &&
            text.Select((c, i) => h[offset + i] == (byte)c).All(x => x);

        return ext switch
        {
            ".mp3" => (len >= 10 && Ascii(0, "ID3")) || (h[0] == 0xFF && (h[1] & 0xE0) == 0xE0),
            ".wav" => Ascii(0, "RIFF") && Ascii(8, "WAVE"),
            ".ogg" => Ascii(0, "OggS"),
            ".m4a" => Ascii(4, "ftyp"),
            ".jpg" or ".jpeg" => h[0] == 0xFF && h[1] == 0xD8 && h[2] == 0xFF,
            ".png" => h[0] == 0x89 && h[1] == 0x50 && h[2] == 0x4E && h[3] == 0x47 &&
                      h[4] == 0x0D && h[5] == 0x0A && h[6] == 0x1A && h[7] == 0x0A,
            ".webp" => Ascii(0, "RIFF") && Ascii(8, "WEBP"),
            _ => false
        };
    }

    // Files are saved OUTSIDE wwwroot, so they can't be opened by URL directly.
    // They are only served by MediaController, which requires login.
    private async Task<string> SaveFileAsync(IFormFile file, string folder)
    {
        var folderPath = Path.Combine(_env.ContentRootPath, "PrivateUploads", folder);
        Directory.CreateDirectory(folderPath);

        var fileName = $"{Guid.NewGuid():N}{Path.GetExtension(file.FileName).ToLowerInvariant()}";
        var fullPath = Path.Combine(folderPath, fileName);
        var fileCreated = false;

        try
        {
            await using (var stream = new FileStream(fullPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                fileCreated = true;
                await file.CopyToAsync(stream);
            }

            return fileName;
        }
        catch (Exception operationException)
        {
            if (fileCreated)
                CleanupFilesAfterFailure(new List<(string FileName, string Folder)> { (fileName, folder) }, operationException);
            throw;
        }
    }

    private void CleanupFilesAfterFailure(IEnumerable<(string FileName, string Folder)> files, Exception operationException)
    {
        var cleanupErrors = new List<Exception>();
        foreach (var (fileName, folder) in files)
        {
            try
            {
                DeleteFile(fileName, folder);
            }
            catch (Exception cleanupException)
            {
                cleanupErrors.Add(cleanupException);
            }
        }

        if (cleanupErrors.Count > 0)
            throw new AggregateException("The upload operation failed and cleanup of new media was incomplete.",
                new[] { operationException }.Concat(cleanupErrors));
    }

    private void DeleteFile(string? fileName, string folder)
    {
        if (string.IsNullOrWhiteSpace(fileName)) return;

        var safeName = Path.GetFileName(fileName);
        if (string.IsNullOrWhiteSpace(safeName)) return;

        var fullPath = Path.Combine(_env.ContentRootPath, "PrivateUploads", folder, safeName);

        try
        {
            System.IO.File.Delete(fullPath);
        }
        catch (IOException ex)
        {
            _logger.LogWarning(ex, "Could not delete a track media file.");
        }
        catch (UnauthorizedAccessException ex)
        {
            _logger.LogWarning(ex, "Permission denied while deleting a track media file.");
        }
    }
}