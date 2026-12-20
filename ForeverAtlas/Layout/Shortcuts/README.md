# Keyboard shortcuts

Press `?` to see the shortcut map, and Escape to close it. The **Keyboard shortcuts** disclosure in the command palette shows the same list. Press `/` to open the palette with focus in its search field. To jump to a page, type `g` followed by its letter within 1.5 seconds (for example, `g` then `t` for Today). Page shortcuts keep the workspace and drop the previous page's filters.

Global shortcuts do not apply while editing a field or while focus is inside a dialog. Turn character-key shortcuts off in **Settings → Display**. Ctrl+K / Cmd+K and the top-bar search button still open search.

`shortcutRegistry.ts` joins the global key bindings with the shipped routes that declare a `shortcutKey` in [`navigation.ts`](../navigation.ts). Add page letters there without reusing a letter. The command palette owns modal state; `useGlobalShortcuts` owns the pending `g` sequence, and `shortcutPreference.ts` stores the browser-local toggle.

## Power keys

- `.` reopens the last palette action (with its values). `j`/`k` move through the rows of a table that already has focus, Enter activates the focused row's first link or button, and Esc leaves the row (`Design/useListKeyboardNavigation.ts`). All of these follow the character-key preference and the same input and dialog guard as the other shortcuts.
- In the palette, a line starting with `+`/`-` or a known verb and a space (`remind`, `goal`, `farm`; `påminn`, `mål` in Norwegian) is read by `Search/quickEntry.ts`. The preview names the matching action, and Enter opens its form prefilled. It never saves. `scope:` prefixes and other words stay normal search. Keywords live in `layoutText.ts` under `search.quickEntry.keywords`.
