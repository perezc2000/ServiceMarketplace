# Known Build Warnings

This file records known non-product build warning decisions so they can be tracked without weakening build guardrails or hiding warnings.

## PRI249 Windows MAUI Invalid Qualifiers

Windows MAUI builds may emit `PRI249` invalid qualifier warnings for these qualifiers:

- `3-DARK-LITE`
- `3-DARK`
- `3-LITE`

Diagnostic build output traced the warnings to external static web assets from `Syncfusion.Blazor.Themes` `29.1.41`, not repository-owned source assets. Examples include:

- `bootstrap5.3-dark-lite.css`
- `material3-dark.css`
- `tailwind3-lite.css`

Current status:

- The warning does not block build output.
- The warning is not caused by repository-owned source assets.
- Do not rename or modify files inside the NuGet package cache.
- Revisit after a Syncfusion package upgrade, or sooner if the warning becomes build-blocking.

## Resolved Package Warnings

- `NU1608` AndroidX version mismatch warnings were resolved by Android-only direct package alignment in the Customer, Professional, and Admin MAUI app projects.
- `NU1903` for `Snappier` was mitigated by a central transitive pin to `Snappier` `1.3.1`.
- `NETSDK1112` is not currently observed in the validated targeted builds.
