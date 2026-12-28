using Nikse.SubtitleEdit.Core.Common;
using Nikse.SubtitleEdit.Core.Forms.FixCommonErrors;
using System;

namespace LibSETests.Forms.FixCommonErrors;

public class DoubleDashTagsTest
{
    private static string Run(Nikse.SubtitleEdit.Core.Interfaces.IFixCommonError fixer, string text)
    {
        var subtitle = new Subtitle();
        subtitle.Paragraphs.Add(new Paragraph(text.Replace("\n", Environment.NewLine), 0, 2000));
        fixer.Fix(subtitle, new EmptyFixCallback());
        return subtitle.Paragraphs[0].Text.Replace(Environment.NewLine, "\n");
    }

    [Theory]
    [InlineData("<i>--the last few hours.</i>")]
    [InlineData("<i>---the last few hours.</i>")]
    [InlineData("{\\an8}<i>--the last few hours.</i>")]
    [InlineData("<i>--the last few\nhours.</i>")]
    [InlineData("<i>--the last few hours.</i>\n<i>--on Friday.</i>")]
    [InlineData("<i>--the last few hours.</i>\nOn Friday.")]
    [InlineData("On Friday.\n<i>--the last few hours.</i>")]
    [InlineData("--<i>the last few hours.</i>")]
    [InlineData("<i>--♪ the last few hours ♪</i>")]
    public void InvalidItalicTags_KeepsLeadingDoubleDash(string text)
    {
        Assert.Equal(text, Run(new FixInvalidItalicTags(), text));
    }

    [Theory]
    [InlineData("--the last.", "...the last.")]
    [InlineData("{\\an8}--the last.", "{\\an8}...the last.")]
    [InlineData("{\\an8}<i>--the last.</i>", "{\\an8}<i>...the last.</i>")]
    [InlineData("{\\an8}--the last\nfew hours.", "{\\an8}...the last\nfew hours.")]
    public void DoubleDash_NoSpaceAfterLeadingEllipsis(string text, string expected)
    {
        Assert.Equal(expected, Run(new FixDoubleDash(), text));
    }
}
