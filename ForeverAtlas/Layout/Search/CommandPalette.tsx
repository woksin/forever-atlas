// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useEffect, useId, useRef, useState } from 'react';
import { Box, Button, Dialog, useMediaQuery } from '@mui/material';
import { useTheme } from '@mui/material/styles';
import { MdSearch } from 'react-icons/md';
import { useTranslation } from '@cratis/arc.react';
import { layoutText } from '../layoutText';
import { PaletteContent } from './PaletteContent';

export const CommandPalette = () => {
    const { search } = useTranslation(layoutText);
    const [session, setSession] = useState<number>();
    const nextSession = useRef(0);
    const open = session !== undefined;
    const theme = useTheme();
    const fullScreen = useMediaQuery(theme.breakpoints.down('sm'));
    const titleId = useId();
    const trigger = useRef<HTMLButtonElement>(null);
    const close = () => setSession(current => current === session ? undefined : current);

    useEffect(() => {
        const openFromShortcut = (event: KeyboardEvent) => {
            if (open || event.defaultPrevented || event.repeat || event.isComposing || event.altKey || event.shiftKey ||
                !(event.ctrlKey || event.metaKey) || event.key.toLowerCase() !== 'k') return;

            const target = event.target;
            if (target instanceof HTMLElement && (target.isContentEditable ||
                target.closest('input, textarea, select, [role="textbox"], [role="combobox"], [role="searchbox"]'))) return;

            event.preventDefault();
            if (document.activeElement === document.body) trigger.current?.focus();
            setSession(++nextSession.current);
        };
        window.addEventListener('keydown', openFromShortcut);
        return () => window.removeEventListener('keydown', openFromShortcut);
    }, [open]);

    return (
        <>
            <Button
                ref={trigger}
                variant='outlined'
                color='inherit'
                onClick={event => { event.currentTarget.focus(); setSession(++nextSession.current); }}
                aria-label={search.open}
                aria-haspopup='dialog'
                aria-keyshortcuts='Control+K Meta+K'
                sx={{ minWidth: 36, flexShrink: 0, gap: 1, px: { xs: 0.75, sm: 1.25 }, borderColor: 'var(--atlas-border)' }}
            >
                <MdSearch aria-hidden='true' size={18} />
                <Box component='span' sx={{ display: { xs: 'none', sm: 'inline' } }}>{search.title}</Box>
                <Box component='kbd' aria-hidden='true' sx={{ display: { xs: 'none', lg: 'inline' }, px: 0.75, border: '1px solid var(--atlas-border)', borderRadius: '4px', fontSize: 10, fontFamily: 'inherit' }}>{search.shortcut}</Box>
            </Button>
            {open && (
                <Dialog open onClose={close} aria-labelledby={titleId} maxWidth='sm' fullWidth fullScreen={fullScreen}>
                    <PaletteContent titleId={titleId} onClose={close} />
                </Dialog>
            )}
        </>
    );
};
