using Optiwin.Core.Startup;
using Xunit;

namespace Optiwin.Core.Tests;

public class StartupHelperTests
{
    [Theory]
    [InlineData("\"C:\\Program Files\\Steam\\steam.exe\" -silent", @"C:\Program Files\Steam\steam.exe")]
    [InlineData(@"C:\Program Files\Discord\Update.exe --processStart Discord.exe", @"C:\Program Files\Discord\Update.exe")]
    [InlineData(@"C:\Windows\System32\rundll32.exe shell32.dll", @"C:\Windows\System32\rundll32.exe")]
    [InlineData("   ", "")]
    public void ExtractExecutablePath_ExtractsCleanExecutable(string command, string expected)
    {
        var actual = StartupPathResolver.ExtractExecutablePath(command);
        Assert.Equal(expected, actual);
    }

    [Fact]
    public void StartupApproved_EncodesAndDecodes12ByteBinaryCleanly()
    {
        Assert.True(StartupApprovedHelper.IsApprovedEnabled(null));

        var enabledBytes = StartupApprovedHelper.CreateApprovedBytes(true);
        Assert.Equal(12, enabledBytes.Length);
        Assert.Equal(0x02, enabledBytes[0]);
        Assert.True(StartupApprovedHelper.IsApprovedEnabled(enabledBytes));

        var disabledBytes = StartupApprovedHelper.CreateApprovedBytes(false, new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));
        Assert.Equal(12, disabledBytes.Length);
        Assert.Equal(0x03, disabledBytes[0]);
        Assert.False(StartupApprovedHelper.IsApprovedEnabled(disabledBytes));
    }
}
