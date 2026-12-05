# Keyboard shortcuts

Press `?` to see the shortcut map, and Escape to close it. The **Keyboard shortcuts** disclosure in the command palette shows the same list. Press `/` to open the palette with focus in its search field. To jump to a page, type `g` followed by its letter within 1.5 seconds (for example, `g` then `t` for Today). Page shortcuts keep the workspace and drop the previous page's filters.

Global shortcuts do not apply while editing a field or while focus is inside a dialog. Turn character-key shortcuts off in **Settings → Display**. Ctrl+K / Cmd+K and the top-bar search button still open search.

`shortcutRegistry.ts` joins the global key bindings with the shipped routes that declare a `shortcutKey` in [`navigation.ts`](../navigation.ts). Add page letters there without reusing a letter. The command palette owns modal state; `useGlobalShortcuts` owns the pending `g` sequence, and `shortcutPreference.ts` stores the browser-local toggle.
