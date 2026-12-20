// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { layoutText } from '../layoutText';
import { NavItem } from '../NavItem';
import { shippedNavigationItems, useNavigation } from '../navigation';

export const shortcutKeys = { palette: 'k', search: '/', map: '?', go: 'g', repeat: '.', next: 'j', previous: 'k' } as const;

const pageShortcuts = (pages: readonly NavItem[]) =>
    pages.flatMap(({ path, label, shortcutKey }) => shortcutKey ? [{ path, label, shortcutKey }] : []);

export const pageShortcutPaths = new Map(pageShortcuts(shippedNavigationItems).map(page => [page.shortcutKey, page.path]));

export const usePaletteKeyLabel = () => {
    const { search } = useTranslation(layoutText);
    const { fill } = useMessageFormat();
    return fill(search.shortcut, { key: shortcutKeys.palette.toUpperCase() });
};

export const useShortcutRows = () => {
    const { search, shortcuts } = useTranslation(layoutText);
    const { shippedNavigationItems } = useNavigation();
    const paletteKeyLabel = usePaletteKeyLabel();
    return [
        { label: search.open, keys: [paletteKeyLabel] },
        { label: shortcuts.focusSearch, keys: [shortcutKeys.search] },
        { label: shortcuts.open, keys: [shortcutKeys.map] },
        { label: shortcuts.repeatAction, keys: [shortcutKeys.repeat] },
        { label: shortcuts.listNavigation, keys: [shortcutKeys.next, shortcutKeys.previous] },
        { label: shortcuts.listOpen, keys: ['Enter'] },
        { label: shortcuts.listLeave, keys: ['Esc'] },
        { label: shortcuts.quickEntry, keys: ['+', '-'] },
        ...pageShortcuts(shippedNavigationItems).map(page => ({ label: page.label, keys: [shortcutKeys.go, page.shortcutKey] })),
    ];
};
