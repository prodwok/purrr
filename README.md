<div align="center">
  <img src="icon.png" alt="Purrr icon" width="128" />
  <h1>Purrr</h1>
  <p>A black cat that sits on your Windows desktop, behind your icons, and follows your mouse with its eyes.</p>
</div>

- One cat on every monitor
- Your icons keep working as normal
- Your own wallpaper is not changed, only covered while Purrr is running

## Use it

1. Unzip `purrr.zip` and put `purrr.exe` in a folder where it can stay.
2. Run `purrr.exe`. There is nothing to install.
3. Press **Win+D** to show the desktop and say hi.

The app is not code-signed, so Windows may show a warning the first time you run it.

Right-click the cat in the system tray for the menu:

| Item | What it does |
|------|--------------|
| **Start with Windows** | Runs Purrr when you sign in. If you move `purrr.exe` later, tick this again. |
| **Exit** | Closes Purrr and brings your wallpaper back. |

## Remove it

Untick **Start with Windows**, choose **Exit**, then delete `purrr.exe`.

## Build it

You need 64-bit Windows with .NET Framework 4, which Windows 10 and 11 include. There is no SDK or package to install.

```bat
src\build.cmd
```

This runs a self-check of the eye movement, then creates `src\purrr.exe`. It does not update the `purrr.exe` and `purrr.zip` in the main folder, so copy the new build there yourself.

To also save pictures of the cat at three screen sizes, pass the full path of an existing folder:

```bat
src\build.cmd C:\path\to\folder
```

## How it works

Purrr asks Explorer for the layer between the wallpaper and the desktop icons, then draws the cat there. Windows does not document this layer, so a future Windows update could break it. If Explorer restarts, the cat comes back on its own.

| File | Purpose |
|------|---------|
| `src/purrr.cs` | The whole app: cat drawing, wallpaper window, tray menu |
| `src/check.cs` | Self-check that `build.cmd` runs first |
| `src/app.manifest` | Windows compatibility and display scaling settings |
| `src/purrr.ico` | App and tray icon |
