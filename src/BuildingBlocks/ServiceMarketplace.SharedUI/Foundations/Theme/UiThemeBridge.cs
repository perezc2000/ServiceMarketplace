using ServiceMarketplace.SharedUI.Foundations.Elevation;
using ServiceMarketplace.SharedUI.Foundations.Spacing;
using ServiceMarketplace.SharedUI.Foundations.Tokens;
using ServiceMarketplace.SharedUI.Foundations.Typography;

namespace ServiceMarketplace.SharedUI.Foundations.Theme;

public static class UiThemeBridge
{
    public static IReadOnlyDictionary<string, string> BuildCssVariables() => new Dictionary<string, string>
    {
        [UiTokenBridge.Colors.Canvas] = UiColorTokens.Canvas,
        [UiTokenBridge.Colors.Surface] = UiColorTokens.Surface,
        [UiTokenBridge.Colors.SurfaceMuted] = UiColorTokens.SurfaceMuted,
        [UiTokenBridge.Colors.SurfaceStrong] = UiColorTokens.SurfaceStrong,
        [UiTokenBridge.Colors.Border] = UiColorTokens.Border,
        [UiTokenBridge.Colors.BorderStrong] = UiColorTokens.BorderStrong,
        [UiTokenBridge.Colors.Text] = UiColorTokens.Text,
        [UiTokenBridge.Colors.TextMuted] = UiColorTokens.TextMuted,
        [UiTokenBridge.Colors.Accent] = UiColorTokens.Accent,
        [UiTokenBridge.Colors.AccentMuted] = UiColorTokens.AccentMuted,
        [UiTokenBridge.Colors.Success] = UiColorTokens.Success,
        [UiTokenBridge.Colors.Warning] = UiColorTokens.Warning,
        [UiTokenBridge.Colors.Danger] = UiColorTokens.Danger,
        [UiTokenBridge.Colors.Info] = UiColorTokens.Info,
        [UiTokenBridge.Spacing.Xxs] = UiSpacingTokens.Xxs,
        [UiTokenBridge.Spacing.Xs] = UiSpacingTokens.Xs,
        [UiTokenBridge.Spacing.Sm] = UiSpacingTokens.Sm,
        [UiTokenBridge.Spacing.Md] = UiSpacingTokens.Md,
        [UiTokenBridge.Spacing.Lg] = UiSpacingTokens.Lg,
        [UiTokenBridge.Spacing.Xl] = UiSpacingTokens.Xl,
        [UiTokenBridge.Spacing.Xxl] = UiSpacingTokens.Xxl,
        [UiTokenBridge.Typography.FontFamilyDisplay] = UiTypographyTokens.FontFamilyDisplay,
        [UiTokenBridge.Typography.FontFamilyBody] = UiTypographyTokens.FontFamilyBody,
        [UiTokenBridge.Typography.Display] = UiTypographyTokens.Display,
        [UiTokenBridge.Typography.Heading1] = UiTypographyTokens.Heading1,
        [UiTokenBridge.Typography.Heading2] = UiTypographyTokens.Heading2,
        [UiTokenBridge.Typography.Heading3] = UiTypographyTokens.Heading3,
        [UiTokenBridge.Typography.Body] = UiTypographyTokens.Body,
        [UiTokenBridge.Typography.Helper] = UiTypographyTokens.Helper,
        [UiTokenBridge.Radius.Sm] = "10px",
        [UiTokenBridge.Radius.Md] = "16px",
        [UiTokenBridge.Radius.Lg] = "24px",
        [UiTokenBridge.Radius.Pill] = "999px",
        [UiTokenBridge.Elevation.Raised] = UiElevationTokens.Raised,
        [UiTokenBridge.Elevation.Overlay] = UiElevationTokens.Overlay
    };
}
