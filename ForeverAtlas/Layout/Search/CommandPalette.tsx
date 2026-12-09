// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useRef, useState } from 'react';
import { Button } from '@cratis/components/Common';
import { MdSearch } from 'react-icons/md';
import { useTranslation } from '@cratis/arc.react';
import { layoutText } from '../layoutText';
import { ShortcutMapDialog } from '../Shortcuts/ShortcutMapDialog';
import { useCharacterShortcuts } from '../Shortcuts/shortcutPreference';
import { shortcutKeys, usePaletteKeyLabel } from '../Shortcuts/shortcutRegistry';
import { useGlobalShortcuts } from '../Shortcuts/useGlobalShortcuts';
import { PaletteContent } from './PaletteContent';
import './Search.css';

export const CommandPalette = () => {
    const { search } = useTranslation(layoutText);
    const paletteKeyLabel = usePaletteKeyLabel();
    const enabled = useCharacterShortcuts();
    const [mapOpen, setMapOpen] = useState(false);
    const [session, setSession] = useState<number>();
    const nextSession = useRef(0);
    const open = session !== undefined;
    const trigger = useRef<HTMLButtonElement>(null);
    const close = () => setSession(current => current === session ? undefined : current);

    const openSearch = () => setSession(++nextSession.current);
    const openFromKeyboard = (show: () => void) => {
        if (document.activeElement === document.body) trigger.current?.focus();
        show();
    };
    useGlobalShortcuts({
        enabled,
        suspended: open || mapOpen,
        onSearch: () => openFromKeyboard(openSearch),
        onMap: () => openFromKeyboard(() => setMapOpen(true)),
    });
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
            {open && <PaletteContent onClose={close} />}
            {mapOpen && <ShortcutMapDialog onClose={() => setMapOpen(false)} />}
        </>
    );
};
