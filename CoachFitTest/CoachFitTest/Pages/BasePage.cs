namespace CoachFitTest.Pages;

/// <summary>Shared look for the four tab screens.</summary>
public class BasePage : ContentPage
{
    public BasePage()
    {
        BackgroundColor = Ui.PageBg;
        Shell.SetBackgroundColor(this, Ui.Primary);
        Shell.SetForegroundColor(this, Colors.White);
        Shell.SetTitleColor(this, Colors.White);
        Shell.SetTabBarBackgroundColor(this, Colors.White);
        Shell.SetTabBarForegroundColor(this, Ui.Primary);
        Shell.SetTabBarTitleColor(this, Ui.Primary);
        Shell.SetTabBarUnselectedColor(this, Ui.Muted);
    }
}
