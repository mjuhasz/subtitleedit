using Nikse.SubtitleEdit.Core.Common;
using Nikse.SubtitleEdit.Core.Enums;
using Nikse.SubtitleEdit.Core.Forms.FixCommonErrors;

namespace LibSETests.Forms.FixCommonErrors;

public class FixDialogsOnOneLineTest
{
    private static string Fix(string input)
    {
        var subtitle = new Subtitle();
        subtitle.Paragraphs.Add(new Paragraph(input, 0, 2000));
        subtitle.Renumber();
        new FixDialogsOnOneLine().Fix(subtitle, new EmptyFixCallback());
        return subtitle.Paragraphs[0].Text;
    }

    // Issue #11521: a single line holding two dialog parts must split AND get the
    // dash spacing of the configured dialog style in one run.
    [Fact]
    public void SplitsAndAddsDashSpaces_WhenBothLinesWithSpace()
    {
        var old = Configuration.Settings.General.DialogStyle;
        Configuration.Settings.General.DialogStyle = DialogType.DashBothLinesWithSpace;
        try
        {
            var result = Fix("-David Smith? -David Bowie, numbnuts.");
            Assert.Equal("- David Smith?" + Environment.NewLine + "- David Bowie, numbnuts.", result);
        }
        finally
        {
            Configuration.Settings.General.DialogStyle = old;
        }
    }

    [Fact]
    public void SplitsWithoutDashSpaces_WhenBothLinesWithoutSpace()
    {
        var old = Configuration.Settings.General.DialogStyle;
        Configuration.Settings.General.DialogStyle = DialogType.DashBothLinesWithoutSpace;
        try
        {
            var result = Fix("-David Smith? -David Bowie, numbnuts.");
            Assert.Equal("-David Smith?" + Environment.NewLine + "-David Bowie, numbnuts.", result);
        }
        finally
        {
            Configuration.Settings.General.DialogStyle = old;
        }
    }

    [Theory]
    [InlineData("- <i>Ó, szivi, annyira szeretlek.</i>\n- Uramisten! - Ez Garret?", "- <i>Ó, szivi, annyira szeretlek.</i>\n- Uramisten!\n- Ez Garret?")]
    [InlineData("{\\an8}- Mióta vagy Thétás?\n- Kérsz? - Nem, kösz.", "{\\an8}- Mióta vagy Thétás?\n- Kérsz?\n- Nem, kösz.")]
    [InlineData("- Ha nem randidrog volt, akkor mi?\n- B12-vitamin.", "- Ha nem randidrog volt, akkor mi?\n- B12-vitamin.")]
    [InlineData("- <i>I should have gone there…</i>\n- What? - …earlier.", "- <i>I should have gone there…</i>\n- What?\n- …earlier.")]
    [InlineData("- What? - ...earlier.", "- What?\n- ...earlier.")]
    [InlineData("- Nem!\n- Nem ő ölte meg Mickey-t.", "- Nem!\n- Nem ő ölte meg Mickey-t.")]
    public void SplitsDashLineInsideMultiLineDialog(string input, string expected)
    {
        var result = Fix(input.Replace("\n", Environment.NewLine));
        Assert.Equal(expected.Replace("\n", Environment.NewLine), result);
    }
}
