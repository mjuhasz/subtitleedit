using Nikse.SubtitleEdit.Core.Common;
using Nikse.SubtitleEdit.Core.Enums;
using Nikse.SubtitleEdit.Core.SubtitleFormats;

namespace LibSETests.Core;

public class ActorConverterTest
{
    [Fact]
    public void Actors_HoldsTheSourceNamesBeforeCasingAndBrackets()
    {
        var c = new ActorConverter(new SubRip(), "en") { ToParentheses = true };

        var p = new Paragraph { Text = "[Joe] How are you?" + Environment.NewLine + "[Jane] Fine." };
        var result = c.FixActors(p, '[', ']', ActorConverter.UpperCase, null);

        Assert.Equal(new[] { "Joe", "Jane" }, result.Actors);
    }

    [Fact]
    public void Actors_FromBeforeColonAndFromActorColumn()
    {
        var c = new ActorConverter(new SubRip(), "en") { ToSquare = true };

        Assert.Equal(new[] { "NARRATOR" }, c.FixActorsFromBeforeColon(new Paragraph { Text = "NARRATOR: Long ago." }, ':', null, null).Actors);
        Assert.Equal(new[] { "Joe" }, c.FixActorsFromActor(new Paragraph { Text = "Hi.", Actor = "Joe" }, null, null).Actors);
    }

    [Fact]
    public void SquareToSquare()
    {
        var c = new ActorConverter(new SubRip(), "en")
        {
            ToSquare = true,
        };

        var p = new Paragraph() { Text = "[Joe] How are you?" };
        var result = c.FixActors(p, '[', ']', null, null);
        Assert.Equal("[Joe] How are you?", result.Paragraph.Text);
    }

    [Fact]
    public void SquareToSquareUppercase()
    {
        var c = new ActorConverter(new SubRip(), "en")
        {
            ToSquare = true,
        };

        var p = new Paragraph() { Text = "[Joe] How are you?" };
        var result = c.FixActors(p, '[', ']', ActorConverter.UpperCase, null);
        Assert.Equal("[JOE] How are you?", result.Paragraph.Text);
    }

    [Fact]
    public void SquareToParentheses()
    {
        var c = new ActorConverter(new SubRip(), "en")
        {
            ToParentheses = true,
        };

        var p = new Paragraph() { Text = "[Joe] How are you?" };
        var result = c.FixActors(p, '[', ']', null, null);
        Assert.Equal("(Joe) How are you?", result.Paragraph.Text);
    }

    [Fact]
    public void SquareToParenthesesWithSecondLineNoActor()
    {
        var c = new ActorConverter(new SubRip(), "en")
        {
            ToParentheses = true,
        };

        var p = new Paragraph() { Text = "[Joe] How are you?" + Environment.NewLine + "Are you okay?" };
        var result = c.FixActors(p, '[', ']', null, null);
        Assert.Equal("(Joe) How are you?" + Environment.NewLine + "Are you okay?", result.Paragraph.Text);
    }

    [Fact]
    public void SquareToParenthesesWithSecondLine()
    {
        var c = new ActorConverter(new SubRip(), "en")
        {
            ToParentheses = true,
        };

        var p = new Paragraph() { Text = "How are you?" + Environment.NewLine + "[Joe] Are you okay?" };
        var result = c.FixActors(p, '[', ']', null, null);
        Assert.Equal("How are you?" + Environment.NewLine + "(Joe) Are you okay?", result.Paragraph.Text);
    }

    [Fact]
    public void SquareToParenthesesUppercase()
    {
        var c = new ActorConverter(new SubRip(), "en")
        {
            ToParentheses = true,
        };

        var p = new Paragraph() { Text = "[Joe] How are you?" };
        var result = c.FixActors(p, '[', ']', ActorConverter.UpperCase, null);
        Assert.Equal("(JOE) How are you?", result.Paragraph.Text);
    }

    [Fact]
    public void SquareToParenthesesLowercase()
    {
        var c = new ActorConverter(new SubRip(), "en")
        {
            ToParentheses = true,
        };

        var p = new Paragraph() { Text = "[Joe] How are you?" };
        var result = c.FixActors(p, '[', ']', ActorConverter.LowerCase, null);
        Assert.Equal("(joe) How are you?", result.Paragraph.Text);
    }

    [Fact]
    public void ParenthesesToSquareLowercase()
    {
        var c = new ActorConverter(new SubRip(), "en")
        {
            ToSquare = true,
        };

        var p = new Paragraph() { Text = "(JOE) How are you?" };
        var result = c.FixActors(p, '(', ')', ActorConverter.NormalCase, null);
        Assert.Equal("[Joe] How are you?", result.Paragraph.Text);
    }

