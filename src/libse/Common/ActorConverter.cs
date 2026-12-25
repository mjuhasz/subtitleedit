using Nikse.SubtitleEdit.Core.Dictionaries;
using Nikse.SubtitleEdit.Core.Enums;
using Nikse.SubtitleEdit.Core.SubtitleFormats;
using SkiaSharp;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace Nikse.SubtitleEdit.Core.Common
{
    public class ActorConverter
    {
        public const int NormalCase = 0;
        public const int UpperCase = 1;
        public const int LowerCase = 2;
        public const int ProperCase = 3;

        private SubtitleFormat _subtitleFormat;

        private NameList _namesList;
        private HashSet<string> _nameListInclMulti;

        public bool ToSquare { get; set; }
        public bool ToParentheses { get; set; }
        public bool ToColon { get; set; }
        public bool ToActor { get; set; }

        /// <summary>
        /// Dashes put on dialog lines when inline actors are written (see FixActors with a colon).
        /// The Convert actors dialog and batch convert pass the Dialog style setting.
        /// </summary>
        public DialogType DialogStyle { get; set; } = DialogType.DashBothLinesWithoutSpace;

        public ActorConverter(SubtitleFormat subtitleFormat, string languageCode)
        {
            _subtitleFormat = subtitleFormat;
            _namesList = new NameList(Configuration.DictionariesDirectory, languageCode, false, string.Empty);
            _nameListInclMulti = new HashSet<string>(_namesList.GetAllNames(), StringComparer.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Moves the actor column into the text. The converted paragraph is returned in the result -
        /// the actor column is cleared, as the name now lives in the text and would otherwise be
        /// written twice (#14077).
        /// </summary>
        public ActorConverterResult FixActorsFromActor(Paragraph paragraph, int? changeCasing, SKColor? color)
        {
            var p = new Paragraph(paragraph, false);
            if (ToActor)
            {
                return new ActorConverterResult { Paragraph = p, Selected = true, Actors = new List<string> { p.Actor } };
            }

            var actor = p.Actor;
            var actors = new List<string> { actor };
            if (changeCasing.HasValue)
            {
                actor = SetCasing(_subtitleFormat, changeCasing, actor);
            }

            if (ToSquare)
            {
                actor = "[" + actor + "]";
            }
            else if (ToParentheses)
            {
                actor = "(" + actor + ")";
            }
            else if (ToColon)
            {
                actor = actor + ":";
            }

            if (color.HasValue)
            {
                actor = SetColor(_subtitleFormat, color.Value, actor);
            }

            p.Text = actor + " " + p.Text.TrimStart(' ');
            p.Actor = string.Empty;

            return new ActorConverterResult { Paragraph = p, Selected = true, Actors = actors };
        }

        /// <summary>
        /// Converts "Actor: text" lines. The converted paragraph is returned in the result: converting
        /// to the actor column writes <see cref="Paragraph.Actor"/> from whichever line carries the
        /// name, and a second speaker in the same paragraph becomes
        /// <see cref="ActorConverterResult.NextParagraph"/> - the same shape <see cref="FixActors"/>
        /// returns for the bracket formats (#14077).
        /// </summary>
        public ActorConverterResult FixActorsFromBeforeColon(Paragraph paragraph, char ch, int? changeCasing, SKColor? color)
        {
            var p = new Paragraph(paragraph, false);
            var lines = p.Text.SplitToLines();

            // When no line has a colon that reads as a speaker label ("Little past 9:00,", "There is
            // one way out of this:"), the paragraph is converted the naive way - every colon is taken
            // for one - and flagged NotActor, so the dialog lists it unticked for the user to eyeball
            // and batch convert leaves it alone. Otherwise only speaker colons are converted, and a
            // line like "It's 9:00." in the same paragraph is kept as it is.
            var notActor = !lines.Any(line => FindSpeakerColon(StripPositionAndItalic(line.Trim()), ch) > 0);
            Func<string, int> find = notActor ? (Func<string, int>)(s => s.IndexOf(ch)) : s => FindSpeakerColon(s, ch);

            // Only one extra paragraph can be split off, so a third speaker would be lost.
            if (ToActor && lines.Count(line => find(StripPositionAndItalic(line.Trim())) > 0) > 2)
            {
                return new ActorConverterResult { Paragraph = paragraph, Skip = true };
            }

            // Custom 4.0.15 behavior (inline formats only): a leading dialog hyphen is put on every
            // converted line when the paragraph reads as dialog - a non-actor line already opens with
            // '-' (after stripping {\an8} and <i>), or the second line names its own speaker.
            var hasDialogHyphen = false;
            if (!ToActor && lines.Count > 1)
            {
                foreach (var line in lines)
                {
                    var stripped = StripPositionAndItalic(line.Trim()).TrimStart(' ');
                    if (stripped.StartsWith("-", StringComparison.Ordinal) && find(stripped) <= 0)
                    {
                        hasDialogHyphen = true;
                        break;
                    }
                }

                if (!hasDialogHyphen)
                {
                    var secondLine = StripPositionAndItalic(lines[1].Trim()).TrimStart(' ', '-');
                    if (find(secondLine) > 0)
                    {
                        hasDialogHyphen = true;
                    }
                }
            }

            Paragraph nextParagraph = null;
            var selectFix = true;
            var actors = new List<string>();
            var actorAssigned = false;
            var textLines = new List<string>();
            foreach (var line in lines)
            {
                // index into the trimmed line - leading whitespace goes with the actor it precedes
                var s = line.Trim();

                // A positioning tag like {\an8} rides in front of the whole line, ahead of the dialog hyphen.
                var posTag = string.Empty;
                var posMatch = Regex.Match(s, @"^\{\\an\d+\}");
                if (posMatch.Success)
                {
                    posTag = posMatch.Value;
                    s = s.Substring(posTag.Length);
                }

                // An <i>...</i> wrapper around the whole line is unwrapped now and put back around the text.
                var hasItalic = s.StartsWith("<i>", StringComparison.Ordinal) && s.EndsWith("</i>", StringComparison.Ordinal);
                if (hasItalic)
                {
                    s = s.Substring(3, s.Length - 7);
                }

                var startIdx = find(s);
                if (startIdx <= 0)
                {
                    // A line without an actor belongs to the paragraph the previous line went to.
                    if (nextParagraph != null)
                    {
                        nextParagraph.Text = (nextParagraph.Text + Environment.NewLine + s).Trim();
                        continue;
                    }

                    // the line's own dash is rewritten in the Dialog style ("--" is not a dialog dash)
                    // "<i> -Hi.</i>" - a space after the italic tag must not hide the dash
                    var trimmed = s.TrimStart(' ');
                    var restyle = hasDialogHyphen && !trimmed.StartsWith("--", StringComparison.Ordinal);
                    var keptText = restyle ? RemoveDialogDash(trimmed) : s;
                    var kept = hasItalic ? "<i>" + keptText + "</i>" : keptText;
                    textLines.Add(posTag + (restyle ? GetDialogDash(textLines.Count) : string.Empty) + kept);
                    continue;
                }

                var actor = TrimActor(s.Substring(0, startIdx));
                actors.Add(actor);
                // AND, not assignment: selectFix is declared outside the per-line loop, so a later line's valid speaker used to mask an earlier line whose "actor" was really a clock ("It's 12:30 now.") - pre-checking a fix that destroys text.
                selectFix &= IsActor(actor);
                if (changeCasing.HasValue)
                {
                    actor = SetCasing(_subtitleFormat, changeCasing, actor);
                }

                if (ToSquare)
                {
                    actor = "[" + actor + "]";
                }
                else if (ToParentheses)
                {
                    actor = "(" + actor + ")";
                }
                else if (ToColon)
                {
                    actor = actor + ":";
                }

                if (color.HasValue && !ToActor)
                {
                    actor = SetColor(_subtitleFormat, color.Value, actor);
                }

                var text = s.Substring(startIdx + 1).TrimStart(' ');
                if (!ToActor)
                {
                    if (hasItalic && text.Length > 0)
                    {
                        text = "<i>" + text + "</i>";
                    }

                    var dialogHyphen = hasDialogHyphen ? GetDialogDash(textLines.Count) : string.Empty;
                    // no separator when the label stands alone on its line ("JOHN:" above the dialog)
                    var separator = text.Length == 0 ? string.Empty : " ";
                    textLines.Add(posTag + dialogHyphen + actor + separator + text);
                }
                else if (!actorAssigned)
                {
                    // The first name found goes in the actor column...
                    p.Actor = actor;
                    actorAssigned = true;
                    textLines.Add(posTag + text);
                }
                else
                {
                    // ...a second one needs a paragraph of its own, as the column holds one name.
                    nextParagraph = new Paragraph(p) { Text = text, Actor = actor };
                }
            }

            var joined = string.Join(Environment.NewLine, textLines).Trim();
            if (!ToActor && !hasDialogHyphen)
            {
                // Per-line <i>...</i>\n<i>...</i> collapses into one spanning italic once no dash splits them.
                joined = joined.Replace("</i>" + Environment.NewLine + "<i>", Environment.NewLine);
            }

            p.Text = joined;

            return new ActorConverterResult
            {
                Paragraph = p,
                NextParagraph = nextParagraph,
                Selected = selectFix && !notActor,
                NotActor = notActor,
                // a guessed colon ("Little past 9:00,") is no speaker - keep it out of the actor picker
                Actors = notActor ? new List<string>() : actors,
            };
        }

        /// <summary>
        /// Trims spaces and dialog hyphens around an actor, and stray quotes. Quotes that come in
        /// pairs are part of the text - (hums "Let It Snow") - and are kept, trimming them would
        /// drop the closing quote from the converted line.
        /// </summary>
        /// <summary>
        /// The dash a dialog line starts with in the Dialog style setting: "-" or "- ", and none on
        /// the first line for the second-line-only styles.
        /// </summary>
        private string GetDialogDash(int lineIndex)
        {
            switch (DialogStyle)
            {
                case DialogType.DashSecondLineWithSpace:
                    return lineIndex == 0 ? string.Empty : "- ";
                case DialogType.DashSecondLineWithoutSpace:
                    return lineIndex == 0 ? string.Empty : "-";
                case DialogType.DashBothLinesWithSpace:
                    return "- ";
                default:
                    return "-";
            }
        }

        /// <summary>
        /// Removes a line's own dialog dash and the spaces after it.
        /// </summary>
        private static string RemoveDialogDash(string line)
        {
            if (line.StartsWith("-", StringComparison.Ordinal))
            {
                return line.Substring(1).TrimStart(' ');
            }

            return line;
        }

        private static string TrimActor(string s)
        {
            var quoteCount = s.Count(c => c == '"');
            return quoteCount > 0 && quoteCount % 2 == 0 ? s.Trim(' ', '-') : s.Trim(' ', '-', '"');
        }

        private static string StripPositionAndItalic(string s)
        {
            s = Regex.Replace(s, @"^\{\\an\d+\}", string.Empty);
            if (s.StartsWith("<i>", StringComparison.Ordinal))
            {
                s = s.Substring(3);
            }

            return s;
        }

        // A speaker label before a colon is a name or a short description - "JOHN", "Dr. Smith", "MAN 2".
        private const int MaxColonActorWords = 4;
        private const int MaxColonActorLength = 30;

        // Lowercase words allowed inside a mixed-case speaker label ("Man in Black", "Ludwig van Beethoven").
        private static readonly HashSet<string> NameConnectors = new HashSet<string>(StringComparer.Ordinal)
        {
            "of", "the", "on", "in", "at", "and", "de", "van", "von", "du", "la", "le",
        };

        private static readonly char[] SentencePunctuation = { ',', ';', '?', '!', '…', '.' };

        /// <summary>
        /// Index of the colon ending a speaker label at the start of <paramref name="s"/> (a line
        /// with the position tag and the italic wrapper removed), or -1 when the first colon is
        /// part of the text: a time ("9:00"), a URL, a colon ending a sentence fragment ("There is
        /// one way out of this:"), or a label that reads as a sentence ("Here's the deal:").
        /// </summary>
        private static int FindSpeakerColon(string s, char ch)
        {
            var idx = s.IndexOf(ch);
            if (idx <= 0)
            {
                return -1;
            }

            var next = idx + 1 < s.Length ? s[idx + 1] : '\0';
            if (char.IsDigit(s[idx - 1]) && char.IsDigit(next))
            {
                return -1;
            }

            if (next == '/' || next == ch)
            {
                return -1;
            }

            var actor = HtmlUtil.RemoveHtmlTags(TrimActor(s.Substring(0, idx)), true).Trim();
            if (actor.Length == 0 || actor.Length > MaxColonActorLength)
            {
                return -1;
            }

            var words = actor.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (words.Length > MaxColonActorWords)
            {
                return -1;
            }

            var isUpperCase = actor.Any(char.IsLetter) && actor == actor.ToUpperInvariant();

            // "JOHN:" may stand alone with the dialog on the next line, a mixed-case fragment may not
            var rest = HtmlUtil.RemoveHtmlTags(s.Substring(idx + 1), true).Trim();
            if (rest.Length == 0 && !isUpperCase)
            {
                return -1;
            }

            for (var i = 0; i < words.Length; i++)
            {
                var word = words[i];
                if (CommonTitles.Contains(word))
                {
                    continue;
                }

                if (word.IndexOfAny(SentencePunctuation) >= 0)
                {
                    return -1;
                }

                var first = word.FirstOrDefault(char.IsLetterOrDigit);
                if (char.IsLower(first) && (i == 0 || !NameConnectors.Contains(word)))
                {
                    return -1;
                }
            }

            return idx;
        }

        /// <summary>
        /// A line splitter can break a tag in half - "Princess Peach on (Speaker\n2) Super Smash
        /// Bros." - and the per-line scan in <see cref="FixActors"/> then finds no complete pair on
        /// either line, so the paragraph was silently left alone. Line breaks inside a bracket pair
        /// are folded to a space, pulling the two half-lines together. Only used when the tag becomes
        /// a name (actor or colon) - square/parentheses conversion keeps the line break. Capped at
        /// name length: a bracket pair spanning that much text is a parenthetical remark, not a
        /// speaker tag.
        /// </summary>
        private static string JoinTagBrokenOverLineBreak(string text, char start, char end)
        {
            const int maxTagLength = 50;

            var startIdx = text.IndexOf(start);
            while (startIdx >= 0)
            {
                var endIdx = text.IndexOf(end, startIdx + 1);
                if (endIdx < 0)
                {
                    break;
                }

                var inner = text.Substring(startIdx + 1, endIdx - startIdx - 1);
                // line breaks don't count, so CRLF and LF text get the same cap
                if (inner.Count(c => c != '\r' && c != '\n') <= maxTagLength &&
                    inner.IndexOf(start) < 0 &&
                    (inner.Contains('\n') || inner.Contains('\r')))
                {
                    // only the line break and the spaces around it - other whitespace (a non-breaking space) is part of the name
                    var joined = Regex.Replace(inner, @" *(?:\r\n|\r|\n)+ *", " ");
                    text = text.Substring(0, startIdx + 1) + joined + text.Substring(endIdx);
                    endIdx = startIdx + 1 + joined.Length;
                }

                startIdx = text.IndexOf(start, endIdx + 1);
            }

            return text;
        }

        public ActorConverterResult FixActors(Paragraph paragraph, char start, char end, int? changeCasing, SKColor? color)
        {
            var p = new Paragraph(paragraph, false);
            Paragraph nextParagraph = null;
            if (!ToSquare && !ToParentheses)
            {
                p.Text = JoinTagBrokenOverLineBreak(p.Text, start, end);
            }

            var lines = p.Text.SplitToLines();
            if (lines.Count > 2)
            {
                return new ActorConverterResult { Paragraph = paragraph, Skip = true };
            }

            // Bracket to bracket with the open bracket on line 1 and the close bracket on line 2: only
            // the brackets are swapped, whatever the length. The other conversions join a short pair
            // onto one line above and leave a longer one (a parenthetical remark) alone.
            if (lines.Count == 2 && (ToSquare || ToParentheses))
            {
                var line1StartIdx = lines[0].IndexOf(start);
                var line1EndIdx = lines[0].IndexOf(end);
                var line2StartIdx = lines[1].IndexOf(start);
                var line2EndIdx = lines[1].IndexOf(end);

                if (line1StartIdx != -1 && line1EndIdx == -1 && line2EndIdx != -1 && line2StartIdx == -1)
                {
                    var contentLine1 = lines[0].Substring(line1StartIdx + 1);
                    var contentLine2 = lines[1].Substring(0, line2EndIdx);
                    var actor = TrimActor(contentLine1.Trim() + " " + contentLine2.Trim());
                    var selected = IsActor(actor);

                    if (changeCasing.HasValue)
                    {
                        contentLine1 = SetCasing(_subtitleFormat, changeCasing, contentLine1);
                        contentLine2 = SetCasing(_subtitleFormat, changeCasing, contentLine2);
                    }

                    lines[0] = lines[0].Substring(0, line1StartIdx) + (ToSquare ? '[' : '(') + contentLine1;
                    lines[1] = contentLine2 + (ToSquare ? ']' : ')') + lines[1].Substring(line2EndIdx + 1);
                    p.Text = lines[0] + Environment.NewLine + lines[1];
                    return new ActorConverterResult { Paragraph = p, Selected = selected, Actors = new List<string> { actor } };
                }
            }

            var lineIdx = 0;
            p.Text = string.Empty;
            var selectFix = true;
            var actors = new List<string>();
            foreach (var line in lines)
            {
                var s = line;
                var startIdx = s.IndexOf(start);
                var endIdx = s.IndexOf(end);

                // A closing bracket before the opening one is not an actor - the line is kept as it
                // is. Giving up on the whole paragraph here dropped this line and every line after
                // it from the text.
                if (startIdx != -1 && endIdx > startIdx)
                {
                    var content = s.Substring(startIdx + 1, endIdx - startIdx - 1);
                    var actor = TrimActor(content);
                    actors.Add(actor);
                    // AND, not assignment: selectFix is declared outside the per-line loop, so a later line's valid speaker used to mask an earlier line whose "actor" was really a clock ("It's 12:30 now.") - pre-checking a fix that destroys text.
                    selectFix &= IsActor(actor);
                    if (ToSquare || ToParentheses)
                    {
                        // bracket to bracket only swaps the brackets - a trailing "--" or a lone quote is part of the text
                        actor = content.Trim(' ');
                    }

                    if (changeCasing.HasValue)
                    {
                        actor = SetCasing(_subtitleFormat, changeCasing, actor);
                    }

                    if (ToSquare)
                    {
                        actor = "[" + actor + "]";
                    }
                    else if (ToParentheses)
                    {
                        actor = "(" + actor + ")";
                    }
                    else if (ToColon)
                    {
                        actor = actor + ":";
                    }
                    else if (ToActor)
                    {
                        s = s.Substring(0, startIdx) + s.Substring(endIdx + 1).Trim();
                    }

                    if (color.HasValue && !ToActor)
                    {
                        actor = SetColor(_subtitleFormat, color.Value, actor);
                    }

                    if (ToSquare || ToParentheses || ToColon)
                    {
                        var rest = s.Substring(endIdx + 1).TrimStart(' ');
                        // no separator when nothing follows, or only a closing tag like </i>
                        var separator = rest.Length == 0 || rest.StartsWith("</", StringComparison.Ordinal) ? string.Empty : " ";
                        s = s.Substring(0, startIdx) + actor + separator + rest;
                    }

                    if (lineIdx == 0)
                    {
                        if (ToActor)
                        {
                            p.Actor = actor;
                        }

                        p.Text = s;
                    }
                    else if (lineIdx == 1 && ToActor)
                    {
                        if (string.IsNullOrEmpty(p.Actor))
                        {
                            // Only the second line names a speaker, so it belongs to this paragraph -
                            // splitting off a paragraph with no actor at all would leave the name
                            // nowhere (#14077).
                            p.Actor = actor;
                            p.Text = (p.Text + Environment.NewLine + s.Trim()).Trim();
                        }
                        else
                        {
                            nextParagraph = new Paragraph(p);
                            nextParagraph.Text = s.Trim();
                            nextParagraph.Actor = actor;
                        }
                    }
                    else if (lineIdx == 1)
                    {
                        p.Text += Environment.NewLine + s.Trim();
                    }

                }
                else
                {
                    p.Text = (p.Text + Environment.NewLine + s).Trim();
                }

                lineIdx++;
            }

            return new ActorConverterResult
            {
                Paragraph = p,
                NextParagraph = nextParagraph,
                Selected = selectFix,
                Actors = actors,
            };
        }

        private static string SetCasing(SubtitleFormat format, int? changeCasing, string actor)
        {
            switch (changeCasing.Value)
            {
                case NormalCase:
                    actor = actor.ToLower().CapitalizeFirstLetter();
                    break;
                case UpperCase:
                    actor = actor.ToUpper();
                    break;
                case LowerCase:
                    actor = actor.ToLower();
                    break;
                case ProperCase:
                    actor = actor.ToProperCase(format);
                    break;
            }

            return actor;
        }

        private static string SetColor(SubtitleFormat format, SKColor color, string actor)
        {
            if (format.FriendlyName == AdvancedSubStationAlpha.NameOfFormat)
            {
                actor = "{\\" + AdvancedSubStationAlpha.GetSsaColorStringForEvent(color, "c") + "}" + actor + "{\\c}";
            }
            else
            {
                actor = "<font color=\"" + Settings.Settings.ToHtml(color) + "\">" + actor + "</font>";
            }

            return actor;
        }

        private static readonly string[] CommonTitles = { "Mr.", "Mrs.", "Dr." };

        private bool IsActor(string s)
        {
            if (string.IsNullOrWhiteSpace(s))
            {
                return false;
            }

            var words = s.Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (words.Length == 0)
            {
                return false;
            }

            if (_nameListInclMulti.Contains(s))
            {
                return true;
            }

            foreach (var word in words)
            {
                if (word.Length < 2)
                {
                    return false;
                }

                if (CommonTitles.Contains(word))
                {
                    continue;
                }

                if (word.Any(c => char.IsDigit(c) || (!char.IsLetter(c) && c != '-' && c != '\'')))
                {
                    return false;
                }

                if (!_nameListInclMulti.Contains(word))
                {
                    return false;
                }
            }

            return true;
        }
    }
}
