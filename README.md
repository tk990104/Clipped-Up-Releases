# Clipped Up Studio for Windows

[Download the latest Windows installer](https://github.com/tk990104/Clipped-Up-Releases/releases/latest) and choose the file ending in **win-x64.exe**. The source archives on that page contain release checks. Only the installer contains the editor.

## Install

1. Use a 64-bit Windows 10 or 11 PC with .NET Framework 4.8. Allow at least 2 GB of free space for installation, plus room for your media and exports.
2. Run the installer under your own Windows account. Choose the optional desktop shortcut or launch **Clipped Up Studio** from Start.
3. Add a video or try a demo clip. Each computer starts with an empty library. Use Studio's project handoff tools to transfer existing work.

The installer includes Python, FFmpeg and FFprobe. The app uses the Windows [WebView2 Runtime](https://developer.microsoft.com/microsoft-edge/webview2/) for its desktop window. If WebView2 is missing, keep the Studio window open while editing in your browser. Local editing and export work offline. Online imports, cloud providers, update checks and first downloads of optional AI models need an internet connection.

This installer has no Windows Authenticode publisher signature. Windows may warn or prevent installation on a managed PC. If it is blocked, ask your administrator about software approval.

## Updates

Studio checks the latest stable GitHub release when you open it and every 15 minutes while it runs. Select **Check for updates** for an immediate check. Enable **Instant alerts** to listen to a public [ntfy.sh](https://ntfy.sh/) announcement channel while Studio is open. That service receives the connection IP and channel name. A signal only triggers a GitHub check. The update process sends no project contents or account keys.

When an update appears, select **Download update** and then **Restart and install** when your work is ready. Finish recordings and transfers first. The app verifies the release manifest against its embedded RSA public key and checks the installer's length and SHA-256 before launch. You can also run a newer installer manually.

## Keep your work

The editor stores projects, media and preferences in `%LOCALAPPDATA%\Clipped Up Studio`. Back up **workspace_data** and **workspace_state** together. Settings can contain provider credentials. Keep your backups private. Updates and uninstall leave these folders in place.

The release manifest is for Studio's updater. To check a downloaded installer manually, use `Get-FileHash` in PowerShell and compare the SHA-256 value with the digest shown for that asset on GitHub.

## Included software

See NOTICE.txt and the dependency license files in the installation directory. The installer includes [FFmpeg 8.1.2](https://github.com/FFmpeg/FFmpeg/commit/38b88335f9) and FFprobe from the [Gyan full Windows build](https://www.gyan.dev/ffmpeg/builds/) and [Piper TTS](https://github.com/OHF-Voice/piper1-gpl). Their licenses and build details are included with the distribution.