    [Fact]
    public void ColorToParenthesesLowercase()
    {
        var c = new ActorConverter(new SubRip(), "en")
        {
            ToParentheses = true,
        };

        var p = new Paragraph() { Text = "Joe: How are you?" };
        var result = c.FixActorsFromBeforeColon(p, ':', ActorConverter.LowerCase, null);
        Assert.Equal("(joe) How are you?", result.Paragraph.Text);
    }

    [Fact]
    public void FromActorToSquare()
    {
        var c = new ActorConverter(new SubRip(), "en")
        {
            ToSquare = true,
        };

        var p = new Paragraph() { Text = "How are you?", Actor = "Joe" };
        var result = c.FixActorsFromActor(p, null, null);
        Assert.Equal("[Joe] How are you?", result.Paragraph.Text);

        // The name is in the text now - leaving it in the actor column too would write it twice.
        Assert.Equal(string.Empty, result.Paragraph.Actor);

        // The input paragraph is never touched, the result carries the conversion.
        Assert.Equal("How are you?", p.Text);
        Assert.Equal("Joe", p.Actor);
    }

    [Fact]
    public void SquareToActorUppercase()
    {
        var c = new ActorConverter(new SubRip(), "en")
        {
            ToActor = true,
        };

        var p = new Paragraph() { Text = "[Joe] How are you?" };
        var result = c.FixActors(p, '[', ']', ActorConverter.UpperCase, null);
        Assert.Equal("How are you?", result.Paragraph.Text);
        Assert.Equal("JOE", result.Paragraph.Actor);
    }

    [Fact]
    public void ColonDialogToSquare1()
    {
        var c = new ActorConverter(new SubRip(), "en")
        {
            ToSquare = true,
        };

        var p = new Paragraph() { Text = "Joe: How are you?" + Environment.NewLine + "Jane: I'm fine." };
        var result = c.FixActorsFromBeforeColon(p, ':', null, null);
        Assert.Equal("-[Joe] How are you?" + Environment.NewLine + "-[Jane] I'm fine.", result.Paragraph.Text);
    }

    [Fact]
    public void ColonDialogToSquare2()
    {
        var c = new ActorConverter(new SubRip(), "en")
        {
            ToSquare = true,
        };

        var p = new Paragraph() { Text = "- Joe: How are you?" + Environment.NewLine + "- Jane: I'm fine." };
        var result = c.FixActorsFromBeforeColon(p, ':', null, null);
        Assert.Equal("-[Joe] How are you?" + Environment.NewLine + "-[Jane] I'm fine.", result.Paragraph.Text);
    }

    [Fact]
    public void SquareToParenthesesDialog()
    {
        var c = new ActorConverter(new SubRip(), "en")
        {
            ToParentheses = true,
        };

        var p = new Paragraph() { Text = "[Joe] How are you?" + Environment.NewLine + "[Jane] I am fine." };
        var result = c.FixActors(p, '[', ']', null, null);
        Assert.Equal("(Joe) How are you?" + Environment.NewLine + "(Jane) I am fine.", result.Paragraph.Text);
    }

    [Fact]
    public void SquareToActor()
    {
        var c = new ActorConverter(new SubRip(), "en")
        {
            ToActor = true,
        };

        var p = new Paragraph() { Text = "[Joe] How are you?" + Environment.NewLine + "[Jane] I am fine." };
        p.StartTime.TotalMilliseconds = 1000;
        p.EndTime.TotalMilliseconds = 2000;
        p.Style = "style";
        var result = c.FixActors(p, '[', ']', null, null);
        Assert.Equal("How are you?", result.Paragraph.Text);
        Assert.Equal("Joe", result.Paragraph.Actor);
        Assert.Equal("I am fine.", result.NextParagraph.Text);
        Assert.Equal("Jane", result.NextParagraph.Actor);
        Assert.Equal(p.StartTime.TotalMilliseconds, result.NextParagraph.StartTime.TotalMilliseconds);
        Assert.Equal(p.EndTime.TotalMilliseconds, result.NextParagraph.EndTime.TotalMilliseconds);
        Assert.Equal(p.Style, result.NextParagraph.Style);
        Assert.NotEqual(p.Id, result.NextParagraph.Id);
    }

