# QR Studio

A lightweight Windows desktop app for creating QR codes for website links, Wi-Fi networks, Telegram usernames, phone numbers, text, and code snippets. QR codes are generated locally and can be saved as PNG or JPG.

## Run

Install the .NET 10 SDK, then run this in the project folder:

```powershell
dotnet run
```

Or build the Windows app with:

```powershell
dotnet build
```

## Build the installer

Install [Inno Setup 6 or 7](https://jrsoftware.org/isinfo.php), then run this in the project folder:

```powershell
.\build-installer.ps1
```

The script publishes a self-contained x64 release and creates `dist\QRStudio-Setup.exe`. The installer is per-user and does not require administrator privileges.
