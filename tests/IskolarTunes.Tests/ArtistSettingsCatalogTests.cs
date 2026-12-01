using IskolarTunes.Data;
using IskolarTunes.Services;

namespace IskolarTunes.Tests;

public sealed class ArtistSettingsCatalogTests
{
    [Theory]
    [InlineData("allowfollows", "1")]
    [InlineData("allowded", "1")]
    [InlineData("pubplays", "1")]
    [InlineData("expnew", "0")]
    public void ArtistPreferences_AreLiveAndUseTheSpecifiedDefaults(string key, string defaultValue)
    {
        var setting = SettingsCatalog.Find(key);

        Assert.NotNull(setting);
        Assert.Equal(SettingStatus.Live, setting.Status);
        Assert.Equal(defaultValue, setting.Default);
    }

    [Fact]
    public void DefaultGenre_MapsEveryChoiceToAValidStoredIndex()
    {
        var genre = SettingsCatalog.Find("dgen");

        Assert.NotNull(genre);
        Assert.Equal(SettingKind.Choice, genre.Kind);
        Assert.Equal("0", genre.Default);
        Assert.True(SettingsCatalog.IsValid(genre, genre.Default));
        Assert.All(genre.Options, option => Assert.Contains(option, GenreCatalog.Names));
        Assert.False(SettingsCatalog.IsValid(genre, genre.Options.Length.ToString()));
    }
}
