// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useRef, useState } from 'react';
import { Button } from '@cratis/components/Common';
import { MdSearch } from 'react-icons/md';
import { useTranslation } from '@cratis/arc.react';
import { useListKeyboardNavigation } from '../../Design/useListKeyboardNavigation';
import { layoutText } from '../layoutText';
import { ShortcutMapDialog } from '../Shortcuts/ShortcutMapDialog';
import { useCharacterShortcuts } from '../Shortcuts/shortcutPreference';
import { shortcutKeys, usePaletteKeyLabel } from '../Shortcuts/shortcutRegistry';
import { ignoresEvent, useGlobalShortcuts } from '../Shortcuts/useGlobalShortcuts';
import { PaletteContent } from './PaletteContent';
import { lastPaletteRequest, PaletteRequest } from './paletteRequest';
import './Search.css';

export const CommandPalette = () => {
    const { search } = useTranslation(layoutText);
    const paletteKeyLabel = usePaletteKeyLabel();
    const enabled = useCharacterShortcuts();
    const [mapOpen, setMapOpen] = useState(false);
    const [session, setSession] = useState<number>();
    const [repeated, setRepeated] = useState<PaletteRequest>();
    const nextSession = useRef(0);
    const open = session !== undefined;
    const trigger = useRef<HTMLButtonElement>(null);
    const close = () => setSession(current => current === session ? undefined : current);

    const openSearch = () => {
        setRepeated(undefined);
        setSession(++nextSession.current);
    };
    const repeatLast = () => {
        const request = lastPaletteRequest();
        if (!request) return false;
        openFromKeyboard(() => {
            setRepeated(request);
            setSession(++nextSession.current);
        });
        return true;
    };
    const openFromKeyboard = (show: () => void) => {
        if (document.activeElement === document.body) trigger.current?.focus();
        show();
    };
    useGlobalShortcuts({
        enabled,
        suspended: open || mapOpen,
        onSearch: () => openFromKeyboard(openSearch),
        onMap: () => openFromKeyboard(() => setMapOpen(true)),
        onRepeat: repeatLast,
    });
    useListKeyboardNavigation({ enabled, suspended: open || mapOpen, ignores: ignoresEvent });
    const paletteKey = shortcutKeys.palette.toUpperCase();

    return (
        <>
            <Button
                ref={trigger}
                variant='outline'
                tone='neutral'
                className='palette-trigger'
                onClick={event => { event.currentTarget.focus(); openSearch(); }}
                aria-label={search.open}
                aria-haspopup='dialog'
                aria-keyshortcuts={`Control+${paletteKey} Meta+${paletteKey}${enabled ? ` ${shortcutKeys.search}` : ''}`}
                icon={<MdSearch aria-hidden='true' size={18} />}
            >
                <span className='palette-trigger__label'>{search.title}</span>
                <kbd className='palette-trigger__key' aria-hidden='true'>{paletteKeyLabel}</kbd>
            </Button>
            {open && <PaletteContent initial={repeated} onClose={close} />}
            {mapOpen && <ShortcutMapDialog onClose={() => setMapOpen(false)} />}
        </>
    );
};
