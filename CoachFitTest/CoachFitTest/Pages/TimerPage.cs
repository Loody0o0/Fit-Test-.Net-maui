using CoachFitTest.Services;
using Microsoft.Maui.Devices;
using Microsoft.Maui.Dispatching;

namespace CoachFitTest.Pages;

/// <summary>Countdown timer. 1 minute by default; the coach can set 1 to 60 minutes.</summary>
public class TimerPage : BasePage
{
    readonly Label _timeLabel;
    readonly Label _statusLabel;
    readonly Label _durationLabel;
    readonly ProgressBar _progress;
    readonly Border _ring;
    readonly Button _startButton;
    readonly Button _minusButton;
    readonly Button _plusButton;
    readonly Switch _soundSwitch;

    IDispatcherTimer? _timer;
    TimeSpan _duration;
    TimeSpan _remaining;
    DateTime _endUtc;
    bool _running;
    bool _finished;
    int _lastSecond = -1;

    public TimerPage()
    {
        Title = "Timer";

        _duration = TimeSpan.FromMinutes(Math.Clamp(DataStore.Data.TimerMinutes, 1, 60));
        _remaining = _duration;

        // ----- big clock -----
        _timeLabel = Ui.Lbl("1:00", 72, true, Ui.Primary);
        _timeLabel.HorizontalTextAlignment = TextAlignment.Center;
        _statusLabel = Ui.Lbl("Ready", 18, true, Ui.Muted);
        _statusLabel.HorizontalTextAlignment = TextAlignment.Center;

        _ring = new Border
        {
            WidthRequest = 260,
            HeightRequest = 260,
            HorizontalOptions = LayoutOptions.Center,
            StrokeShape = Ui.Round(130),
            Stroke = new SolidColorBrush(Ui.Primary),
            StrokeThickness = 10,
            BackgroundColor = Colors.White,
            Content = new VerticalStackLayout
            {
                Spacing = 2,
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center,
                Children = { _timeLabel, _statusLabel },
            },
        };

        _progress = new ProgressBar { Progress = 1, ProgressColor = Ui.Primary, HeightRequest = 10 };

        // ----- start / reset -----
        _startButton = Ui.Btn("START", Ui.Good, Colors.White, 20);
        _startButton.HeightRequest = 60;
        _startButton.Clicked += (s, e) => StartOrPause();

        var resetButton = Ui.OutlineBtn("RESET", Ui.Primary);
        resetButton.HeightRequest = 60;
        resetButton.FontSize = 20;
        resetButton.Clicked += (s, e) => Reset();

        var controls = new Grid
        {
            ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Star) },
            ColumnSpacing = 12,
        };
        controls.Add(_startButton, 0, 0);
        controls.Add(resetButton, 1, 0);

        // ----- timer length -----
        _minusButton = Ui.Btn("−", Ui.PrimaryLight, Ui.Primary, 24);
        _minusButton.WidthRequest = 64;
        _minusButton.Clicked += (s, e) => ChangeMinutes(-1);
        _plusButton = Ui.Btn("+", Ui.PrimaryLight, Ui.Primary, 24);
        _plusButton.WidthRequest = 64;
        _plusButton.Clicked += (s, e) => ChangeMinutes(1);

        _durationLabel = Ui.Lbl(string.Empty, 22, true);
        _durationLabel.HorizontalTextAlignment = TextAlignment.Center;
        _durationLabel.VerticalTextAlignment = TextAlignment.Center;

        var lengthRow = new Grid
        {
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Auto),
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto),
            },
            ColumnSpacing = 10,
        };
        lengthRow.Add(_minusButton, 0, 0);
        lengthRow.Add(_durationLabel, 1, 0);
        lengthRow.Add(_plusButton, 2, 0);

        var lengthCard = Ui.Card(new VerticalStackLayout
        {
            Spacing = 8,
            Children = { Ui.Lbl("Timer length", 16, true), lengthRow },
        });

        // ----- sound -----
        _soundSwitch = new Switch
        {
            IsToggled = DataStore.Data.TimerSound,
            OnColor = Ui.Accent,
            VerticalOptions = LayoutOptions.Center,
        };
        _soundSwitch.Toggled += (s, e) =>
        {
            DataStore.Data.TimerSound = e.Value;
            DataStore.Save();
        };
        var soundText = new VerticalStackLayout
        {
            Spacing = 2,
            VerticalOptions = LayoutOptions.Center,
            Children =
            {
                Ui.Lbl("Beep sounds", 16, true),
                Ui.Lbl("Beeps at 3, 2, 1 and a long beep when time is up. The phone also vibrates.", 12, false, Ui.Muted),
            },
        };
        var soundRow = new Grid
        {
            ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) },
            ColumnSpacing = 8,
        };
        soundRow.Add(soundText, 0, 0);
        soundRow.Add(_soundSwitch, 1, 0);

        Content = new ScrollView
        {
            Content = new VerticalStackLayout
            {
                Padding = new Thickness(16, 20, 16, 24),
                Spacing = 18,
                Children = { _ring, _progress, controls, lengthCard, Ui.Card(soundRow) },
            },
        };

        UpdateUi();
    }

    bool SoundOn => DataStore.Data.TimerSound;

    void StartOrPause()
    {
        if (_running) Pause();
        else Start();
    }

    void Start()
    {
        if (_finished || _remaining <= TimeSpan.Zero)
        {
            _remaining = _duration;
        }
        _finished = false;
        _endUtc = DateTime.UtcNow + _remaining;
        _running = true;
        _lastSecond = -1;

        if (_timer == null)
        {
            _timer = Dispatcher.CreateTimer();
            _timer.Interval = TimeSpan.FromMilliseconds(100);
            _timer.IsRepeating = true;
            _timer.Tick += OnTick;
        }
        _timer.Start();

        KeepScreenOn(true);
        if (SoundOn) Beeper.Short();
        UpdateUi();
    }

    void Pause()
    {
        _remaining = _endUtc - DateTime.UtcNow;
        if (_remaining < TimeSpan.Zero) _remaining = TimeSpan.Zero;
        _running = false;
        _timer?.Stop();
        KeepScreenOn(false);
        UpdateUi();
    }

    void Reset()
    {
        _running = false;
        _finished = false;
        _timer?.Stop();
        _remaining = _duration;
        KeepScreenOn(false);
        UpdateUi();
    }

    void Finish()
    {
        _running = false;
        _finished = true;
        _timer?.Stop();
        _remaining = TimeSpan.Zero;
        KeepScreenOn(false);
        if (SoundOn) Beeper.Long();
        Vibrate(TimeSpan.FromMilliseconds(900));
        UpdateUi();
    }

    void OnTick(object? sender, EventArgs e)
    {
        if (!_running) return;

        var left = _endUtc - DateTime.UtcNow;
        if (left <= TimeSpan.Zero)
        {
            Finish();
            return;
        }

        _remaining = left;
        int seconds = (int)Math.Ceiling(left.TotalSeconds);
        if (seconds != _lastSecond)
        {
            _lastSecond = seconds;
            if (seconds <= 3)
            {
                if (SoundOn) Beeper.Short();
                Vibrate(TimeSpan.FromMilliseconds(120));
            }
        }
        UpdateUi();
    }

    void ChangeMinutes(int delta)
    {
        if (_running) return;
        int minutes = Math.Clamp((int)Math.Round(_duration.TotalMinutes) + delta, 1, 60);
        _duration = TimeSpan.FromMinutes(minutes);
        _remaining = _duration;
        _finished = false;
        DataStore.Data.TimerMinutes = minutes;
        DataStore.Save();
        UpdateUi();
    }

    void UpdateUi()
    {
        int seconds = (int)Math.Ceiling(Math.Max(0, _remaining.TotalSeconds));
        _timeLabel.Text = $"{seconds / 60}:{seconds % 60:00}";

        _progress.Progress = _duration.TotalSeconds > 0
            ? Math.Clamp(_remaining.TotalSeconds / _duration.TotalSeconds, 0, 1)
            : 0;

        bool lastTenSeconds = _running && seconds <= 10;
        var color = _finished ? Ui.Danger : lastTenSeconds ? Ui.Accent : Ui.Primary;
        _timeLabel.TextColor = color;
        _progress.ProgressColor = color;
        _ring.Stroke = new SolidColorBrush(color);

        bool paused = !_running && !_finished && _remaining < _duration && _remaining > TimeSpan.Zero;

        if (_finished) _statusLabel.Text = "TIME!";
        else if (_running) _statusLabel.Text = "GO!";
        else if (paused) _statusLabel.Text = "Paused";
        else _statusLabel.Text = "Ready";
        _statusLabel.TextColor = _finished ? Ui.Danger : Ui.Muted;

        _startButton.Text = _running ? "PAUSE" : paused ? "RESUME" : "START";
        _startButton.BackgroundColor = _running ? Ui.Accent : Ui.Good;

        _minusButton.IsEnabled = !_running;
        _plusButton.IsEnabled = !_running;
        int minutesSet = (int)Math.Round(_duration.TotalMinutes);
        _durationLabel.Text = minutesSet == 1 ? "1 minute" : $"{minutesSet} minutes";
    }

    static void KeepScreenOn(bool on)
    {
        try { DeviceDisplay.Current.KeepScreenOn = on; }
        catch (Exception ex) { System.Diagnostics.Debug.WriteLine(ex); }
    }

    static void Vibrate(TimeSpan length)
    {
        try
        {
            Vibration.Default.Vibrate(length);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(ex);
        }
    }
}
