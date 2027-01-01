![Auto Typer: paste where paste is blocked](images/banner.png)

# Auto Typer for Windows

**Can't paste? Auto Typer types it for you.**

> 💡 **Inspired by an idea of [Hussam Alsayahien (حسام صياحين)](https://github.com/hosamkefah)**, the author of the original Auto Typer for Linux.

Copy any text, click any window, press **Ctrl+Alt+V**. Auto Typer enters the text key by key, like a real keyboard. Remote desktops, VM consoles and web terminals see normal typing, so it works where the clipboard does not.

It runs quietly **in the tray, next to the clock**. No window to keep open.

One small file. No install. No internet connection. No saved text.

### [⬇ Download AutoTyper.exe](https://github.com/mones2/AutoTyper/raw/main/AutoTyper.exe)

![Auto Typer main window](images/app.png)

## Where it helps

- **Remote desktops and Teams screen control** where the clipboard is not shared
- **VM and server consoles** such as VMware, VirtualBox, Proxmox, iLO and iDRAC
- **Web terminals** and cloud consoles
- **Long scripts, SQL, YAML and config files** you don't want to retype by hand

## Features

| Feature | What it does |
|---|---|
| **Global hotkey** | `Ctrl+Alt+V` types your copied text into the window in front |
| **Runs in the tray** | Stays next to the clock, with no window in your way |
| **Start with Windows** | Turn it on once from the tray menu and it is always ready |
| **Hardware-style keys** | Sends keyboard scan codes, which remote and console windows understand |
| **4 speeds** | From fast local typing to extra safe for slow connections |
| **Focus protection** | Stops at once if another window comes to the front |
| **Instant stop** | Press any key or click the mouse, and typing stops at once |
| **Safe last line** | The hotkey removes the final Enter, so the last command does not run by accident |
| **Code friendly** | Can undo editor auto-indent and turn tabs into 2 spaces |
| **Caps Lock aware** | Letters come out right even when Caps Lock is on |
| **Countdown mode** | Paste text, press Start, then click the target window |
| **Private** | Saves only your options, never your text |

## How it works

![Copy, click, press Ctrl+Alt+V](images/how-it-works.png)

### Quick way

1. Start Auto Typer. It waits in the tray, next to the clock.
2. Copy your text.
3. Click the target window.
4. Press `Ctrl+Alt+V`. To stop, press any key or click the mouse.

### Tray icon

- **Double-click** it to open the window.
- **Right-click** it for *Open*, *Start with Windows* and *Exit*.
- Closing the window with **X** only hides it. Auto Typer keeps running.
- The window opens by itself only the first time. If you don't see the icon, click the **^** arrow near the clock.

### Countdown way

1. Double-click the tray icon and paste your text.
2. Choose the delay and speed.
3. Press **Start** (`Ctrl+Enter`).
4. Click the target window before the countdown ends.

## Which speed?

| Speed | Use it for |
|---|---|
| Fast | Apps on your own PC |
| Normal | Most windows |
| Teams / remote desktop | Remote sessions (default) |
| Extra safe | Slow connections, or when characters go missing |

## Good to know

- Don't touch the keyboard or click while it types, because that stops it. Moving the mouse is fine.
- To notice your key press or click, it watches the keyboard and mouse only while typing. Nothing is saved.
- The target window's keyboard must be **English**. Switch with `Win+Space`.
- Characters that are not on the English keyboard may be missing in remote windows.
- If the target app runs as Administrator, run Auto Typer as Administrator too.
- Windows may show "Windows protected your PC" because the file is not signed. Click **More info**, then **Run anyway**, or build it yourself.
- Use it only on systems you are allowed to use.

## Build it yourself

No Visual Studio needed. Windows already has the compiler. Run this in the project folder:

```bat
C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe /target:winexe /win32icon:auto-typer.ico /out:AutoTyper.exe AutoTyper.cs Engine.cs
```

## Credits and license

- **Idea and original:** [Hussam Alsayahien (حسام صياحين)](https://github.com/hosamkefah), who made Auto Typer for Linux. This project is inspired by it.
- **Windows version:** [mones2](https://github.com/mones2)

[MIT License](LICENSE)
