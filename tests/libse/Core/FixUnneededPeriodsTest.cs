using Nikse.SubtitleEdit.Core.Common;
using Nikse.SubtitleEdit.Core.Forms.FixCommonErrors;
using Nikse.SubtitleEdit.Core.Interfaces;
using Nikse.SubtitleEdit.Core.SubtitleFormats;
using System;
using System.Collections.Generic;
using System.Text;

namespace LibSETests.Core;

public class FixUnneededPeriodsTest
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

    private static string Run(string text, string lang = "en")
    {
        var subtitle = new Subtitle();
        subtitle.Paragraphs.Add(new Paragraph { Text = text });
        new FixUnneededPeriods().Fix(subtitle, new FakeCallbacks { Language = lang });
        return subtitle.Paragraphs[0].Text;
    }

    [Theory]
    [InlineData("Okay, but… …why didn't you, um…", "Okay, but… why didn't you, um…")]
    [InlineData("Okay, but... ...why didn't you, um...", "Okay, but... why didn't you, um...")]
    [InlineData("Okay, but… … …why?", "Okay, but… why?")]
    [InlineData("Okay, but… … why?", "Okay, but… why?")]
    [InlineData("… …why?", "…why?")]
    [InlineData("- … …why?", "- …why?")]
    [InlineData("<i>… …why?</i>", "<i>…why?</i>")]
    [InlineData("Okay, but… …", "Okay, but…")]
    public void SpacedEllipses_AreMerged(string input, string expected)
    {
        Assert.Equal(expected, Run(input));
    }

    [Fact]
    public void EllipsesOnSeparateLines_AreKept()
    {
        var text = "Okay, but…" + Environment.NewLine + "…why?";

        Assert.Equal(text, Run(text));
    }

    [Fact]
    public void Chinese_IsUntouched()
    {
        Assert.Equal("but… …why", Run("but… …why", "zh"));
    }
}
