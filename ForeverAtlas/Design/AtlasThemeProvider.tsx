// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ReactNode, useCallback, useEffect, useLayoutEffect, useMemo, useState, useSyncExternalStore } from 'react';
import { CssBaseline } from '@mui/material';
import { ThemeProvider } from '@mui/material/styles';
import { ThemeMode } from './ThemeMode';
import { ThemeModeContext } from './ThemeModeContext';
import { AccessibilityContext } from './AccessibilityContext';
import { DisplayPreferences, defaultDisplayPreferences, resolveDisplay } from './DisplayPreferences';
import { deviceDisplayStorageKey, readDevicePreferences, writeDevicePreferences } from './DevicePreferences';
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

const useStoredDisplay = () => {
    const [mode, setMode] = useState<ThemeMode>(readStoredMode);
    const [device, setDeviceState] = useState(readDevicePreferences);

    // The main app and companion strip can be open in separate windows on the same device.
    useEffect(() => {
        const applyStoredDisplay = (event: StorageEvent) => {
            if (event.storageArea !== window.localStorage) return;
            if (event.key === storageKey || event.key === null) setMode(readStoredMode());
            if (event.key === deviceDisplayStorageKey || event.key === null) setDeviceState(readDevicePreferences());
        };
        window.addEventListener('storage', applyStoredDisplay);
        return () => window.removeEventListener('storage', applyStoredDisplay);
    }, []);

    return { mode, setMode, device, setDeviceState };
};

/**
 * Owns the persisted colour mode (dark by default), provides the matching MUI theme and
 * mirrors the mode onto the document root for atlas.css and the Cratis Components tokens.
 * Also applies the selected workspace's accessibility preferences (text scale, contrast, reduced
 * motion); without them it follows the OS. Device overrides, when present, take precedence.
 */
export const AtlasThemeProvider = ({ children }: { children: ReactNode }) => {
    const { mode, setMode, device, setDeviceState } = useStoredDisplay();
    const [applied, apply] = useState<DisplayPreferences>();
    const osReducedMotion = useOsPreference('(prefers-reduced-motion: reduce)');
    const osMoreContrast = useOsPreference('(prefers-contrast: more)');
    const preferences = useMemo(() => ({ ...(applied ?? defaultDisplayPreferences), ...device }), [applied, device]);
    const explicitContrast = applied !== undefined || device?.contrast !== undefined;
    const resolved = useMemo(
        () => resolveDisplay(preferences, explicitContrast, osReducedMotion, osMoreContrast),
        [preferences, explicitContrast, osReducedMotion, osMoreContrast]);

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
        root.style.setProperty('--atlas-text-scale', String(resolved.textScale));
    }, [resolved]);

    useLayoutEffect(() => {
        const root = document.documentElement;
        root.dataset.density = preferences.rowDensity;
        root.dataset.chipIcons = preferences.chipIcons ? 'on' : 'off';
    }, [preferences.rowDensity, preferences.chipIcons]);

    const setDevice = useCallback((next: Partial<DisplayPreferences> | undefined) => { setDeviceState(next); writeDevicePreferences(next); }, [setDeviceState]);

    const toggle = useCallback(() => setMode(m => (m === ThemeMode.Dark ? ThemeMode.Light : ThemeMode.Dark)), [setMode]);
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
