using Android.App;
using Android.Content.PM;
using Android.OS;
using Android.Views;

namespace ServiceMarketplace.Mobile.Customer;

[Activity(Theme = "@style/Maui.SplashTheme", MainLauncher = true, ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
public class MainActivity : MauiAppCompatActivity
{
    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);

        ApplyMarketplaceEnergySystemBars();
        Window?.DecorView.Post(ApplyMarketplaceEnergySystemBars);
    }

    protected override void OnResume()
    {
        base.OnResume();
        ApplyMarketplaceEnergySystemBars();
    }

    private void ApplyMarketplaceEnergySystemBars()
    {
        var window = Window;
        if (window is null)
        {
            return;
        }

        var shellColor = Android.Graphics.Color.ParseColor("#111827");

#pragma warning disable CA1422 // System bar color setters are retained for pre-edge-to-edge MAUI shell compatibility.
        window.SetStatusBarColor(shellColor);
        window.SetNavigationBarColor(shellColor);
#pragma warning restore CA1422

        if (OperatingSystem.IsAndroidVersionAtLeast(30))
        {
            window.InsetsController?.SetSystemBarsAppearance(
                0,
                (int)(WindowInsetsControllerAppearance.LightStatusBars | WindowInsetsControllerAppearance.LightNavigationBars));

            return;
        }

        var decorView = window.DecorView;
        if (decorView is null)
        {
            return;
        }

        if (OperatingSystem.IsAndroidVersionAtLeast(26))
        {
#pragma warning disable CA1422 // Legacy system UI flags are only used below Android 30.
            decorView.SystemUiFlags &= ~(SystemUiFlags.LightStatusBar | SystemUiFlags.LightNavigationBar);
#pragma warning restore CA1422
        }
        else if (OperatingSystem.IsAndroidVersionAtLeast(23))
        {
#pragma warning disable CA1422 // Legacy system UI flags are only used below Android 30.
            decorView.SystemUiFlags &= ~SystemUiFlags.LightStatusBar;
#pragma warning restore CA1422
        }
    }
}
