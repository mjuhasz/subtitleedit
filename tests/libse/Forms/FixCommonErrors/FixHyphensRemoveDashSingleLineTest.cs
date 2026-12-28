using Nikse.SubtitleEdit.Core.Common;
using Nikse.SubtitleEdit.Core.Forms.FixCommonErrors;
using Nikse.SubtitleEdit.Core.Interfaces;
using Nikse.SubtitleEdit.Core.SubtitleFormats;
using System.Collections.Generic;
using System.Text;

namespace LibSETests.Forms.FixCommonErrors;

public class FixHyphensRemoveDashSingleLineTest
{
    private sealed class FakeCallbacks : IFixCallbacks
    {
        public string Language { get; set; } = "en";
        public SubtitleFormat Format => new SubRip();
        public Encoding Encoding => Encoding.UTF8;
        public bool AllowFix(Paragraph p, string action) => true;
        public void AddFixToListView(Paragraph p, string action, string before, string after) { }
        public void AddFixToListView(Paragraph p, string action, string before, string after, bool isChecked) { }
        public void LogStatus(string sender, string message) { }
        public void LogStatus(string sender, string message, bool isImportant) { }
        public void UpdateFixStatus(int count, string description) { }
        public bool IsName(string candidate) => false;
        public HashSet<string> GetAbbreviations() => new HashSet<string>();
        public void AddToTotalErrors(int count) { }
        public void AddToDeleteIndices(int index) { }
    }

    private static string Run(string text, string previousText = "That's all right, I got it.")
    {
        var subtitle = new Subtitle();
        subtitle.Paragraphs.Add(new Paragraph { Text = previousText });
        subtitle.Paragraphs.Add(new Paragraph { Text = text });
        new FixHyphensRemoveDashSingleLine().Fix(subtitle, new FakeCallbacks());
        return subtitle.Paragraphs[1].Text;
    }

    [Theory]
    [InlineData("--the last few hours on Friday.")]
    [InlineData("---the last few hours on Friday.")]
    [InlineData("‐‐the last few hours on Friday.")]
    [InlineData("<i>--the last few hours on Friday.</i>")]
    [InlineData("{\\an8}--the last few hours on Friday.")]
    public void LeadingDoubleDash_IsKept(string text)
    {
        Assert.Equal(text, Run(text));
    }

    [Fact]
    public void DoubleDashOnSecondLine_IsKept()
    {
        var text = "so I said" + Environment.NewLine + "--no.";
        Assert.Equal(text, Run(text));
    }

    [Fact]
    public void InterruptedDialogAcrossCues_IsKept()
    {
        var first = "So all you gotta do is avoid him--" + Environment.NewLine + "That's all right, I got it.";
        Assert.Equal("--the last few hours on Friday.", Run("--the last few hours on Friday.", first));
    }

    [Theory]
    [InlineData("-The last few hours.", "The last few hours.")]
    [InlineData("- I can't--", "I can't--")]
    public void SingleDialogDash_IsRemoved(string text, string expected)
    {
        Assert.Equal(expected, Run(text));
    }
}