    /// <summary>
    /// The colon conversions used to hand back nothing but a string, so the actor the converter had
    /// written on the paragraph was thrown away with it - "Inline actor via :" to "Actor" left the
    /// actor column empty (#14077).
    /// </summary>
    [Fact]
    public void ColonToActor()
    {
        var c = new ActorConverter(new SubRip(), "en")
        {
            ToActor = true,
        };

        var p = new Paragraph() { Text = "Joe: How are you?" };
        var result = c.FixActorsFromBeforeColon(p, ':', null, null);
        Assert.Equal("How are you?", result.Paragraph.Text);
        Assert.Equal("Joe", result.Paragraph.Actor);
        Assert.Null(result.NextParagraph);
    }

    [Fact]
    public void ColonToActorUppercase()
    {
        var c = new ActorConverter(new SubRip(), "en")
        {
            ToActor = true,
        };

        var p = new Paragraph() { Text = "- Joe: How are you?" };
        var result = c.FixActorsFromBeforeColon(p, ':', ActorConverter.UpperCase, null);
        Assert.Equal("How are you?", result.Paragraph.Text);
        Assert.Equal("JOE", result.Paragraph.Actor);
    }

    /// <summary>Two speakers in one paragraph become two paragraphs, like the bracket formats.</summary>
    [Fact]
    public void ColonDialogToActor()
    {
        var c = new ActorConverter(new SubRip(), "en")
        {
            ToActor = true,
        };

        var p = new Paragraph() { Text = "Joe: How are you?" + Environment.NewLine + "Jane: I am fine." };
        p.StartTime.TotalMilliseconds = 1000;
        p.EndTime.TotalMilliseconds = 2000;
        p.Style = "style";
        var result = c.FixActorsFromBeforeColon(p, ':', null, null);
        Assert.Equal("How are you?", result.Paragraph.Text);
        Assert.Equal("Joe", result.Paragraph.Actor);
        Assert.Equal("I am fine.", result.NextParagraph.Text);
        Assert.Equal("Jane", result.NextParagraph.Actor);
        Assert.Equal(p.StartTime.TotalMilliseconds, result.NextParagraph.StartTime.TotalMilliseconds);
        Assert.Equal(p.EndTime.TotalMilliseconds, result.NextParagraph.EndTime.TotalMilliseconds);
        Assert.Equal(p.Style, result.NextParagraph.Style);
        Assert.NotEqual(p.Id, result.NextParagraph.Id);
    }

    /// <summary>
    /// One speaker named on the second line: the name goes in the actor column of the paragraph it
    /// is in - splitting off a paragraph with no actor at all would just move the problem.
    /// </summary>
    [Fact]
    public void ColonOnSecondLineOnlyToActor()
    {
        var c = new ActorConverter(new SubRip(), "en")
        {
            ToActor = true,
        };

        var p = new Paragraph() { Text = "How are you?" + Environment.NewLine + "Jane: I am fine." };
        var result = c.FixActorsFromBeforeColon(p, ':', null, null);
        Assert.Equal("How are you?" + Environment.NewLine + "I am fine.", result.Paragraph.Text);
        Assert.Equal("Jane", result.Paragraph.Actor);
        Assert.Null(result.NextParagraph);
    }

    [Fact]
    public void SquareOnSecondLineOnlyToActor()
    {
        var c = new ActorConverter(new SubRip(), "en")
        {
            ToActor = true,
        };

        var p = new Paragraph() { Text = "How are you?" + Environment.NewLine + "[Jane] I am fine." };
        var result = c.FixActors(p, '[', ']', null, null);
        Assert.Equal("How are you?" + Environment.NewLine + "I am fine.", result.Paragraph.Text);
        Assert.Equal("Jane", result.Paragraph.Actor);
        Assert.Null(result.NextParagraph);
    }

    /// <summary>A three-line paragraph has room for two speakers - the unnamed line stays with the second.</summary>
    [Fact]
    public void ColonThreeLinesTwoActorsToActor()
    {
        var c = new ActorConverter(new SubRip(), "en")
        {
            ToActor = true,
        };

        var p = new Paragraph() { Text = "Joe: How are you?" + Environment.NewLine + "Jane: I am fine." + Environment.NewLine + "Thank you." };
        var result = c.FixActorsFromBeforeColon(p, ':', null, null);
        Assert.Equal("How are you?", result.Paragraph.Text);
        Assert.Equal("Joe", result.Paragraph.Actor);
        Assert.Equal("I am fine." + Environment.NewLine + "Thank you.", result.NextParagraph.Text);
        Assert.Equal("Jane", result.NextParagraph.Actor);
    }

