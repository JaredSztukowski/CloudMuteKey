# Cloud Mute Key

Use the microphone mute button on a **HyperX Cloud III S Wireless** as a keyboard shortcut on 64-bit Windows. Each mute or unmute sends one tap. The microphone still toggles normally.

[Download CloudMuteKey.exe](https://github.com/JaredSztukowski/CloudMuteKey/raw/refs/heads/main/CloudMuteKey.exe) · [Build from source](#build-and-test)

## Set a shortcut

1. Connect the USB wireless receiver and run CloudMuteKey.exe. Look for **USB receiver connected**.
2. Keep **F13** or select **Record shortcut**. Hold the keys together, for example **Ctrl + Shift + M**, then release them. Single keys work too.
3. Review the shortcut and click **Save**. **Cancel** keeps your previous choice. **Presets** offers F13 through F24, even on keyboards without those keys.
4. Open your target app's binding screen and press the headset button. Use **Hide to tray** to keep Cloud Mute Key running. Double-click its tray icon to reopen it. Closing the window exits.

Output pauses while editing. Uncheck **Enable keybind** to pause it manually. The shortcut is saved in `%LOCALAPPDATA%\CloudMuteKey\key.txt`. The recorder processes keyboard messages only while its window has focus and recording is active. It cancels on focus loss. No microphone audio is captured.

## Compatibility

- Tested with the 2.4 GHz USB receiver **03F0:02CC**. Bluetooth and other receiver IDs are unsupported.
- The app listens for Windows Raw Input on HID usage page `0x01C0`, usage 1. It recognizes reports beginning with `0D 02 03 00 03` and a mute state byte of 0 or 1. Repeated identical states are ignored.
- The shortcut goes to Windows via SendInput. Some games, elevated windows and reserved Windows shortcuts may block recording or playback. Keys held while pressing mute can affect the result. Ctrl, Shift and Alt use generic modifiers. This is a single chord, without timing or hold-to-talk support.
- If another action already toggles mute in your target app, choose a different binding to avoid toggling twice.

## Build and test

On 64-bit Windows with .NET Framework 4.8, run `build.cmd` from a source checkout. It uses the Framework C# compiler and runs the tests. The executable is written to `bin\CloudMuteKey.exe`. No external packages are needed.

The prebuilt executable is unsigned. Its SHA-256 is `336B2F9144BEC6EDC21494697B20639E7C742807A6840D47E664C1FB59D2566F`.

Independent project. Unaffiliated with HyperX.
