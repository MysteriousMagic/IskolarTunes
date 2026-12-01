using IskolarTunes.Services;
using IskolarTunes.ViewModels;

namespace IskolarTunes.Tests;

public sealed class TrackUploadServiceTests
{
    [Fact]
    public void Validate_RequiresReleaseTitle()
    {
        var input = new TrackFormViewModel
        {
            Title = "Test track",
            GenreIds = [1],
            RightsConfirmed = true
        };
        var genres = new[] { new TrackGenreOptionViewModel { Id = 1, Name = "Pop" } };

        var result = new TrackUploadService().Validate(input, genres, 30 * 1024 * 1024, audioRequired: false);

        Assert.Contains("Add a release or album title.", result.Errors);
    }

    [Fact]
    public void Validate_AcceptsProvidedReleaseTitle()
    {
        var input = new TrackFormViewModel
        {
            Title = "Test track",
            ReleaseTitle = "First release",
            GenreIds = [1],
            RightsConfirmed = true
        };
        var genres = new[] { new TrackGenreOptionViewModel { Id = 1, Name = "Pop" } };

        var result = new TrackUploadService().Validate(input, genres, 30 * 1024 * 1024, audioRequired: false);

        Assert.DoesNotContain("Add a release or album title.", result.Errors);
    }
}
