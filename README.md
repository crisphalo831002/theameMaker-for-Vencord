# Theme Maker

Theme Maker is a small Windows desktop app that creates custom Discord theme CSS from an image or GIF. It is designed for use with Vencord.

> **Status:** This project is provided as-is. Discord client modifications are third-party tools and may stop working when Discord changes. Use them at your own discretion.

## Features

- Use PNG, JPG/JPEG, BMP, and animated GIF backgrounds.
- Customize the accent colour, darkness, blur, and corner rounding.
- Choose optional colour animations (rainbow, two-colour, or pulse).
- Customize the Theme Maker app appearance.
- Preview a theme, save presets, and reopen themes you created.
- Generate a ClearVision-based theme or a standalone style.

## Requirements

- Windows 10 or Windows 11.
- To build from source: the Microsoft C# compiler (`csc.exe`) and the .NET Framework Windows Forms and Drawing assemblies. The included `build.bat` checks the standard .NET Framework compiler locations.

## Download a release

If a compiled release is published, download `ThemeMaker.exe` from the repository's **Releases** page. The executable may not be code-signed, so Windows can display a publisher warning. Only run builds you trust. You can also build the app yourself using the steps below.

## Build from source

1. Download or clone this repository.
2. Open the project folder (the folder containing `build.bat`).
3. Double-click `build.bat`.
4. If the build succeeds, `ThemeMaker.exe` will appear in the project folder.

If the build script reports that `csc.exe` cannot be found, install or enable the .NET Framework developer/compiler tools for Windows, then run `build.bat` again.

## Create and use a theme

1. Start Theme Maker.
2. Choose a background image or GIF, enter a theme name, and adjust the available options.
3. Create/export the theme.
4. In Discord with Vencord installed, open **Settings → Vencord → Themes** and enable the generated theme using the method supported by your Vencord version.
5. Reload Discord if the theme does not appear immediately.

The exact Vencord settings may change over time; consult the [Vencord documentation](https://docs.vencord.dev/) if the menu differs.

## Third-party components and licensing

- **Theme Maker's original source code** (the C# files and project-specific materials, except where otherwise noted) is provided under the MIT License in [`LICENSE`](LICENSE).
- **`assets/template.css`** is adapted from [ClearVision v7](https://github.com/ClearVision/ClearVision-v7). ClearVision v7 is licensed under the Apache License, Version 2.0. The applicable licence text is included as [`LICENSE-APACHE-2.0`](LICENSE-APACHE-2.0), and the attribution and modification note are recorded in [`THIRD-PARTY-NOTICES.md`](THIRD-PARTY-NOTICES.md).
- ClearVision stylesheets are imported from ClearVision's hosted website at runtime when a ClearVision-based theme is used. This means that style generation/display can depend on that third-party service remaining available.
- Theme Maker does not grant you rights to images, GIFs, fonts, or other content you choose as a background. Only use content you have permission to use and share.

The MIT License does not replace or override the separate licence terms that apply to the ClearVision-derived CSS file.

## Disclaimer

Theme Maker is an independent community project and is not affiliated with, endorsed by, or sponsored by Discord, Vencord, or the ClearVision project. Discord and Vencord are names belonging to their respective owners. Compatibility with Discord or Vencord is not guaranteed.
