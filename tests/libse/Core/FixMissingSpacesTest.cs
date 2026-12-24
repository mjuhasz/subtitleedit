using Nikse.SubtitleEdit.Core.Common;
using Nikse.SubtitleEdit.Core.Forms.FixCommonErrors;
using Nikse.SubtitleEdit.Core.Interfaces;
using Nikse.SubtitleEdit.Core.SubtitleFormats;
using System;
using System.Collections.Generic;
using System.Text;

namespace LibSETests.Core;

public class FixMissingSpacesTest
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

    private static string Fix(string text, string lang = "en")
    {
        var subtitle = new Subtitle();
        subtitle.Paragraphs.Add(new Paragraph { Text = text });
        var fixer = new FixMissingSpaces();
        fixer.Fix(subtitle, new FakeCallbacks { Language = lang });
        return subtitle.Paragraphs[0].Text;
    }

    // Closing single quote / guillemet directly after a comma needs no space
    [Theory]
    [InlineData("'No,' Elmer says. 'That's not it.'")]
    [InlineData("\u2019No,\u2019 Elmer says.")]
    [InlineData("\u00BBNein,\u00AB sagte er.")]
    public void Comma_ClosingQuote_NoSpaceInserted(string text)
    {
        Assert.Equal(text, Fix(text));
    }

    // A quote before a word opens a quotation or marks an elision: the comma still needs its space
    [Theory]
    [InlineData("Yeah,'cause I said so.", "Yeah, 'cause I said so.")]
    [InlineData("Yeah,\u2019cause I said so.", "Yeah, \u2019cause I said so.")]
    [InlineData("Il dit,\u00ABBonjour\u00BB.", "Il dit, \u00ABBonjour\u00BB.")]
    [InlineData("Il dit,\u00AB Bonjour \u00BB.", "Il dit, \u00AB Bonjour \u00BB.")]
    [InlineData("Er sagte,\u00BBNein\u00AB.", "Er sagte, \u00BBNein\u00AB.")]
    public void Comma_OpeningQuote_SpaceInserted(string text, string expected)
    {
        Assert.Equal(expected, Fix(text));
    }

    [Fact]
    public void Comma_MissingSpace_StillFixed()
    {
        Assert.Equal("Well, that's it", Fix("Well,that's it"));
    }

    // Cluster 4: No space inserted between closing quote and Unicode ellipsis
    [Theory]
    [InlineData("He said \"go\"… and left.")]
    [InlineData("He said \"go…\"")]
    public void Quote_UnicodeEllipsis_NoSpaceInserted(string text)
    {
        Assert.Equal(text, Fix(text));
    }

    [Theory]
    [InlineData("…\"Szex Rex\" néven volt.")]
    [InlineData("...\"Szex Rex\" néven volt.")]
    public void Quote_AfterLeadingEllipsis_NoSpaceInserted(string text)
    {
        Assert.Equal(text, Fix(text, "hu"));
    }

    [Theory]
    [InlineData("called de Heere, also two \"E\"'s.")]
    [InlineData("called de Heere, also two \"E\"’s.")]
    [InlineData("The main gate was located at a street\r\ncalled de Heere, also two \"E\"'s.")]
    public void Quote_FollowedByApostrophe_NoSpaceInserted(string text)
    {
        Assert.Equal(text, Fix(text));
    }

    [Fact]
    public void Quote_FollowedByHyphenSuffix_NoSpaceInserted()
    {
        var text = "A \"Tudom, mit tettél\"-nek" + System.Environment.NewLine + "volt értelme?";
        Assert.Equal(text, Fix(text, "hu"));
    }

    [Fact]
    public void Quote_FollowedByDoubleHyphen_NoSpaceInserted()
    {
        var text = "- [chuckling]" + System.Environment.NewLine + "- \"We're just\"--";
        Assert.Equal(text, Fix(text));
        Assert.Equal("\"We're just\"--", Fix("\"We're just\"--"));
    }

    [Fact]
    public void Quote_MissingSpacesAround_StillFixed()
    {
        Assert.Equal("Get a \"get out of jail free\" card.", Fix("Get a\"get out of jail free\"card."));
        Assert.Equal("He said \"hi\" and left", Fix("He said \"hi\"and left"));
    }

    // Cluster 4: Space added after ] before letter
    [Fact]
    public void SdhBracket_MissingSpaceBeforeLetter()
    {
        Assert.Equal("[Tower] text", Fix("[Tower]text"));
    }

    // Cluster 4: Space added after ] before opening HTML tag (not closing)
    [Fact]
    public void SdhBracket_MissingSpaceBeforeOpenTag()
    {
        Assert.Equal("[Tower] <i>text</i>", Fix("[Tower]<i>text</i>"));
    }

    // Cluster 4: No space added after ] before closing HTML tag
    [Fact]
    public void SdhBracket_NoSpaceBeforeCloseTag()
    {
        Assert.Equal("<i>[whispers]</i>", Fix("<i>[whispers]</i>"));
    }

    // A dash on both lines is dialogue, even when the first line does not end a sentence
    [Theory]
    [InlineData("-erős széllökésekre és magas hullámokra\n-Tudtál róla?", "- erős széllökésekre és magas hullámokra\n- Tudtál róla?")]
    [InlineData("-Mi atyánk, ki vagy a mennyekben,\n-Gyerünk már!", "- Mi atyánk, ki vagy a mennyekben,\n- Gyerünk már!")]
    [InlineData("-Kell számítani a part menti területeken.\n-A kikötő zárva lesz, nem?", "- Kell számítani a part menti területeken.\n- A kikötő zárva lesz, nem?")]
    [InlineData("<i>-and the waves</i>\n<i>-Did you know?</i>", "<i>- and the waves</i>\n<i>- Did you know?</i>")]
    public void DashOnBothLines_SpaceAdded(string input, string expected)
    {
        Assert.Equal(expected.Replace("\n", Environment.NewLine), Fix(input.Replace("\n", Environment.NewLine), "hu"));
    }

    [Theory]
    [InlineData("--and the waves\n--did you know")]
    [InlineData("-5 degrees by day,\n-10 at night")]
    [InlineData("-and the waves\ncrashing over")]
    public void DashOnBothLines_NotDialog_Unchanged(string input)
    {
        var text = input.Replace("\n", Environment.NewLine);
        Assert.Equal(text, Fix(text));
    }
}
