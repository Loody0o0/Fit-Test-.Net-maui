using CoachFitTest.Pages;

namespace CoachFitTest;

/// <summary>The bottom tab bar: Results, Students, Tests, Timer.</summary>
public class AppShell : Shell
{
    public AppShell()
    {
        FlyoutBehavior = FlyoutBehavior.Disabled;

        Shell.SetBackgroundColor(this, Ui.Primary);
        Shell.SetForegroundColor(this, Colors.White);
        Shell.SetTitleColor(this, Colors.White);
        Shell.SetTabBarBackgroundColor(this, Colors.White);
        Shell.SetTabBarForegroundColor(this, Ui.Primary);
        Shell.SetTabBarTitleColor(this, Ui.Primary);
        Shell.SetTabBarUnselectedColor(this, Ui.Muted);

        var tabs = new TabBar();
        tabs.Items.Add(MakeTab("Results", "tab_results.png", "results", () => new ResultsPage()));
        tabs.Items.Add(MakeTab("Saved", "tab_saved.png", "saved", () => new SavedTablesPage()));
        tabs.Items.Add(MakeTab("Students", "tab_students.png", "students", () => new StudentsPage()));
        tabs.Items.Add(MakeTab("Tests", "tab_tests.png", "tests", () => new TestsPage()));
        tabs.Items.Add(MakeTab("Timer", "tab_timer.png", "timer", () => new TimerPage()));
        Items.Add(tabs);
    }

    static Tab MakeTab(string title, string icon, string route, Func<Page> createPage)
    {
        var tab = new Tab { Title = title, Icon = icon };
        tab.Items.Add(new ShellContent
        {
            Title = title,
            Route = route,
            ContentTemplate = new DataTemplate(() => createPage()),
        });
        return tab;
    }
}
