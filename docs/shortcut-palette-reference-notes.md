# ShortcutPalette Reference Notes

This note summarizes what was checked in the reference repo and what YMMKeyboard adopted.

## Reference files

- `ShortcutPalette\Services\YmmCommandService.cs`
- `ShortcutPalette\ViewModels\ShortcutPaletteViewModel.cs`
- `ShortcutPalette\Views\SettingsView.xaml.cs`

## What we copied conceptually

- Resolve YMM4 command bindings from the app's command catalog.
- Prefer command execution when a confirmed binding exists.
- Treat keyboard sending as a fallback, not the primary path for mapped commands.
- Keep error handling explicit so the UI can report why a shortcut did not run.

## What YMMKeyboard adopted

- `shortcut.command` directly executes a named YMM4 command binding when the command is already known, and it requires `CommandName`.
- `shortcut.command` resolves commands from `CommandSettings.Default.KeyConfigs` and `CommandType`, following the same basic idea as `ShortcutPalette\Services\YmmCommandService.cs`.
- `shortcut.command` searches both display names and internal command names, and keeps alias candidates for commands such as copy and paste.
- `shortcut.send` is now a pure `SendInput` path for tap, sequence, key down, and key up.
- `other.key-a` and `other.space` share the same shortcut execution path.
- The executor uses a dedicated YMM4 window activator before command execution or input sending.
- Tap, sequence, key down, and key up are handled by separate execution modes.
- Command execution and key sending are separated into different modes.
- Logs include target window information, foreground state, and send counts.

## What YMMKeyboard did not adopt

- It does not try to reproduce ShortcutPalette's UI or settings model.
- It does not use `KeyGesture` to synthesize arbitrary input.
- It does not install hooks or keep a global keyboard listener alive.

## Practical constraints

- YMM4 command resolution depends on the commands available in the running build.
- `shortcut.command.copy` and `shortcut.command.paste` are handled with alias candidates like `Copy`, `Paste`, `TimelineCopy`, and `EditorPaste` because the display name alone was not enough in YMM4 v4.53.0.6 Lite.
- `shortcut.command` intentionally stays on the command path. If copy or paste still fail after alias expansion, the next step should be a broader redesign of YMM command discovery rather than adding more local aliases.
- `shortcut.send` still depends on YMM4 foreground state and editor context because it uses `SendInput`.
- Manual verification is still needed to confirm that the visible effect matches the sent input.
