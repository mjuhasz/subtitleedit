using Nikse.SubtitleEdit.Core.Common;

namespace LibSETests.Common;

public class AutoBreakDashDialogTest
{
    // A dash on both lines is dialogue, even when the first line does not end a sentence
    [Theory]
    [InlineData("- Igen, pontosan ilyen volt. Nézzétek,\n- Oké, az első fogás egy kis ínyenc kaviár.")]
    [InlineData("- erős széllökésekre és magas hullámokra\n- Tudtál róla, hogy a kikötő zárva lesz?")]
    [InlineData("<i>- and the waves are getting much higher now</i>\n<i>- Did you know?</i>")]
    [InlineData("-Yes,\n-no.")]
    public void DashOnBothLines_LineBreakKept(string input)
    {
        var text = input.Replace("\n", Environment.NewLine);

        Assert.Equal(text, Utilities.AutoBreakLine(text, "hu"));
    }

    [Theory]
    [InlineData("-5 degrees by day in the mountains and around,\n-10 at night")]
    [InlineData("--and the waves are getting much higher now,\n--did you know")]
    [InlineData("- and the waves are getting much higher than\nthey were")]
    public void NotTwoSpeakers_IsRebroken(string input)
    {
        var text = input.Replace("\n", Environment.NewLine);

        Assert.NotEqual(text, Utilities.AutoBreakLine(text, "en"));
    }
}
