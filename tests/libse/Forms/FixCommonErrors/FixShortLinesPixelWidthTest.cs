using Nikse.SubtitleEdit.Core.Common;
using Nikse.SubtitleEdit.Core.Forms.FixCommonErrors;

namespace LibSETests.Forms.FixCommonErrors;

public class FixShortLinesPixelWidthTest
{
    // Every character is 1 pixel wide, so any two short lines fit on one line.
    private static string Fix(string input)
    {
        var text = input.Replace("\r\n", Environment.NewLine);
        var subtitle = new Subtitle();
        subtitle.Paragraphs.Add(new Paragraph(text, 0, 2000));
        subtitle.Renumber();
        new FixShortLinesPixelWidth(s => s.Length).Fix(subtitle, new EmptyFixCallback());
        return subtitle.Paragraphs[0].Text;
    }

    [Theory]
    [InlineData("♪ Go go\r\nGo now ♪")]
    [InlineData("♫ Go go\r\nGo now ♫")]
    public void SongLines_AreNotMerged(string input)
    {
        var text = input.Replace("\r\n", Environment.NewLine);
        Assert.Equal(text, Fix(text));
    }

    [Theory]
    [InlineData("- Go go\r\n- Go now")]
    [InlineData("-And for a roof\r\n-The sky")]
    [InlineData("<i>- And for a roof</i>\r\n<i>- The sky</i>")]
    [InlineData("- Hello.\r\n- Hi.")]
    public void TwoDialogLines_AreNotMerged(string input)
    {
        var text = input.Replace("\r\n", Environment.NewLine);
        Assert.Equal(text, Fix(text));
    }

    [Fact]
    public void ShortNonSongLines_AreMerged()
    {
        Assert.Equal("Hello there.", Fix("Hello\r\nthere."));
    }
}
