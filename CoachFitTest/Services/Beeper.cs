namespace CoachFitTest.Services;

/// <summary>Short and long beeps for the timer (phone: alarm sound channel, PC: speaker beep).</summary>
public static class Beeper
{
#if ANDROID
    static global::Android.Media.ToneGenerator? _tone;
#endif

    public static void Short() => Play(false);

    public static void Long() => Play(true);

    static void Play(bool isLong)
    {
#if ANDROID
        try
        {
            _tone ??= new global::Android.Media.ToneGenerator(global::Android.Media.Stream.Alarm, 100);
            _tone.StartTone(
                isLong ? global::Android.Media.Tone.CdmaAlertCallGuard : global::Android.Media.Tone.PropBeep,
                isLong ? 1500 : 200);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(ex);
        }
#elif WINDOWS
        // Console.Beep waits until the sound ends, so play it in the background.
        Task.Run(() =>
        {
            try { Console.Beep(isLong ? 880 : 1320, isLong ? 1500 : 200); }
            catch (Exception ex) { System.Diagnostics.Debug.WriteLine(ex); }
        });
#endif
    }
}
