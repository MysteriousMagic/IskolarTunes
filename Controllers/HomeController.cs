using IskolarTunes.Data;
using IskolarTunes.Models;
using IskolarTunes.Services;
using IskolarTunes.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;
using System.Security.Claims;

namespace IskolarTunes.Controllers
{
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserSettingsService _settings;

        public HomeController(ApplicationDbContext context, UserSettingsService settings)
        {
            _context = context;
            _settings = settings;
        }

        public async Task<IActionResult> Index(string? college, string? genre)
        {
            var vm = new HomeViewModel();

            // Guests only see the hero; track data stays behind login.
            if (User.Identity?.IsAuthenticated != true) return View(vm);

            if (college != null && !Colleges.Filters.Contains(college)) college = null;
            genre = string.IsNullOrWhiteSpace(genre) ? null : genre.Trim();
            if (genre != null && genre.Length > 100) genre = null;
            vm.College = college;
            vm.Genre = genre;

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var since = DateTime.UtcNow.AddDays(-7);
            var all = _context.Tracks.AsNoTracking().PublicTracks();

            vm.Latest = await Project(all.OrderByDescending(t => t.UploadedAt).Take(10), userId, since)
                .ToListAsync();

            if (vm.Filtered)
            {
                var shelf = all;
                if (college != null) shelf = shelf.Where(t => t.College == college);
                if (genre != null) shelf = shelf.Where(t => t.Genre == genre);

                vm.Shelf = await Project(shelf.OrderByDescending(t => t.UploadedAt).Take(10), userId, since)
                    .ToListAsync();
            }
            else
            {
                vm.Shelf = vm.Latest;
            }

            var prefs = await _settings.GetAllAsync(userId!);
            var weeklyPlays = _context.TrackPlays.AsNoTracking()
                .Where(play => play.PlayedAt >= since)
                .GroupBy(play => play.TrackId)
                .Select(group => new { TrackId = group.Key, Count = group.Count() });
            var likeCounts = await _context.TrackLikes.AsNoTracking()
                .GroupBy(like => like.TrackId)
                .Select(group => new { TrackId = group.Key, Count = group.Count() })
                .ToDictionaryAsync(group => group.TrackId, group => group.Count);

            var ranked = await (
                from track in all
                join plays in weeklyPlays on track.Id equals plays.TrackId
                select new HomeTrackViewModel
                {
                    Id = track.Id,
                    Title = track.Title,
                    ArtistId = track.UploaderId,
                    ArtistName = track.Uploader!.ArtistProfile!.StageName,
                    College = track.College,
                    Genre = track.Genre,
                    HasCover = track.CoverImagePath != null,
                    WeeklyPlays = plays.Count,
                    LikedByMe = track.Likes.Any(like => like.UserId == userId)
                })
                .ToListAsync();

            foreach (var track in ranked)
            {
                track.LikeCount = likeCounts.GetValueOrDefault(track.Id);
            }

            ranked = ranked
                .OrderByDescending(track => track.WeeklyPlays)
                .ThenByDescending(track => track.LikeCount)
                .ToList();

            if (prefs["fair"] == "1")
            {
                // Fair Rotation: each artist appears once, and the order rotates every day.
                var day = DateTime.UtcNow.ToString("yyyyMMdd");
                vm.Trending = ranked
                    .GroupBy(x => x.ArtistId)
                    .Select(g => g.First())
                    .OrderBy(x => StableHash(x.ArtistId + day))
                    .Take(5)
                    .ToList();
            }
            else
            {
                vm.Trending = ranked.Take(5).ToList();
            }

            vm.Genres = await all
                .Where(t => t.Genre != null && t.Genre != "")
                .GroupBy(t => t.Genre!)
                .Select(g => new HomeGenreViewModel { Name = g.Key, Count = g.Count() })
                .OrderByDescending(g => g.Count)
                .ThenBy(g => g.Name)
                .Take(8)
                .ToListAsync();

            return View(vm);
        }

        private static uint StableHash(string s)
        {
            uint h = 2166136261;
            foreach (var c in s)
            {
                h ^= c;
                h *= 16777619;
            }
            return h;
        }

        private static IQueryable<HomeTrackViewModel> Project(IQueryable<Track> query, string? userId, DateTime since) =>
            query.Select(t => new HomeTrackViewModel
            {
                Id = t.Id,
                Title = t.Title,
                ArtistId = t.UploaderId,
                ArtistName = t.Uploader!.ArtistProfile!.StageName,
                College = t.College,
                Genre = t.Genre,
                HasCover = t.CoverImagePath != null,
                WeeklyPlays = t.Plays.Count(p => p.PlayedAt >= since),
                LikeCount = t.Likes.Count(),
                LikedByMe = t.Likes.Any(l => l.UserId == userId)
            });

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }

        [Route("Home/Status/{code:int}")]
        public IActionResult Status(int code)
        {
            ViewData["Code"] = code;
            return View();
        }
    }
}