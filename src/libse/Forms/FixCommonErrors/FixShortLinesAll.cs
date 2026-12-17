using Nikse.SubtitleEdit.Core.Common;
using Nikse.SubtitleEdit.Core.Interfaces;
using System;

namespace Nikse.SubtitleEdit.Core.Forms.FixCommonErrors
{
    public class FixShortLinesAll : IFixCommonError
    {
        public static class Language
        {
            public static string MergeShortLineAll { get; set; } = "Remove line break (all except dialogs)";
            public static string RemoveLineBreaks { get; set; } = "Remove line breaks in short texts with only one sentence";
        }

        /// <summary>
        /// Dialog (or lyrics sung by different singers): every line starts with a dialog hyphen.
        /// Unlike <see cref="DialogSplitMerge.IsDialog"/>, the lines need no sentence ending.
        /// </summary>
        internal static bool IsHyphenDialog(string text)
        {
            var lines = text.SplitToLines();
            if (lines.Count < 2)
            {
                return false;
            }

            foreach (var line in lines)
            {
                var trimmed = line.Trim();
                if (!HtmlUtil.RemoveHtmlTags(trimmed, true).TrimStart().StartsWith('-'))
                {
                    return false;
                }
            }

            return true;
        }

        public void Fix(Subtitle subtitle, IFixCallbacks callbacks)
        {
            var fixAction = Language.MergeShortLineAll;
            var noOfShortLines = 0;

            // see: https://github.com/SubtitleEdit/subtitleedit/issues/7356
            var autoBreakDashEarly = Configuration.Settings.Tools.AutoBreakDashEarly;
            Configuration.Settings.Tools.AutoBreakDashEarly = true;
            try
            {
                foreach (var p in subtitle.Paragraphs)
                {
                    if (!callbacks.AllowFix(p, fixAction))
                    {
                        continue;
                    }

                    var s = HtmlUtil.RemoveHtmlTags(p.Text, true);
                    if (!s.Contains(Environment.NewLine) || s.Replace(Environment.NewLine, " ").Replace("  ", " ").CountCharacters(false) >= Configuration.Settings.General.MergeLinesShorterThan)
                    {
                        continue;
                    }

                    // song lyrics: keep each lyric line on its own line
                    if (s.Contains('♪') || s.Contains('♫'))
                    {
                        continue;
                    }

                    if (IsHyphenDialog(p.Text))
                    {
                        continue;
                    }

                    s = Utilities.AutoBreakLine(p.Text, callbacks.Language);
                    if (s != p.Text)
                    {
                        var oldCurrent = p.Text;
                        p.Text = s;
                        noOfShortLines++;
                        callbacks.AddFixToListView(p, fixAction, oldCurrent, p.Text);
                    }
                }
            }
            finally
            {
                // restore the state
                Configuration.Settings.Tools.AutoBreakDashEarly = autoBreakDashEarly;
            }

            callbacks.UpdateFixStatus(noOfShortLines, Language.RemoveLineBreaks);
        }
    }
}
