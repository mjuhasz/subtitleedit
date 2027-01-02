using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using Nikse.SubtitleEdit;
using Nikse.SubtitleEdit.Controls.VideoPlayer;
using Nikse.SubtitleEdit.Core.Common;
using Nikse.SubtitleEdit.Core.SubtitleFormats;
using Nikse.SubtitleEdit.Features.Main;
using Nikse.SubtitleEdit.Logic;
using Nikse.SubtitleEdit.Logic.Config;
using Nikse.SubtitleEdit.Logic.VideoPlayers;
using Nikse.SubtitleEdit.Logic.VideoPlayers.LibMpvDynamic;

namespace UITests.Features.Main;

/// <summary>
/// With "Snap to frames" on, the timing shortcuts must leave cue times that are still on a frame after
/// saving and reloading. Fractions of a video position were cut off when saved, and a frame step was a
/// flat 42 ms at 23.976 fps, so "Beautify time codes" kept finding cues that were 1-3 ms off.
/// </summary>
public class CueTimesOnFrameTests : IDisposable
{
    private const double Fps = 23.976;
    private const double FrameMs = 1001 / 24.0;

    private readonly SettingsScope _settings = new(
        "General.CurrentFrameRate", "General.UseFrameMode", "General.SubtitleMinimumDisplayMilliseconds",
        "General.MinimumBetweenLines.Milliseconds", "Waveform.SnapToFrames");
    private readonly double _coreFrameRate = Configuration.Settings.General.CurrentFrameRate;
    private readonly FakeVideoPlayer _player = new();
    private readonly Window _window;
    private readonly MainViewModel _vm;

    public CueTimesOnFrameTests()
    {
        Se.Settings.General.CurrentFrameRate = Fps;
        Configuration.Settings.General.CurrentFrameRate = Fps;
        Se.Settings.General.UseFrameMode = false;
        Se.Settings.General.SubtitleMinimumDisplayMilliseconds = 833;
        Se.Settings.General.MinimumBetweenLines.Milliseconds = 83;
        Se.Settings.Waveform.SnapToFrames = true;

        var services = new ServiceCollection();
        services.AddSubtitleEditServices();
        Locator.Services = services.BuildServiceProvider();
        _window = new Window { Width = 1400, Height = 900 };
        MainView.NextHostWindow = _window;
        var view = new MainView();
        _window.Content = view;
        _window.Show();
        Dispatcher.UIThread.RunJobs();
        _vm = (MainViewModel)view.DataContext!;
        _window.SuppressSaveChangesPromptOnClose(_vm);
        _vm.VideoPlayerControl = new VideoPlayerControl(_player)
        {
            Duration = 600, // or the bound position slider clamps every seek
        };
    }

    public void Dispose()
    {
        _vm.VideoPlayerControl = null; // see PlayheadFrameStepTests
        _window.Close();
        Configuration.Settings.General.CurrentFrameRate = _coreFrameRate;
        _settings.Dispose();
    }

    private static double Frame(int frame) => Math.Round(frame * FrameMs, MidpointRounding.AwayFromZero);

    private void SetLines(params (int Start, int End)[] frames)
    {
        _vm.Subtitles.Clear();
        foreach (var (start, end) in frames)
        {
            _vm.Subtitles.Add(new SubtitleLineViewModel(new Paragraph("One two three. Four five six.", Frame(start), Frame(end)), null!));
        }

        Dispatcher.UIThread.RunJobs();
    }

    private void Select(int index)
    {
        _vm.SelectedSubtitle = _vm.Subtitles[index];
        _vm.SelectedSubtitleIndex = index;
        Dispatcher.UIThread.RunJobs();
    }

    private void Seek(double milliseconds)
    {
        _player.Position = milliseconds / 1000;
        _vm.VideoPlayerControl!.Position = milliseconds / 1000;
    }

    /// <summary>The times as they come back from a saved file, as frame numbers; fails for a time that is off its frame.</summary>
    private List<(int Start, int End)> SavedFrames()
    {
        var subtitle = new Subtitle();
        foreach (var line in _vm.Subtitles)
        {
            subtitle.Paragraphs.Add(line.ToParagraph());
        }

        var saved = new Subtitle();
        new SubRip().LoadSubtitle(saved, new SubRip().ToText(subtitle, string.Empty).SplitToLines(), string.Empty);
        return saved.Paragraphs.Select(p => (ToFrame(p.StartTime), ToFrame(p.EndTime))).ToList();

        static int ToFrame(TimeCode time)
        {
            Assert.True(FrameGridSnap.IsOnFrame(time.TotalMilliseconds, Fps), $"{time} is not on a frame");
            return SubtitleFormat.MillisecondsToFrames(time.TotalMilliseconds, Fps);
        }
    }

