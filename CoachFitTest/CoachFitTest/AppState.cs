namespace CoachFitTest;

/// <summary>Things shared between screens while the app is open.</summary>
public static class AppState
{
    public static DateTime ThisMonth => new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);

    /// <summary>The month shown on the Results screen.</summary>
    public static DateTime SelectedMonth { get; set; } = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
}