    /// <summary>Three speakers do not fit in two paragraphs, so the line is left alone.</summary>
    [Fact]
    public void ColonThreeActorsToActorIsSkipped()
    {
        var c = new ActorConverter(new SubRip(), "en")
        {
            ToActor = true,
        };

        var text = "Joe: How are you?" + Environment.NewLine + "Jane: I am fine." + Environment.NewLine + "Bill: Me too.";
        var p = new Paragraph() { Text = text };
        var result = c.FixActorsFromBeforeColon(p, ':', null, null);
        Assert.True(result.Skip);
        Assert.Equal(text, result.Paragraph.Text);
    }

    /// <summary>
    /// Three lines are fine when the target is an inline format - nothing has to be split. A second
    /// line that names its own speaker makes the paragraph read as dialog, so every line gets a
    /// leading hyphen (custom 4.0.15 behavior).
    /// </summary>
    [Fact]
    public void ColonThreeActorsToSquare()
    {
        var c = new ActorConverter(new SubRip(), "en")
        {
            ToSquare = true,
        };

        var p = new Paragraph() { Text = "Joe: How are you?" + Environment.NewLine + "Jane: I am fine." + Environment.NewLine + "Bill: Me too." };
        var result = c.FixActorsFromBeforeColon(p, ':', null, null);
        Assert.False(result.Skip);
        Assert.Equal("-[Joe] How are you?" + Environment.NewLine + "-[Jane] I am fine." + Environment.NewLine + "-[Bill] Me too.", result.Paragraph.Text);
    }

    /// <summary>
    /// A colon is not an actor by itself - "Only names" filters the preview by this flag, and every
    /// colon line used to come back pre-checked.
    /// </summary>
    [Fact]
    public void ColonInPlainTextIsNotSelected()
    {
        var c = new ActorConverter(new SubRip(), "en")
        {
            ToActor = true,
        };

        var p = new Paragraph() { Text = "Meet me at 3:30." };
        var result = c.FixActorsFromBeforeColon(p, ':', null, null);
        Assert.False(result.Selected);
    }

    /// <summary>The input paragraph is never touched - the result carries the conversion.</summary>
    [Fact]
    public void ColonToActorDoesNotChangeTheInputParagraph()
    {
        var c = new ActorConverter(new SubRip(), "en")
        {
            ToActor = true,
        };

        var p = new Paragraph() { Text = "Joe: How are you?" };
        c.FixActorsFromBeforeColon(p, ':', null, null);
        Assert.Equal("Joe: How are you?", p.Text);
        Assert.Null(p.Actor);
    }

    /// <summary>
    /// A closing bracket before an opening one is not an actor: the line - and every line after it -
    /// used to be dropped from the text.
    /// </summary>
    [Fact]
    public void ReversedBracketsKeepTheText()
    {
        var c = new ActorConverter(new SubRip(), "en")
        {
            ToActor = true,
        };

        var p = new Paragraph() { Text = "[Joe] How are you?" + Environment.NewLine + "5] > [3" };
        var result = c.FixActors(p, '[', ']', null, null);
        Assert.Equal("How are you?" + Environment.NewLine + "5] > [3", result.Paragraph.Text);
        Assert.Equal("Joe", result.Paragraph.Actor);
    }

    [Fact]
    public void FromActorToActorIsANoOp()
    {
        var c = new ActorConverter(new SubRip(), "en")
        {
            ToActor = true,
        };

        var p = new Paragraph() { Text = "How are you?", Actor = "Joe" };
        var result = c.FixActorsFromActor(p, null, null);
        Assert.Equal("How are you?", result.Paragraph.Text);
        Assert.Equal("Joe", result.Paragraph.Actor);
    }

    // Cluster 2: Colon-to-bracket with dialog hyphen on non-actor line

    [Fact]
    public void ColonToSquare_DialogHyphenOnSecondLine()
    {
        var c = new ActorConverter(new SubRip(), "en") { ToSquare = true };
        var p = new Paragraph { Text = "JOHN: Come this way!" + Environment.NewLine + "-On my way." };
        var result = c.FixActorsFromBeforeColon(p, ':', null, null);
        Assert.Equal("-[JOHN] Come this way!" + Environment.NewLine + "-On my way.", result.Paragraph.Text);
    }

    [Fact]
    public void ColonToSquare_DialogHyphenOnFirstLine()
    {
        var c = new ActorConverter(new SubRip(), "en") { ToSquare = true };
        var p = new Paragraph { Text = "-Do you hear me?" + Environment.NewLine + "BETH: Loud and clear!" };
        var result = c.FixActorsFromBeforeColon(p, ':', null, null);
        Assert.Equal("-Do you hear me?" + Environment.NewLine + "-[BETH] Loud and clear!", result.Paragraph.Text);
    }

