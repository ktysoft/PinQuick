using PinQuick.Core.Security;

namespace PinQuick.Tests;

public sealed class PathValidationTests
{
    [Theory]
    [InlineData("https://github.com", true)]
    [InlineData("http://example.com", true)]
    [InlineData("ftp://example.com", false)]
    [InlineData("github.com", false)]
    [InlineData("not a url", false)]
    public void IsValidUrl_ValidatesTargets(string target, bool expected)
    {
        Assert.Equal(expected, PathValidation.IsValidUrl(target));
    }

    [Theory]
    [InlineData("ms-settings:network", true)]
    [InlineData("ms-settings:display", true)]
    [InlineData("https://example.com", false)]
    [InlineData("not-a-uri", false)]
    public void IsValidWindowsUri_ValidatesTargets(string target, bool expected)
    {
        Assert.Equal(expected, PathValidation.IsValidWindowsUri(target));
    }

    [Fact]
    public void ResolveEnvironmentVariables_ExpandsKnownVariables()
    {
        var resolved = PathValidation.ResolveEnvironmentVariables("%USERPROFILE%\\Documents");

        Assert.DoesNotContain("%USERPROFILE%", resolved);
        Assert.EndsWith("\\Documents", resolved);
        Assert.Contains(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), resolved);
    }
}