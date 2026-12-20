// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useEffect, useEffectEvent } from 'react';
import { useLocation, useNavigate } from 'react-router-dom';
import { pageShortcutPaths, shortcutKeys } from './shortcutRegistry';

const sequenceWindowMs = 1500;
const blockedSelector = 'input, textarea, select, [role="textbox"], [role="combobox"], [role="searchbox"], dialog, [role="dialog"], [role="alertdialog"]';

const blocksShortcuts = (target: EventTarget | null) =>
    (target instanceof HTMLElement && target.isContentEditable) ||
    (target instanceof Element && !!target.closest(blockedSelector));

const hasBlockedFocus = (event: KeyboardEvent) =>
    event.composedPath().some(blocksShortcuts) || blocksShortcuts(document.activeElement);

export const ignoresEvent = (event: KeyboardEvent) => event.defaultPrevented || event.isComposing || hasBlockedFocus(event);
const hasCommandModifier = (event: KeyboardEvent) => event.ctrlKey || event.metaKey;
const allowsCharacterKeys = (event: KeyboardEvent) => !event.altKey && !hasCommandModifier(event);
const opensPalette = (event: KeyboardEvent) =>
    hasCommandModifier(event) && !event.altKey && !event.shiftKey && event.key.toLowerCase() === shortcutKeys.palette;

interface GlobalShortcuts {
    enabled: boolean;
    suspended: boolean;
    onSearch: () => void;
    onMap: () => void;
    /** Reopens the last palette action; returns false when there is none, leaving the key alone. */
    onRepeat: () => boolean;
}

export const useGlobalShortcuts = ({ enabled, suspended, onSearch, onMap, onRepeat }: GlobalShortcuts) => {
    const navigate = useNavigate();
    const { key: locationKey, search } = useLocation();
    const openSearch = useEffectEvent(onSearch);
    const openMap = useEffectEvent(onMap);
    const repeatAction = useEffectEvent(onRepeat);
    const goToPage = useEffectEvent((path: string) => {
        // Preserve the explicit workspace, not filters that belonged to the previous page.
        const workspace = new URLSearchParams(search).get('workspace');
        navigate({ pathname: path, search: workspace ? `?${new URLSearchParams({ workspace })}` : '' });
    });

    useEffect(() => {
        let prefixUntil = -1;
        const clearPrefix = () => { prefixUntil = -1; };
        const handleCharacterKey = (event: KeyboardEvent, followsPrefix: boolean) => {
            switch (event.key) {
                case shortcutKeys.map:
                    openMap();
                    break;
                case shortcutKeys.search:
                    openSearch();
                    break;
                case shortcutKeys.repeat:
                    if (!repeatAction()) return;
                    break;
                case shortcutKeys.go:
                    prefixUntil = event.timeStamp + sequenceWindowMs;
                    break;
                default: {
                    const path = followsPrefix ? pageShortcutPaths.get(event.key) : undefined;
                    if (!path) return;
                    goToPage(path);
                }
            }
            event.preventDefault();
        };
        const handleKey = (event: KeyboardEvent) => {
            if (suspended || ignoresEvent(event)) {
                clearPrefix();
                return;
            }
            if (event.repeat) return;

            const followsPrefix = event.timeStamp <= prefixUntil;
            clearPrefix();
            if (opensPalette(event)) {
                event.preventDefault();
                openSearch();
            } else if (enabled && allowsCharacterKeys(event)) {
                handleCharacterKey(event, followsPrefix);
            }
        };

        window.addEventListener('keydown', handleKey);
        window.addEventListener('focusin', clearPrefix);
        window.addEventListener('blur', clearPrefix);
        return () => {
            window.removeEventListener('keydown', handleKey);
            window.removeEventListener('focusin', clearPrefix);
            window.removeEventListener('blur', clearPrefix);
        };
    }, [enabled, locationKey, suspended]);
};