    [Fact]
    public void ColonToSquare_ItalicWithDialogHyphen()
    {
        var c = new ActorConverter(new SubRip(), "en") { ToSquare = true };
        var p = new Paragraph { Text = "<i>JOHN: Come this way!</i>" + Environment.NewLine + "-On my way." };
        var result = c.FixActorsFromBeforeColon(p, ':', null, null);
        Assert.Equal("-[JOHN] <i>Come this way!</i>" + Environment.NewLine + "-On my way.", result.Paragraph.Text);
    }

    [Fact]
    public void ColonToSquare_PositioningTag()
    {
        // The position tag is placed before the dialog hyphen in the output
        var c = new ActorConverter(new SubRip(), "en") { ToSquare = true };
        var p = new Paragraph { Text = "{\\an8}JOHN: Come this way!" + Environment.NewLine + "-On my way." };
        var result = c.FixActorsFromBeforeColon(p, ':', null, null);
        Assert.Equal("{\\an8}-[JOHN] Come this way!" + Environment.NewLine + "-On my way.", result.Paragraph.Text);
    }

    [Fact]
    public void ColonToSquare_NoDialogHyphen_SingleLine()
    {
        var c = new ActorConverter(new SubRip(), "en") { ToSquare = true };
        var p = new Paragraph { Text = "TIM: Roger that." };
        var result = c.FixActorsFromBeforeColon(p, ':', null, null);
        Assert.Equal("[TIM] Roger that.", result.Paragraph.Text);
    }

    // Cluster 2: Multi-line bracket span (open on line 1, close on line 2)

    [Fact]
    public void MultiLineBracket_ToSquare()
    {
        // Bracket to bracket only swaps the brackets, so a pair broken over a line break keeps the break.
        var c = new ActorConverter(new SubRip(), "en") { ToSquare = true };
        var p = new Paragraph { Text = "[Joe" + Environment.NewLine + "Smith] Hello." };
        var result = c.FixActors(p, '[', ']', null, null);
        Assert.Equal("[Joe" + Environment.NewLine + "Smith] Hello.", result.Paragraph.Text);
    }

    /// <summary>A bracket pair broken over two lines still reports its speaker for the actor picker.</summary>
    [Fact]
    public void MultiLineBracket_ToSquare_ReportsActor()
    {
        var c = new ActorConverter(new SubRip(), "en") { ToSquare = true };
        var p = new Paragraph { Text = "(Joe" + Environment.NewLine + "Smith) Hello." };
        var result = c.FixActors(p, '(', ')', null, null);
        Assert.Equal("[Joe" + Environment.NewLine + "Smith] Hello.", result.Paragraph.Text);
        Assert.Equal(new[] { "Joe Smith" }, result.Actors);
    }

    [Fact]
    public void MultiLineBracket_ToActor()
    {
        var c = new ActorConverter(new SubRip(), "en") { ToActor = true };
        var p = new Paragraph { Text = "[Joe" + Environment.NewLine + "Smith] Hello." };
        var result = c.FixActors(p, '[', ']', null, null);
        Assert.Equal("Joe Smith", result.Paragraph.Actor);
    }

    [Fact]
    public void ColonToSquare_OneActorOnSecondLine()
    {
        var c = new ActorConverter(new SubRip(), "en") { ToSquare = true };
        var p = new Paragraph { Text = "Just point the camera." + Environment.NewLine + "TIM: Roger that." };
        var result = c.FixActorsFromBeforeColon(p, ':', null, null);
        Assert.Equal("-Just point the camera." + Environment.NewLine + "-[TIM] Roger that.", result.Paragraph.Text);
    }

    [Fact]
    public void ColonToSquare_OneActorOnFirstLine_NoHyphens()
    {
        var c = new ActorConverter(new SubRip(), "en") { ToSquare = true };
        var p = new Paragraph { Text = "VOGEL: Where did you" + Environment.NewLine + "last see him?" };
        var result = c.FixActorsFromBeforeColon(p, ':', null, null);
        Assert.Equal("[VOGEL] Where did you" + Environment.NewLine + "last see him?", result.Paragraph.Text);
    }

    [Fact]
    public void ColonToSquare_ItalicOnSecondLineWithDialogHyphen()
    {
        var c = new ActorConverter(new SubRip(), "en") { ToSquare = true };
        var p = new Paragraph { Text = "-Do you hear me?" + Environment.NewLine + "<i>BETH: Loud and clear!</i>" };
        var result = c.FixActorsFromBeforeColon(p, ':', null, null);
        Assert.Equal("-Do you hear me?" + Environment.NewLine + "-[BETH] <i>Loud and clear!</i>", result.Paragraph.Text);
    }

