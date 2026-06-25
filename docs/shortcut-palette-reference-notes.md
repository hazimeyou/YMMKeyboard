# ShortcutPalette Reference Notes

This note summarizes what was checked in the reference repo and what YMMKeyboard adopted.

## Reference files

- `ShortcutPalette\Services\YmmCommandService.cs`
- `ShortcutPalette\ViewModels\ShortcutPaletteViewModel.cs`
- `ShortcutPalette\Views\SettingsView.xaml.cs`

## What we copied conceptually

- Resolve YMM4 command bindings from the app's command catalog.
- Prefer command execution when a confirmed binding exists.
- Keep error handling explicit so the UI can report why a command did not run.

## What YMMKeyboard adopted

- `shortcut.command` directly executes a named YMM4 command binding when the command is already known, and it requires `CommandName`.
- `shortcut.command` resolves commands from `CommandSettings.Default.KeyConfigs` and `CommandType`, following the same basic idea as `ShortcutPalette\Services\YmmCommandService.cs`.
- `shortcut.command` searches both display names and internal command names.
- Timeline / Item / Template actions continue to use dedicated executors or shared YMM command execution paths.

## What YMMKeyboard did not adopt

- It does not reproduce ShortcutPalette's UI or settings model.
- It does not keep a key-send based shortcut execution mode.
- It does not install hooks or keep a global keyboard listener alive.

## Removed from YMMKeyboard

- `shortcut.send`
- `other.key-a`
- `other.space`
- The old `SendInput`-based helper types that only existed for key sending

## Practical constraints

- YMM4 command resolution depends on the commands available in the running build.
- If a command cannot be resolved reliably, prefer a dedicated executor over reviving synthetic key sending.
- Existing settings that still refer to removed key-send actions are handled as unsupported and should be migrated to `shortcut.command` or another dedicated action.
