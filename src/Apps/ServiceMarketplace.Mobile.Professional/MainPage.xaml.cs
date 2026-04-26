namespace ServiceMarketplace.Mobile.Professional;

public partial class MainPage : ContentPage
{
    public MainPage()
    {
        InitializeComponent();
        ApplyPlatformSafeArea();
    }

    private void ApplyPlatformSafeArea()
    {
#if ANDROID
        var context = Android.App.Application.Context;
        var resources = context?.Resources;
        var resourceId = resources?.GetIdentifier("status_bar_height", "dimen", "android") ?? 0;
        var topInsetPx = resourceId > 0
            ? resources!.GetDimensionPixelSize(resourceId)
            : (int)Math.Round((resources?.DisplayMetrics?.Density ?? 1f) * 24f);

        var topInsetDip = topInsetPx / (resources?.DisplayMetrics?.Density ?? 1f);

        Padding = new Thickness(0, topInsetDip, 0, 0);
        BackgroundColor = Color.FromArgb("#F9FAFB");
#endif
    }
}
