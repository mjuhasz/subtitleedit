using Nikse.SubtitleEdit.Core.SubtitleFormats;
using System;

namespace Nikse.SubtitleEdit.Logic;

/// <summary>
/// Snaps subtitle times to the frame grid that libse (and Beautify time codes) use: frame number
/// times the exact frame duration - 24000/1001 for 23.976, the whole-number rate in SMPTE timing.
/// "1000 / 23.976" drifts from that grid by a few ms over a feature film, so every time code ended
/// up "snapped". A time within half a millisecond of its frame is already on it (subtitle times are
/// whole ms, and frame 1596 at 23.976 is 66566.5 ms), so it is left as it is.
/// The grid starts at <c>offsetMs</c>, the video's first frame on the player's timeline (#17149);
/// nothing is shown before it, so times before it go to the first frame.
/// </summary>
internal static class FrameGridSnap
{
    /// <summary>
    /// Length of one frame in seconds on the exact grid, for turning a frame number or a frame step
    /// into a video position. "1 / 23.976" runs 1 ms late per 1000 s, which past about 80 minutes
    /// is more than mpv's 5 ms seek tolerance, so a seek to a frame showed the one after it.
    /// </summary>
    public static double FrameDurationSeconds(double frameRate) =>
        1.0 / SubtitleFormat.GetTimeCodeFrameRate(frameRate);

    public static bool IsOnFrame(double milliseconds, double frameRate, double offsetMs = 0) =>
        Snap(milliseconds, frameRate, offsetMs) == milliseconds;

    /// <summary>
    /// <paramref name="milliseconds"/> unchanged when it is already on a frame, otherwise the
    /// nearest frame's time in whole milliseconds.
    /// </summary>
    public static double Snap(double milliseconds, double frameRate, double offsetMs = 0)
    {
        var offset = NormalizeOffset(offsetMs);
        return SubtitleFormat.SnapToFrame(FrameOf(milliseconds, frameRate, offset), frameRate, milliseconds, offset);
    }

    /// <summary>
    /// A relative step preserves an off-grid cue's displacement. Subtract the two rounded
    /// boundaries so repeated steps alternate between 41 and 42 ms at 23.976 fps.
    /// </summary>
    internal static int StepMilliseconds(double milliseconds, int frames, double frameRate, double offsetMs = 0)
    {
        var duration = 1000.0 / SubtitleFormat.GetTimeCodeFrameRate(frameRate);
        var position = milliseconds - NormalizeOffset(offsetMs);
        var frame = Math.Round(position / duration, MidpointRounding.AwayFromZero);
        var from = Math.Round(frame * duration, MidpointRounding.AwayFromZero);
        var to = Math.Round((frame + frames) * duration, MidpointRounding.AwayFromZero);
        // Both whole-ms representations at a half millisecond belong to the same frame.
        if (IsOnFrame(milliseconds, frameRate, offsetMs))
        {
            from = Math.Round(position, MidpointRounding.AwayFromZero);
        }

        return (int)(to - from);
    }

    /// <summary>
    /// Snaps both ends of a cue. Snapping can collapse start and end to the same frame (or invert
    /// them) for sub-frame durations; the cue is then kept one frame long.
    /// </summary>
    public static (double StartMs, double EndMs) SnapCue(double startMs, double endMs, double frameRate, double offsetMs = 0)
    {
        var offset = NormalizeOffset(offsetMs);
        var startFrame = FrameOf(startMs, frameRate, offset);
        var endFrame = Math.Max(startFrame + 1, FrameOf(endMs, frameRate, offset));
        return (SubtitleFormat.SnapToFrame(startFrame, frameRate, startMs, offset),
                SubtitleFormat.SnapToFrame(endFrame, frameRate, endMs, offset));
    }

    /// <summary>
    /// Puts the inner cue boundaries of a split on the frame grid, in whole milliseconds. A split
    /// leaves fractions (video position 1540580.708) and millisecond gaps (start - 83), which are
    /// truncated when saved and then "snapped" by 1 ms by Beautify time codes. The anchor is the
    /// boundary the user placed - the first half's end for <paramref name="anchorOnEnd"/>, else the
    /// second half's start - and the other one keeps the split's gap from it.
    /// </summary>
    public static (double FirstEndMs, double SecondStartMs) SnapSplit(
        double firstEndMs, double secondStartMs, bool anchorOnEnd, double frameRate, double offsetMs = 0)
    {
        double ToGrid(double ms) => Snap(Math.Round(ms, MidpointRounding.AwayFromZero), frameRate, offsetMs);

        var gapMs = secondStartMs - firstEndMs;
        if (anchorOnEnd)
        {
            var end = ToGrid(firstEndMs);
            return (end, ToGrid(end + gapMs));
        }

        var start = ToGrid(secondStartMs);
        return (ToGrid(start - gapMs), start);
    }

    private static int FrameOf(double milliseconds, double frameRate, double offset) =>
        Math.Max(0, SubtitleFormat.MillisecondsToFrames(milliseconds - offset, frameRate));

    private static double NormalizeOffset(double offsetMs) =>
        offsetMs > 0 && double.IsFinite(offsetMs) ? offsetMs : 0;
}
