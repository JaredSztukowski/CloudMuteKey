# Cloud Mute Key

Use the microphone mute button on a **HyperX Cloud III S Wireless** as a keyboard shortcut on 64-bit Windows. Each mute or unmute sends one tap. The microphone still toggles normally.

> **Security notice** Microsoft Defender quarantined a previous download as Trojan:Win32/Wacatac.B!ml. The detection remains unresolved. Leave flagged files quarantined. See [the security review](SECURITY.md) before using any build.

## Set a shortcut

1. Connect the USB wireless receiver and run CloudMuteKey.exe. Look for **USB receiver connected**.
2. Keep **F13**, use **Choose a key** for a single key, or select **Record shortcut**. To record, press one key or hold a combination such as **Ctrl + Shift + M**, then release all keys.
3. Review the shortcut and click **Save**. **Cancel** keeps your previous choice.
4. Open your target app's binding screen and press the headset button. Use **Hide to tray** to keep Cloud Mute Key running. Double-click its tray icon to reopen it. Closing the window exits.

Output pauses while editing. Uncheck **Enable keybind** to pause it manually. The shortcut is saved in `%LOCALAPPDATA%\CloudMuteKey\key.txt`. The recorder processes keyboard messages only while its window has focus and recording is active. It cancels on focus loss. No microphone audio is captured.

Function keys stop at **F13**. Recording a higher function key cancels the entire recording and preserves the previous shortcut. Invalid saved bindings, including F14 through F24, pause output. Choose and save a valid shortcut, then check **Enable keybind**. A shortcut can contain up to eight keys.

## Compatibility

- Tested with the 2.4 GHz USB receiver **03F0:02CC**. Bluetooth and other receiver IDs are unsupported.
- The app listens for Windows Raw Input on HID usage page `0x01C0`, usage 1. It recognizes reports beginning with `0D 02 03 00 03` and a mute state byte of 0 or 1. Repeated identical states are ignored.
- The shortcut goes to Windows via SendInput. Some games, elevated windows and reserved Windows shortcuts may block recording or playback. The app skips a shortcut when a modifier or a key in the shortcut is already held. The dropdown includes letters, numbers, punctuation, navigation keys, left and right modifiers, numpad keys, media keys and F1 through F13. Punctuation labels follow a US keyboard. Hardware-only keys such as Fn may never reach Windows. This is a single chord, without timing or hold-to-talk support.
- If another action already toggles mute in your target app, choose a different binding to avoid toggling twice.

## Build and test

On 64-bit Windows with .NET Framework 4.8, run `build.cmd` from a source checkout. It uses the Framework C# compiler and runs the tests. The executable is written to `bin\CloudMuteKey.exe`. No external packages are needed.

[Windows build history](https://github.com/JaredSztukowski/CloudMuteKey/actions/workflows/windows.yml) shows compilation and test results for pushes to main, pull requests and manual runs. Successful main builds retain an unsigned review artifact for 14 days with the source commit and SHA-256. A passing build or matching checksum does not establish safety.

Independent project. Unaffiliated with HyperX.
