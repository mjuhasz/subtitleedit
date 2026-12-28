using Nikse.SubtitleEdit.Core.Common;
using Nikse.SubtitleEdit.Core.Enums;
using Nikse.SubtitleEdit.Core.Forms;
using Nikse.SubtitleEdit.Core.Forms.FixCommonErrors;
using Nikse.SubtitleEdit.Core.Interfaces;
using System;

namespace LibSETests.Forms.FixCommonErrors;

public class DoubleDashReviewTest
{
    private static string Lines(string s) => s.Replace("\n", Environment.NewLine);

    private static string Run(IFixCommonError fixer, string text)
    {
        var subtitle = new Subtitle();
        subtitle.Paragraphs.Add(new Paragraph(Lines(text), 0, 2000));
        fixer.Fix(subtitle, new EmptyFixCallback());
        return subtitle.Paragraphs[0].Text.Replace(Environment.NewLine, "\n");
    }

    [Theory]
    [InlineData("--Wait.\nNo.")]
    [InlineData("So I told him.\n--the last few hours.")]
    [InlineData("--No, wait.\nI said no.")]
    public void DialogSplitMerge_AddsNoDashNextToADoubleDash(string text)
    {
        foreach (var style in Enum.GetValues<DialogType>())
        {
            var helper = new DialogSplitMerge { DialogStyle = style, TwoLetterLanguageCode = "en" };
            Assert.Equal(Lines(text), helper.FixDashesAndSpaces(Lines(text)));
            Assert.Equal(Lines(text), helper.FixDashesAndSpaces(Lines(text), new Paragraph(Lines(text), 0, 2000), null));
            Assert.Equal(Lines(text), helper.AddSpaces(Lines(text)));
        }
    }

    [Theory]
    [InlineData("--the last?\n-Yes.", "--the last?\n- Yes.")]
    [InlineData("{\\an8}--Wait.\n-No.", "{\\an8}--Wait.\n- No.")]
    [InlineData("<i>--Wait.</i>\n-No.", "<i>--Wait.</i>\n- No.")]
    public void DialogSplitMerge_RespacesOnlyTheOtherLine(string text, string expected)
    {
        var helper = new DialogSplitMerge { DialogStyle = DialogType.DashBothLinesWithSpace, TwoLetterLanguageCode = "en" };
        Assert.Equal(Lines(expected), helper.FixSpaces(Lines(text)));
        Assert.Equal(Lines(expected), helper.AddSpaces(Lines(text)));
        Assert.Equal(Lines(text), helper.RemoveSpaces(Lines(text)));
    }

    [Fact]
    public void DialogsOnOneLine_DoesNotSplitTheDoubleDash()
    {
        Assert.StartsWith("--and I said no.\n", Run(new FixDialogsOnOneLine(), "--and I said no. -Really?"));
    }

    [Theory]
    [InlineData("- --the last few hours.", "--the last few hours.")]
    [InlineData("-The last few hours.", "The last few hours.")]
    public void SingleLine_RemovesOnlyTheDialogDash(string text, string expected)
    {
        Assert.Equal(expected, Run(new FixHyphensRemoveDashSingleLine(), text));
    }

    [Fact]
    public void StartDash_IsRemovedBeforeAMinusSign()
    {
        Assert.Equal("\u22125 degrees.", Run(new RemoveDialogFirstLineInNonDialogs(), "-\u22125 degrees."));
    }

    [Theory]
    [InlineData("<i>-</i>-the last.")]
    [InlineData("<i>-san</i> is an honorific.")]
    [InlineData("Use the suffix\n<i>-san</i> with him.")]
    public void ItalicRepair_LeavesText(string text)
    {
        Assert.Equal(Lines(text), HtmlUtil.FixInvalidItalicTags(Lines(text)));
    }

    [Theory]
    [InlineData("<i>- Wait here.</i>\n<i>- No.", "<i>- Wait here.\n- No.</i>")]
    [InlineData("<i>- Wait here</i>\n<i>and be quiet.", "<i>- Wait here\nand be quiet.</i>")]
    public void ItalicRepair_KeepsSecondLineItalic(string text, string expected)
    {
        Assert.Equal(Lines(expected), HtmlUtil.FixInvalidItalicTags(Lines(text)));
    }

    [Theory]
    [InlineData("-[sighs]-No, I can't.", "No, I can't.")]
    [InlineData("-[SIGHS] -No, I can't.", "No, I can't.")]
    [InlineData("-[sighs]- No, I can't.", "No, I can't.")]
    [InlineData("<i>-[sighs]-No.</i>", "<i>No.</i>")]
    [InlineData("I was going,\n-[man]-to say", "I was going,\nto say")]
    [InlineData("--No, [sighs] I can't.", "--No, I can't.")]
    public void RemoveTextForHI_DoesNotInventADoubleDash(string text, string expected)
    {
        var subtitle = new Subtitle();
        subtitle.Paragraphs.Add(new Paragraph(Lines(text), 0, 2000));
        var settings = new RemoveTextForHISettings(subtitle) { RemoveTextBetweenSquares = true };
        var result = new RemoveTextForHI(settings).RemoveTextFromHearImpaired(Lines(text), subtitle, 0, "en");
        Assert.Equal(Lines(expected), result);
    }

    [Theory]
    [InlineData("But... ...'cause I said.", "But... 'cause I said.")]
    [InlineData("He said... ...\"yes\".", "He said... \"yes\".")]
    [InlineData("Wait... ...¿qué?", "Wait... ¿qué?")]
    [InlineData("He said... ...<i>yes</i>.", "He said... <i>yes</i>.")]
    [InlineData("Really?… …No.", "Really?… No.")]
    [InlineData("He said \"wait… …\"", "He said \"wait…\"")]
    public void SpacedEllipses_KeepTheSpaceBetweenWords(string text, string expected)
    {
        Assert.Equal(expected, Run(new FixUnneededPeriods(), text));
    }
}
