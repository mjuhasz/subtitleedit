using Nikse.SubtitleEdit.Core.Forms.FixCommonErrors;
using Nikse.SubtitleEdit.Features.Tools.FixCommonErrors;

namespace UITests.Features.Tools.FixCommonErrors;

/// <summary>
/// Rules run in the order MakeRules defines. The Ellipsis style rule must run after the rules
/// that write "..." (Fix double dash, Fix continuation style), or their dots stay in the text.
/// </summary>
public class FixCommonErrorsRuleOrderTests
{
    private static int IndexOf(List<FixRuleDisplayItem> rules, string name) =>
        rules.FindIndex(r => r.FixCommonErrorFunctionName == name);

    [Theory]
    [InlineData(nameof(FixDoubleDash))]
    [InlineData(nameof(FixContinuationStyle))]
    [InlineData(nameof(FixUnneededPeriods))]
    public void EllipsisStyle_RunsAfterRulesThatWriteThreeDots(string earlierRule)
    {
        var rules = FixCommonErrorsViewModel.MakeRules();
        var ellipsis = IndexOf(rules, nameof(FixEllipsisStyle));
        var earlier = IndexOf(rules, earlierRule);

        Assert.True(ellipsis >= 0 && earlier >= 0);
        Assert.True(ellipsis > earlier, $"{nameof(FixEllipsisStyle)} (#{ellipsis}) must run after {earlierRule} (#{earlier})");
    }
}
