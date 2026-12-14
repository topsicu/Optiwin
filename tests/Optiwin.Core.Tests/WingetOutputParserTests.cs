using Optiwin.Core.Software;
using Xunit;

namespace Optiwin.Core.Tests;

public class WingetOutputParserTests
{
    [Fact]
    public void ParseTable_ParsesUpgradeTableWithSpinnersAndSpaces()
    {
        const string sample =
            "   - \r   \\ \r   | \rName                               Id                             Version          Available        Source\r\n" +
            "-------------------------------------------------------------------------------------------------------------------\r\n" +
            "Discord                            Discord.Discord                1.0.9163         1.0.9166         winget\r\n" +
            "7-Zip 24.08 (x64)                  7zip.7zip                      24.08            24.09            winget\r\n" +
            "Microsoft Visual C++ 2015-2022     Microsoft.VCRedist.2015+.x64   < 14.40.33810.0  14.42.34433.0    winget\r\n" +
            "3 upgrades available.\r\n";

        var entries = WingetOutputParser.ParseTable(sample);

        Assert.Equal(3, entries.Count);
        Assert.Equal("Discord", entries[0].Name);
        Assert.Equal("Discord.Discord", entries[0].Id);
        Assert.Equal("1.0.9163", entries[0].Version);
        Assert.Equal("1.0.9166", entries[0].AvailableVersion);
        Assert.Equal("winget", entries[0].Source);

        Assert.Equal("7zip.7zip", entries[1].Id);
        Assert.Equal("< 14.40.33810.0", entries[2].Version);
        Assert.Equal("14.42.34433.0", entries[2].AvailableVersion);
    }

    [Fact]
    public void ParseTable_ParsesSearchAndListTablesWithoutAvailableColumn()
    {
        const string sample =
            "Name                Id                      Version   Source\r\n" +
            "------------------------------------------------------------\r\n" +
            "OBS Studio          OBSProject.OBSStudio    30.2.3    winget\r\n" +
            "Brave               Brave.Brave             1.73.91   winget\r\n";

        var entries = WingetOutputParser.ParseTable(sample);

        Assert.Equal(2, entries.Count);
        Assert.Equal("OBSProject.OBSStudio", entries[0].Id);
        Assert.Equal("30.2.3", entries[0].Version);
        Assert.Null(entries[0].AvailableVersion);
        Assert.Equal("winget", entries[0].Source);
    }

    [Fact]
    public void ParseTable_ParsesSearchTableWithMatchColumnAndTruncationFooter()
    {
        const string sample =
            "Name             Id               Version Match        Source\r\n" +
            "--------------------------------------------------------------\r\n" +
            "VLC              XPDM1ZW6815MQM   Unknown              msstore\r\n" +
            "VLC media player VideoLAN.VLC     3.0.24  Moniker: vlc winget\r\n" +
            "<additional entries truncated due to result limit>\r\n";

        var entries = WingetOutputParser.ParseTable(sample);

        Assert.Equal(2, entries.Count);
        Assert.Equal("VideoLAN.VLC", entries[1].Id);
        Assert.Equal("3.0.24", entries[1].Version);
        Assert.Equal("winget", entries[1].Source);
    }
}