    [Fact]
    public void ColonToSquare_PositioningTagAndItalic()
    {
        var c = new ActorConverter(new SubRip(), "en") { ToSquare = true };
        var p = new Paragraph { Text = "{\\an8}<i>JOHN: Come this way!</i>" + Environment.NewLine + "-On my way." };
        var result = c.FixActorsFromBeforeColon(p, ':', null, null);
        Assert.Equal("{\\an8}-[JOHN] <i>Come this way!</i>" + Environment.NewLine + "-On my way.", result.Paragraph.Text);
    }

    [Fact]
    public void ColonToSquare_AllItalicMultiLine()
    {
        var c = new ActorConverter(new SubRip(), "en") { ToSquare = true };
        var p = new Paragraph { Text = "<i>JOHN: Come this way!</i>" + Environment.NewLine + "<i>And bring backup.</i>" };
        var result = c.FixActorsFromBeforeColon(p, ':', null, null);
        Assert.Equal("[JOHN] <i>Come this way!" + Environment.NewLine + "And bring backup.</i>", result.Paragraph.Text);
    }

    [Fact]
    public void ColonToSquare_BothActors_SecondLineItalic()
    {
        var c = new ActorConverter(new SubRip(), "en") { ToSquare = true };
        var p = new Paragraph { Text = "MICHAEL: What's our depth?" + Environment.NewLine + "KITT: <i>impossible to tell.</i>" };
        var result = c.FixActorsFromBeforeColon(p, ':', null, null);
        Assert.Equal("-[MICHAEL] What's our depth?" + Environment.NewLine + "-[KITT] <i>impossible to tell.</i>", result.Paragraph.Text);
    }

    [Fact]
    public void ParenthesesToSquare_KeepsClosingQuote()
    {
        var c = new ActorConverter(new SubRip(), "en") { ToSquare = true };
        var p = new Paragraph { Text = "<i>(hums \"Let It Snow\")</i>" };
        var result = c.FixActors(p, '(', ')', null, null);
        Assert.Equal("<i>[hums \"Let It Snow\"]</i>", result.Paragraph.Text);
    }

    [Fact]
    public void ParenthesesToSquare_KeepsEdgeHyphens()
    {
        var c = new ActorConverter(new SubRip(), "en") { ToSquare = true };
        Assert.Equal("[stammering--]", c.FixActors(new Paragraph { Text = "(stammering--)" }, '(', ')', null, null).Paragraph.Text);
        Assert.Equal("[-laughs]", c.FixActors(new Paragraph { Text = "(-laughs)" }, '(', ')', null, null).Paragraph.Text);
    }

    [Fact]
    public void ParenthesesToSquare_KeepsUnpairedQuote()
    {
        var c = new ActorConverter(new SubRip(), "en") { ToSquare = true };
        var p = new Paragraph { Text = "(\"Hello)" };
        var result = c.FixActors(p, '(', ')', null, null);
        Assert.Equal("[\"Hello]", result.Paragraph.Text);
    }

    [Fact]
    public void ParenthesesToSquare_TwoLines_KeepsLineBreak()
    {
        var c = new ActorConverter(new SubRip(), "en") { ToSquare = true };
        var p = new Paragraph { Text = "(text" + Environment.NewLine + "text)" };
        var result = c.FixActors(p, '(', ')', null, null);
        Assert.Equal("[text" + Environment.NewLine + "text]", result.Paragraph.Text);
    }

    [Fact]
    public void ParenthesesToSquare_TwoLines_KeepsHyphens()
    {
        var c = new ActorConverter(new SubRip(), "en") { ToSquare = true };
        var p = new Paragraph { Text = "(-laughing" + Environment.NewLine + "and crying-)" };
        var result = c.FixActors(p, '(', ')', null, null);
        Assert.Equal("[-laughing" + Environment.NewLine + "and crying-]", result.Paragraph.Text);
    }

    [Fact]
    public void SquareToParentheses_TagBrokenMidLine_KeepsLineBreak()
    {
        var c = new ActorConverter(new SubRip(), "en") { ToParentheses = true };
        var p = new Paragraph { Text = "Princess Peach on [Speaker" + Environment.NewLine + "2] Super Smash Bros." };
        var result = c.FixActors(p, '[', ']', null, null);
        Assert.Equal("Princess Peach on (Speaker" + Environment.NewLine + "2) Super Smash Bros.", result.Paragraph.Text);
    }