    [AvaloniaTheory]
    [InlineData(0)]
    [InlineData(15)] // paused between two frames, or still playing
    [InlineData(-15)]
    public void SetStartAndSetEnd_LandOnTheFrame(double offFrameMs)
    {
        for (var frame = 1000; frame < 1024; frame++)
        {
            SetLines((frame - 20, frame + 100));
            Select(0);

            Seek(frame * FrameMs + offFrameMs);
            _vm.WaveformSetStartCommand.Execute(null);
            Seek((frame + 61) * FrameMs + offFrameMs);
            _vm.WaveformSetEndCommand.Execute(null);

            Assert.Equal([(frame, frame + 61)], SavedFrames());
        }
    }

    [AvaloniaFact]
    public void SetStart_WithoutSnapToFrames_KeepsThePositionInWholeMilliseconds()
    {
        Se.Settings.Waveform.SnapToFrames = false;
        SetLines((980, 1100));
        Select(0);

        Seek(41720.7);
        _vm.WaveformSetStartCommand.Execute(null);

        Assert.Equal(41721, _vm.Subtitles[0].StartTime.TotalMilliseconds);
    }

    [AvaloniaFact]
    public void SplitAtVideoAndTextBoxPosition_LandsOnTheFrames()
    {
        for (var frame = 1000; frame < 1024; frame++)
        {
            SetLines((frame, frame + 110));
            Select(0);
            _vm.EditTextBox.SelectionStart = 14;
            Seek((frame + 50) * FrameMs);

            _vm.SplitAtVideoPositionAndTextBoxCursorPositionCommand.Execute(null);

            Assert.Equal([(frame, frame + 48), (frame + 50, frame + 110)], SavedFrames());
        }
    }

    [AvaloniaTheory]
    [InlineData(1)]
    [InlineData(3)]
    [InlineData(10)]
    public void MoveOneFrameKeepGap_Repeated_StaysOnTheFrames(int presses)
    {
        for (var frame = 1000; frame < 1024; frame++)
        {
            SetLines((frame, frame + 70), (frame + 72, frame + 150));

            Select(1);
            Press(_vm.MoveStartOneFrameBackKeepGapPrevCommand, presses);
            Assert.Equal([(frame, frame + 70 - presses), (frame + 72 - presses, frame + 150)], SavedFrames());
            Press(_vm.MoveStartOneFrameForwardKeepGapPrevCommand, presses * 2);
            Assert.Equal([(frame, frame + 70 + presses), (frame + 72 + presses, frame + 150)], SavedFrames());

            Select(0);
            Press(_vm.MoveEndOneFrameBackKeepGapNextCommand, presses);
            Assert.Equal([(frame, frame + 70), (frame + 72, frame + 150)], SavedFrames());
            Press(_vm.MoveEndOneFrameForwardKeepGapNextCommand, presses);
            Assert.Equal([(frame, frame + 70 + presses), (frame + 72 + presses, frame + 150)], SavedFrames());
        }
    }

    private static void Press(IRelayCommand command, int times)
    {
        for (var i = 0; i < times; i++)
        {
            command.Execute(null);
        }
    }

    private sealed class FakeVideoPlayer : IVideoPlayer
    {
        public string Name => "fake";
        public string FileName { get; private set; } = string.Empty;

        public bool CanLoad() => true;

        public Task LoadFile(string fileName, double startPositionSeconds = 0)
        {
            FileName = fileName;
            Position = startPositionSeconds;
            return Task.CompletedTask;
        }

        public void CloseFile() => FileName = string.Empty;

        public void Play() => IsPlaying = true;

        public void PlayOrPause() => IsPlaying = !IsPlaying;

        public void Pause() => IsPlaying = false;

        public void Stop() => IsPlaying = false;

        public AudioTrackInfo? ToggleAudioTrack() => null;

        public bool IsPlaying { get; set; }
        public bool IsPaused => !IsPlaying;
        public double Position { get; set; }
        public double Duration => 600;
        public int VolumeMaximum => 100;
        public double Volume { get; set; } = 50;
        public double Speed { get; set; } = 1.0;
    }
}
