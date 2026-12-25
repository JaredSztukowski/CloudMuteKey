# Cloud Mute Key

Use the microphone mute button on a **HyperX Cloud III S Wireless** as a keyboard shortcut on 64-bit Windows. Each mute or unmute sends one tap. The microphone still toggles normally.

[Download CloudMuteKey.exe](https://github.com/JaredSztukowski/CloudMuteKey/raw/refs/heads/main/CloudMuteKey.exe) · [Build from source](#build-and-test)

## Set a shortcut

1. Connect the USB wireless receiver and run CloudMuteKey.exe. Look for **USB receiver connected**.
2. Keep **F13**, use **Choose a key** for a single key, or select **Record shortcut**. To record, press one key or hold a combination such as **Ctrl + Shift + M**, then release all keys.
3. Review the shortcut and click **Save**. **Cancel** keeps your previous choice.
4. Open your target app's binding screen and press the headset button. Use **Hide to tray** to keep Cloud Mute Key running. Double-click its tray icon to reopen it. Closing the window exits.

Output pauses while editing. Uncheck **Enable keybind** to pause it manually. The shortcut is saved in `%LOCALAPPDATA%\CloudMuteKey\key.txt`. The recorder processes keyboard messages only while its window has focus and recording is active. It cancels on focus loss. No microphone audio is captured.

Function keys stop at **F13**. Recording a higher function key cancels the entire recording and preserves the previous shortcut. Older saved bindings containing F14 through F24 fall back to F13 when loaded.

## Compatibility

- Tested with the 2.4 GHz USB receiver **03F0:02CC**. Bluetooth and other receiver IDs are unsupported.
- The app listens for Windows Raw Input on HID usage page `0x01C0`, usage 1. It recognizes reports beginning with `0D 02 03 00 03` and a mute state byte of 0 or 1. Repeated identical states are ignored.
- The shortcut goes to Windows via SendInput. Some games, elevated windows and reserved Windows shortcuts may block recording or playback. Keys held while pressing mute can affect the result. The dropdown includes letters, numbers, punctuation, navigation keys, left and right modifiers, numpad keys, media keys and F1 through F13. Punctuation labels follow a US keyboard. Hardware-only keys such as Fn may never reach Windows. This is a single chord, without timing or hold-to-talk support.
- If another action already toggles mute in your target app, choose a different binding to avoid toggling twice.

## Build and test

On 64-bit Windows with .NET Framework 4.8, run `build.cmd` from a source checkout. It uses the Framework C# compiler and runs the tests. The executable is written to `bin\CloudMuteKey.exe`. No external packages are needed.

The prebuilt executable is unsigned. Its SHA-256 is `0E18378CF7E516512B3299DB8053A54476864CA8A5DC8356A8A1720CB5F15BD7`.

Independent project. Unaffiliated with HyperX.

