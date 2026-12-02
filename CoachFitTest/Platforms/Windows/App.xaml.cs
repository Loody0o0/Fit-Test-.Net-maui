using Microsoft.UI.Xaml;

namespace CoachFitTest.WinUI
{
    /// <summary>The Windows desktop app entry point.</summary>
    public partial class App : MauiWinUIApplication
    {
        public App()
        {
            this.InitializeComponent();
        }

        protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();
    }
}
