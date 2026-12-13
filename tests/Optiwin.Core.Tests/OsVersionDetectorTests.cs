using Optiwin.Core.Detection;
using Optiwin.Core.Models;
using Xunit;

namespace Optiwin.Core.Tests;

public class OsVersionDetectorTests
{
    [Theory]
    [InlineData(19041, WindowsEdition.Windows10)]
    [InlineData(19045, WindowsEdition.Windows10)]
    [InlineData(22000, WindowsEdition.Windows11)]
    [InlineData(22631, WindowsEdition.Windows11)]
    [InlineData(26100, WindowsEdition.Windows11)]
    public void DetectFromBuild_RoutesCorrectEdition(int build, WindowsEdition expected)
    {
        var actual = OsVersionDetector.DetectFromBuild(build);
        Assert.Equal(expected, actual);
    }

    [Fact]
    public void DetectFromBuild_RespectsForceEditionOverride()
    {
        Assert.Equal(WindowsEdition.Windows11, OsVersionDetector.DetectFromBuild(19045, "win11"));
        Assert.Equal(WindowsEdition.Windows10, OsVersionDetector.DetectFromBuild(22631, "win10"));
    }

    [Fact]
    public void ParseForceEditionArg_ExtractsFlagValue()
    {
        var arg = OsVersionDetector.ParseForceEditionArg(["--other", "--force-edition=win11"]);
        Assert.Equal("win11", arg);
    }
}