    [Fact]
    public void MultiLineBracket_ToActor_KeepsNonBreakingSpace()
    {
        var c = new ActorConverter(new SubRip(), "en") { ToActor = true };
        var p = new Paragraph { Text = "[Joe\u00A0Smith" + Environment.NewLine + "Jr.] Hello." };
        var result = c.FixActors(p, '[', ']', null, null);
        Assert.Equal("Joe\u00A0Smith Jr.", result.Paragraph.Actor);
        Assert.Equal("Hello.", result.Paragraph.Text);
    }

    [Theory]
    [InlineData("\r\n")]
    [InlineData("\n")]
    public void MultiLineBracket_ToActor_SameCapForCrLfAndLf(string newLine)
    {
        // 50 characters of name: the line break must not count towards the cap
        var line1 = new string('a', 25);
        var line2 = new string('b', 25);
        var c = new ActorConverter(new SubRip(), "en") { ToActor = true };
        var p = new Paragraph { Text = "[" + line1 + newLine + line2 + "] Hello." };
        var result = c.FixActors(p, '[', ']', null, null);
        Assert.Equal(line1 + " " + line2, result.Paragraph.Actor);
        Assert.Equal("Hello.", result.Paragraph.Text);
    }

    [Fact]
    public void MultiLineParentheses_LongMusicCue_ToSquare_IsConverted()
    {
        var c = new ActorConverter(new SubRip(), "en") { ToSquare = true };
        var p = new Paragraph { Text = "(\"MILLIONAIRE'S HOLIDAY\"" + Environment.NewLine + "BY COMBUSTIBLE EDISON PLAYING)" };
        var result = c.FixActors(p, '(', ')', null, null);
        Assert.Equal("[\"MILLIONAIRE'S HOLIDAY\"" + Environment.NewLine + "BY COMBUSTIBLE EDISON PLAYING]", result.Paragraph.Text);
    }

    private static ActorConverterResult ColonToSquare(string text)
    {
        var c = new ActorConverter(new SubRip(), "en") { ToSquare = true };
        return c.FixActorsFromBeforeColon(new Paragraph { Text = text }, ':', null, null);
    }

    /// <summary>
    /// A colon that ends a time or a sentence fragment is not a speaker label: the dialog lists the
    /// guess unticked and batch convert leaves it alone, it used to become "[Little past 9] 00,".
    /// </summary>
    [Theory]
    [InlineData("Little past 9:00,\nwe heard their trucks pullin' out.")]
    [InlineData("There is one way out of this:\nkeep going.")]
    [InlineData("Meet me at 3:30.")]
    [InlineData("Here's the deal: we run.")]
    [InlineData("Go to http://example.com now.")]
    [InlineData("-It's 9:00.\n-Yes.")]
    [InlineData("Well, listen: we run.")]
    [InlineData("and then: nothing.")]
    public void ColonNotSpeakerLabel_IsNotActor(string text)
    {
        var result = ColonToSquare(text.Replace("\n", Environment.NewLine));
        Assert.True(result.NotActor);
        Assert.False(result.Selected);
        Assert.False(result.Skip);
    }

    [Theory]
    [InlineData("MAN 2: Hello.", "[MAN 2] Hello.")]
    [InlineData("Man 2: Hello.", "[Man 2] Hello.")]
    [InlineData("Dr. Smith: Sit down.", "[Dr. Smith] Sit down.")]
    [InlineData("Man in Black: Stop.", "[Man in Black] Stop.")]
    [InlineData("KITT: <i>impossible to tell.</i>", "[KITT] <i>impossible to tell.</i>")]
    [InlineData("VOGEL: Where did you", "[VOGEL] Where did you")]
    [InlineData("JOHN: It's 9:00.", "[JOHN] It's 9:00.")]
    public void ColonSpeakerLabel_IsConverted(string text, string expected)
    {
        var result = ColonToSquare(text);
        Assert.False(result.NotActor);
        Assert.Equal(expected, result.Paragraph.Text);
    }

    [Fact]
    public void ColonSpeakerLabel_UpperCaseAloneOnLine()
    {
        var result = ColonToSquare("JOHN:" + Environment.NewLine + "Come here.");
        Assert.False(result.NotActor);
        Assert.Equal("[JOHN]" + Environment.NewLine + "Come here.", result.Paragraph.Text);
    }

    /// <summary>A time on a line of its own is kept as it is when another line names the speaker.</summary>
    [Fact]
    public void ColonSpeakerLabel_TimeLineKeptVerbatim()
    {
        var result = ColonToSquare("JOE: Hi." + Environment.NewLine + "Little past 9:00,");
        Assert.False(result.NotActor);
        Assert.Equal("[JOE] Hi." + Environment.NewLine + "Little past 9:00,", result.Paragraph.Text);
    }

