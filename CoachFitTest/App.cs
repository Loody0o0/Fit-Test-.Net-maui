namespace CoachFitTest;

public class App : Application
{
    public App()
    {
        // Always use the light look so the score colors stay easy to read.
        UserAppTheme = AppTheme.Light;
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        var window = new Window(new AppShell())
        {
            Title = "Coach Fit Test",
        };
#if WINDOWS
        // A comfortable size for the desktop app.
        window.Width = 1150;
        window.Height = 820;
        window.MinimumWidth = 700;
        window.MinimumHeight = 560;
#endif
        return window;
    }
}
