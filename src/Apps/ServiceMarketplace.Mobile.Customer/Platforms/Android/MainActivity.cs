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
        Window?.SetStatusBarColor(Android.Graphics.Color.ParseColor("#111827"));
        Window?.SetNavigationBarColor(Android.Graphics.Color.ParseColor("#111827"));

        if (Build.VERSION.SdkInt >= BuildVersionCodes.M && Window?.DecorView is not null)
        {
            Window.DecorView.SystemUiFlags &= ~SystemUiFlags.LightStatusBar;
        }

        if (Build.VERSION.SdkInt >= BuildVersionCodes.O && Window?.DecorView is not null)
        {
            Window.DecorView.SystemUiFlags &= ~SystemUiFlags.LightNavigationBar;
        }

        if (Build.VERSION.SdkInt >= BuildVersionCodes.R && Window?.InsetsController is not null)
        {
            Window.InsetsController.SetSystemBarsAppearance(
                0,
                (int)(WindowInsetsControllerAppearance.LightStatusBars | WindowInsetsControllerAppearance.LightNavigationBars));
        }
    }
}