    [Fact]
    public void ColonSpeakerLabel_TimeLineKeptVerbatim_ToActor()
    {
        var c = new ActorConverter(new SubRip(), "en") { ToActor = true };
        var p = new Paragraph { Text = "JOE: Hi." + Environment.NewLine + "It's 9:00." };
        var result = c.FixActorsFromBeforeColon(p, ':', null, null);
        Assert.Equal("JOE", result.Paragraph.Actor);
        Assert.Equal("Hi." + Environment.NewLine + "It's 9:00.", result.Paragraph.Text);
        Assert.Null(result.NextParagraph);
    }

    /// <summary>"-It's 9:00." is not a speaker line, so it does not make the paragraph a dialog.</summary>
    [Fact]
    public void ColonSpeakerLabel_TimeDoesNotTriggerDialogHyphen()
    {
        var result = ColonToSquare("JOHN: Come this way!" + Environment.NewLine + "It's 9:00.");
        Assert.Equal("[JOHN] Come this way!" + Environment.NewLine + "It's 9:00.", result.Paragraph.Text);
    }

    [Theory]
    [InlineData(DialogType.DashBothLinesWithSpace, "- [Joe] How are you?\n- [Jane] I'm fine.")]
    [InlineData(DialogType.DashBothLinesWithoutSpace, "-[Joe] How are you?\n-[Jane] I'm fine.")]
    [InlineData(DialogType.DashSecondLineWithSpace, "[Joe] How are you?\n- [Jane] I'm fine.")]
    [InlineData(DialogType.DashSecondLineWithoutSpace, "[Joe] How are you?\n-[Jane] I'm fine.")]
    public void ColonToSquare_DialogDashesFollowDialogStyle(DialogType style, string expected)
    {
        var c = new ActorConverter(new SubRip(), "en") { ToSquare = true, DialogStyle = style };
        var p = new Paragraph { Text = "- Joe: How are you?" + Environment.NewLine + "-Jane: I'm fine." };
        var result = c.FixActorsFromBeforeColon(p, ':', null, null);
        Assert.Equal(expected.Replace("\n", Environment.NewLine), result.Paragraph.Text);
    }

    [Theory]
    [InlineData(DialogType.DashBothLinesWithSpace, "- [JOHN] Come this way!\n- On my way.")]
    [InlineData(DialogType.DashSecondLineWithoutSpace, "[JOHN] Come this way!\n-On my way.")]
    public void ColonToSquare_KeptLineDashFollowsDialogStyle(DialogType style, string expected)
    {
        var c = new ActorConverter(new SubRip(), "en") { ToSquare = true, DialogStyle = style };
        var p = new Paragraph { Text = "JOHN: Come this way!" + Environment.NewLine + "-On my way." };
        var result = c.FixActorsFromBeforeColon(p, ':', null, null);
        Assert.Equal(expected.Replace("\n", Environment.NewLine), result.Paragraph.Text);
    }

    [Fact]
    public void ColonToSquare_DoubleDashLineIsNotADialogDash()
    {
        var c = new ActorConverter(new SubRip(), "en") { ToSquare = true, DialogStyle = DialogType.DashBothLinesWithSpace };
        var p = new Paragraph { Text = "JOHN: Come this way!" + Environment.NewLine + "--and fast." };
        var result = c.FixActorsFromBeforeColon(p, ':', null, null);
        Assert.Equal("- [JOHN] Come this way!" + Environment.NewLine + "--and fast.", result.Paragraph.Text);
    }

    [Theory]
    [InlineData("<i> -Bryan?</i>\n-BRYAN: Michelle. Michelle?", "- <i>Bryan?</i>\n- [bryan] Michelle. Michelle?")]
    [InlineData("BRYAN: Michelle?\n<i> -Bryan?</i>", "- [bryan] Michelle?\n- <i>Bryan?</i>")]
    [InlineData("BRYAN: Michelle?\n<i> --and fast.</i>", "- [bryan] Michelle?\n<i> --and fast.</i>")]
    public void ColonToSquare_SpaceAfterItalicTagDoesNotHideTheDash(string text, string expected)
    {
        var c = new ActorConverter(new SubRip(), "en") { ToSquare = true, DialogStyle = DialogType.DashBothLinesWithSpace };
        var p = new Paragraph { Text = text.Replace("\n", Environment.NewLine) };
        var result = c.FixActorsFromBeforeColon(p, ':', ActorConverter.LowerCase, null);
        Assert.Equal(expected.Replace("\n", Environment.NewLine), result.Paragraph.Text);
    }
}
