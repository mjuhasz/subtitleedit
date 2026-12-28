using Nikse.SubtitleEdit.Core.Common;
using Nikse.SubtitleEdit.Core.Interfaces;
using System;
using System.Text;
using System.Text.RegularExpressions;

namespace Nikse.SubtitleEdit.Core.Forms.FixCommonErrors
{
    public class FixUnneededPeriods : IFixCommonError
    {
        public static class Language
        {
            public static string UnneededPeriod { get; set; } = "Unneeded period";
            public static string RemoveUnneededPeriods { get; set; } = "Remove unneeded periods";
        }

        private static readonly Regex SpacedEllipses = new Regex(@"(…|\.\.\.)(?: +(?:…|\.\.\.))+", RegexOptions.Compiled);

        public void Fix(Subtitle subtitle, IFixCallbacks callbacks)
        {
            var fixAction = Language.UnneededPeriod;
            var removedCount = 0;
            for (var i = 0; i < subtitle.Paragraphs.Count; i++)
            {
                var p = subtitle.Paragraphs[i];
                if (callbacks.AllowFix(p, fixAction))
                {
                    // Returns processed text.
                    var procText = RemoveDotAfterPunctuation(p.Text);

                    if (callbacks.Language == "zh")
                    {
                        while (procText.Contains(".......", StringComparison.Ordinal))
                        {
                            procText = procText.Replace(".......", "......");
                        }
                    }
                    else
                    {
                        while (procText.Contains("....", StringComparison.Ordinal))
                        {
                            procText = procText.Replace("....", "...");
                        }

                        while (procText.Contains("……", StringComparison.Ordinal))
                        {
                            procText = procText.Replace("……", "…");
                        }

                        while (procText.Contains(".…", StringComparison.Ordinal))
                        {
                            procText = procText.Replace(".…", "…");
                        }

                        while (procText.Contains("….", StringComparison.Ordinal))
                        {
                            procText = procText.Replace("….", "…");
                        }

                        procText = MergeSpacedEllipses(procText);
                    }

                    var l = callbacks.Language;
                    if (procText.Contains('.') && LanguageAutoDetect.IsLanguageWithoutPeriods(l))
                    {
                        var sb = new StringBuilder();
                        foreach (var line in procText.SplitToLines())
                        {
                            var s = line;
                            if (s.EndsWith('.') && !s.EndsWith("..", StringComparison.Ordinal))
                            {
                                s = s.TrimEnd('.');
                            }
                            else if (s.EndsWith(".</i>", StringComparison.Ordinal) && !s.EndsWith("..</i>", StringComparison.Ordinal))
                            {
                                s = s.Remove(s.Length - 5, 1);
                            }

                            sb.AppendLine(s);
                        }

                        procText = sb.ToString().TrimEnd();
                    }

                    var diff = p.Text.Length - procText.Length;
                    if (diff != 0)
                    {
                        // Calculate total removed dots.
                        removedCount += Math.Abs(diff);
                        callbacks.AddFixToListView(p, fixAction, p.Text, procText);
                        p.Text = procText;
                    }
                }
            }

            callbacks.UpdateFixStatus(removedCount, Language.RemoveUnneededPeriods);
        }

        /// <summary>
        /// Merges ellipses separated only by spaces, e.g. left behind when an SDH cue between them is removed:
        /// "but… …why" => "but… why". Line breaks are never crossed.
        /// </summary>
        private static string MergeSpacedEllipses(string input)
        {
            return SpacedEllipses.Replace(input, match =>
            {
                var ellipsis = match.Groups[1].Value;
                var before = match.Index > 0 ? input[match.Index - 1] : '\n';
                var end = match.Index + match.Length;
                var isBetweenWords = (char.IsLetterOrDigit(before) || ",\"'?!)]".IndexOf(before) >= 0) &&
                                     StartsWord(input, end);
                return isBetweenWords ? ellipsis + " " : ellipsis;
            });
        }

        private static bool StartsWord(string input, int index)
        {
            // skip opening tags, quotes, brackets and inverted punctuation
            while (index < input.Length)
            {
                if (input[index] == '<' && index + 1 < input.Length && input[index + 1] != '/' && input.IndexOf('>', index) > 0)
                {
                    index = input.IndexOf('>', index) + 1;
                }
                else if ("\"'([¿¡".IndexOf(input[index]) >= 0)
                {
                    index++;
                }
                else
                {
                    return char.IsLetterOrDigit(input[index]);
                }
            }

            return false;
        }

        public static string RemoveDotAfterPunctuation(string input)
        {
            for (var i = input.Length - 1; i > 0; i--)
            {
                // Expecting pre characters: [?!]
                if (input[i] == '.' && (input[i - 1] == '?' || input[i - 1] == '!'))
                {
                    var j = i;
                    // Fix recursive dot after ?/!
                    while (j + 1 < input.Length && input[j + 1] == '.')
                    {
                        j++;
                    }

                    // Expecting post characters: [\r\n ]
                    if (j + 1 == input.Length || input[j + 1] == ' ' || input[j + 1] == '\r' || input[j + 1] == '\n')
                    {
                        input = input.Remove(i, j - i + 1);
                    }
                }
            }

            return input;
        }
    }
}
