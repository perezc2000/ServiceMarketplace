using ServiceMarketplace.SharedUI.Foundations.Elevation;
using ServiceMarketplace.SharedUI.Foundations.Spacing;
using ServiceMarketplace.SharedUI.Foundations.Typography;

namespace ServiceMarketplace.SharedUI.Theme;

public static class ServiceMarketplaceDesignSystem
{
    public static class Spacing
    {
        public const string Xxs = UiSpacingTokens.Xxs;
        public const string Xs = UiSpacingTokens.Xs;
        public const string Sm = UiSpacingTokens.Sm;
        public const string Md = UiSpacingTokens.Md;
        public const string Lg = UiSpacingTokens.Lg;
        public const string Xl = UiSpacingTokens.Xl;
        public const string Xxl = UiSpacingTokens.Xxl;
    }

    public static class Typography
    {
        public const string Display = UiTypographyTokens.Display;
        public const string Heading1 = UiTypographyTokens.Heading1;
        public const string Heading2 = UiTypographyTokens.Heading2;
        public const string Body = UiTypographyTokens.Body;
        public const string Helper = UiTypographyTokens.Helper;
    }

    public static class Density
    {
        public const string WebClass = "sm-density-web";
        public const string MobileClass = "sm-density-mobile";
    }

    public static class Layout
    {
        public const string StackXxsClass = "sm-stack-xxs";
        public const string StackXsClass = "sm-stack-xs";
        public const string StackSmClass = "sm-stack-sm";
    }

    public static class Forms
    {
        public const string LayoutClass = "sm-form-group";
        public const string FieldClass = "sm-field";
        public const string ActionsClass = "sm-actions";
        public const string SectionTitleClass = "sm-section-title";
    }

    public static class Tables
    {
        public const string ShellClass = "sm-table-shell";
        public const string DefaultDensity = "comfortable";
        public const string EmptyStateClass = "sm-state empty";
    }

    public static class Badges
    {
        public const string BaseClass = "sm-status-badge";
        public const string TrustListClass = "sm-trust-badges";
    }

    public static class Dialogs
    {
        public const string ContentClass = "sm-dialog-copy";
        public const string ActionsClass = "sm-dialog-actions";
        public const string DefaultWidth = "32rem";
    }

    public static class Cards
    {
        public const string SurfaceClass = "sm-surface-card";
        public const string SummaryClass = "sm-summary-card";
        public const string GridClass = "sm-card-grid";
    }

    public static class Elevation
    {
        public const string Raised = UiElevationTokens.Raised;
        public const string Overlay = UiElevationTokens.Overlay;
    }

    public static class Headings
    {
        public const string BodyHeadingClass = "sm-heading-body";
    }

    public static class States
    {
        public const string Loading = "loading";
        public const string Empty = "empty";
        public const string Error = "error";
        public const string Success = "success";
    }
}
