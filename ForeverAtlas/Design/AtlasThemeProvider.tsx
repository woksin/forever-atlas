// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ReactNode, useCallback, useLayoutEffect, useMemo, useState, useSyncExternalStore } from 'react';
import { CssBaseline } from '@mui/material';
import { ThemeProvider } from '@mui/material/styles';
import { ThemeMode } from './ThemeMode';
import { ThemeModeContext } from './ThemeModeContext';
import { AccessibilityContext } from './AccessibilityContext';
import { DisplayPreferences, defaultDisplayPreferences, resolveDisplay } from './DisplayPreferences';
import { DevicePreferences, readDevicePreferences, writeDevicePreferences } from './DevicePreferences';
import { createAtlasTheme } from './theme';

const storageKey = 'forever-atlas.theme-mode';

const readStoredMode = (): ThemeMode => {
    try {
        return window.localStorage.getItem(storageKey) === ThemeMode.Light ? ThemeMode.Light : ThemeMode.Dark;
    } catch {
        return ThemeMode.Dark;
    }
};

const subscribeTo = (query: string) => (notify: () => void) => {
    const list = window.matchMedia(query);
    list.addEventListener('change', notify);
    return () => list.removeEventListener('change', notify);
};

/** Follows an OS-level media query such as prefers-reduced-motion. */
const useOsPreference = (query: string): boolean =>
    useSyncExternalStore(useMemo(() => subscribeTo(query), [query]), () => window.matchMedia(query).matches, () => false);

/**
 * Owns the persisted colour mode (dark by default), provides the matching MUI theme and
 * mirrors the mode onto the document root for atlas.css and the Cratis Components tokens.
 * Also applies the selected workspace's accessibility preferences (text scale, contrast, reduced
 * motion); without them it follows the OS. Row density and chip icons are stored per device in localStorage.
 */
export const AtlasThemeProvider = ({ children }: { children: ReactNode }) => {
    const [mode, setMode] = useState<ThemeMode>(readStoredMode);
    const [applied, apply] = useState<DisplayPreferences>();
    const [device, setDeviceState] = useState<DevicePreferences>(readDevicePreferences);
    const osReducedMotion = useOsPreference('(prefers-reduced-motion: reduce)');
    const osMoreContrast = useOsPreference('(prefers-contrast: more)');
    const preferences = applied ?? defaultDisplayPreferences;
    const resolved = useMemo(
        () => resolveDisplay(preferences, applied !== undefined, osReducedMotion, osMoreContrast),
        [preferences, applied, osReducedMotion, osMoreContrast]);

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

    useLayoutEffect(() => {
        const root = document.documentElement;
        root.dataset.motion = resolved.reduceMotion ? 'reduced' : 'full';
        root.dataset.contrast = resolved.highContrast ? 'high' : 'standard';
    }, [resolved]);

    useLayoutEffect(() => {
        const root = document.documentElement;
        root.dataset.density = device.rowDensity;
        root.dataset.chipIcons = device.chipIcons ? 'on' : 'off';
    }, [device]);

    const setDevice = useCallback((next: DevicePreferences) => { setDeviceState(next); writeDevicePreferences(next); }, []);

    const toggle = useCallback(() => setMode(m => (m === ThemeMode.Dark ? ThemeMode.Light : ThemeMode.Dark)), []);
    const theme = useMemo(() => createAtlasTheme(mode, resolved), [mode, resolved]);
    const value = useMemo(() => ({ mode, toggle }), [mode, toggle]);

    const accessibility = useMemo(() => ({ preferences, resolved, apply, device, setDevice }), [preferences, resolved, device, setDevice]);

    return (
        <ThemeModeContext.Provider value={value}>
            <AccessibilityContext.Provider value={accessibility}>
                <ThemeProvider theme={theme}>
                    <CssBaseline />
                    {children}
                </ThemeProvider>
            </AccessibilityContext.Provider>
        </ThemeModeContext.Provider>
    );
};
