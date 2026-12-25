# Security review

## Defender alert

Microsoft Defender quarantined a CloudMuteKey download as **Trojan:Win32/Wacatac.B!ml**. The cause is unresolved. The executable previously tracked on main at commit cb84bdfb9611cf7acfafd88d5224418e22dea414 had SHA-256 0E18378CF7E516512B3299DB8053A54476864CA8A5DC8356A8A1720CB5F15BD7. The alert alone does not establish the hash of the quarantined file.

The old executable is no longer distributed from the branch tip. Git history still contains it. Leave detections quarantined, keep antivirus protection enabled and use [Microsoft Security Intelligence](https://www.microsoft.com/en-us/wdsi/filesubmission) for a classification review. No Microsoft clearance or signing is claimed.

## Scope and findings

Review covered the C# source, Windows build script and distribution process. It did not include forensic analysis of the quarantined binary, firmware or compiler.

- **Keyboard output.** A modifier held during mute could change the intended command. Dropping individual held keys could send a partial shortcut. The app now skips the whole chord on conflict. Windows input can still change between the check and delivery. Output goes to the foreground desktop, so select a shortcut that is safe across applications. Run as a standard user.
- **Settings.** The former loader accepted numeric and combined enum values and read an unbounded file. It silently selected F13 on errors. The loader now bounds reads to 512 bytes, accepts named keys, rejects duplicates and limits chords to eight keys. Invalid settings pause output. Missing settings on first use default to F13. Anyone able to edit the user's settings can still replace a valid shortcut.
- **Device input.** The receiver checks the device identifiers and HID usage. Additional validation checks raw input type, lengths and report counts. Device identifiers do not authenticate hardware. Only connect trusted receivers.
- **Privacy.** The source reads receiver reports and handles keyboard messages for recording while the app has focus. It checks key state during playback. It stores the selected chord in plain text under LocalAppData. The reviewed app contains no network client, microphone audio capture, automatic startup or updater.
- **Builds.** CI has read-only repository contents access, disables credential persistence and pins actions by commit. Pull requests run tests without publishing artifacts. Main builds provide unsigned artifacts for review. Compare the extracted executable's SHA-256 with the workflow summary to check integrity. This cannot verify the behavior of the program.

## Reporting

Use GitHub private vulnerability reporting if enabled. Otherwise open a minimal issue requesting a private contact. Keep personal paths, raw logs, secrets and binaries out of public issues.
