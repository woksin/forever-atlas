// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId, useRef, useState } from 'react';
import { Box, Button, Dialog, useMediaQuery } from '@mui/material';
import { useTheme } from '@mui/material/styles';
import { MdSearch } from 'react-icons/md';
import { useTranslation } from '@cratis/arc.react';
import { layoutText } from '../layoutText';
import { ShortcutMapDialog } from '../Shortcuts/ShortcutMapDialog';
import { useCharacterShortcuts } from '../Shortcuts/shortcutPreference';
import { shortcutKeys, usePaletteKeyLabel } from '../Shortcuts/shortcutRegistry';
import { useGlobalShortcuts } from '../Shortcuts/useGlobalShortcuts';
import { PaletteContent } from './PaletteContent';

export const CommandPalette = () => {
    const { search } = useTranslation(layoutText);
    const paletteKeyLabel = usePaletteKeyLabel();
    const enabled = useCharacterShortcuts();
    const [mapOpen, setMapOpen] = useState(false);
    const [session, setSession] = useState<number>();
    const nextSession = useRef(0);
    const open = session !== undefined;
    const theme = useTheme();
    const fullScreen = useMediaQuery(theme.breakpoints.down('sm'));
    const titleId = useId();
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
                variant='outlined'
                color='inherit'
                onClick={event => { event.currentTarget.focus(); openSearch(); }}
                aria-label={search.open}
                aria-haspopup='dialog'
                aria-keyshortcuts={`Control+${paletteKey} Meta+${paletteKey}${enabled ? ` ${shortcutKeys.search}` : ''}`}
                sx={{ minWidth: 36, flexShrink: 0, gap: 1, px: { xs: 0.75, sm: 1.25 }, borderColor: 'var(--atlas-border)' }}
            >
                <MdSearch aria-hidden='true' size={18} />
                <Box component='span' sx={{ display: { xs: 'none', sm: 'inline' } }}>{search.title}</Box>
                <Box component='kbd' aria-hidden='true' sx={{ display: { xs: 'none', lg: 'inline' }, px: 0.75, border: '1px solid var(--atlas-border)', borderRadius: '4px', fontSize: 10, fontFamily: 'inherit' }}>{paletteKeyLabel}</Box>
            </Button>
            {open && (
                <Dialog open onClose={close} aria-labelledby={titleId} maxWidth='sm' fullWidth fullScreen={fullScreen}>
                    <PaletteContent titleId={titleId} onClose={close} />
                </Dialog>
            )}
            {mapOpen && <ShortcutMapDialog onClose={() => setMapOpen(false)} />}
        </>
    );
};
