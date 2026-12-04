// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ReactNode, useCallback, useLayoutEffect, useMemo, useState } from 'react';
import { CssBaseline } from '@mui/material';
import { ThemeProvider } from '@mui/material/styles';
import { ThemeMode } from './ThemeMode';
import { ThemeModeContext } from './ThemeModeContext';
import { createAtlasTheme } from './theme';

const storageKey = 'forever-atlas.theme-mode';

const readStoredMode = (): ThemeMode => {
    try {
        return window.localStorage.getItem(storageKey) === ThemeMode.Light ? ThemeMode.Light : ThemeMode.Dark;
    } catch {
        return ThemeMode.Dark;
    }
};

/**
 * Owns the persisted colour mode (dark by default), provides the matching MUI theme and
 * mirrors the mode onto the document root for atlas.css and the Cratis Components tokens.
 */
export const AtlasThemeProvider = ({ children }: { children: ReactNode }) => {
    const [mode, setMode] = useState<ThemeMode>(readStoredMode);

    useLayoutEffect(() => {
        const root = document.documentElement;
        root.dataset.theme = mode;
        root.classList.toggle('cratis-dark', mode === ThemeMode.Dark);
        root.classList.toggle('cratis-light', mode === ThemeMode.Light);
        try {
            window.localStorage.setItem(storageKey, mode);
        } catch {
            // Storage can be unavailable (private mode); the mode then lasts for the session only.
        }
    }, [mode]);

    const toggle = useCallback(() => setMode(m => (m === ThemeMode.Dark ? ThemeMode.Light : ThemeMode.Dark)), []);
    const theme = useMemo(() => createAtlasTheme(mode), [mode]);
    const value = useMemo(() => ({ mode, toggle }), [mode, toggle]);

    return (
        <ThemeModeContext.Provider value={value}>
            <ThemeProvider theme={theme}>
                <CssBaseline />
                {children}
            </ThemeProvider>
        </ThemeModeContext.Provider>
    );
};
