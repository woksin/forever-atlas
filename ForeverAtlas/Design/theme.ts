// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { createTheme, Theme } from '@mui/material/styles';
import { atlasHighContrastPalettes, atlasLayout, atlasPalettes, atlasRadius, atlasTypography } from './tokens';
import { ThemeMode } from './ThemeMode';
import { ResolvedDisplay } from './DisplayPreferences';

const standardDisplay: ResolvedDisplay = { reduceMotion: false, highContrast: false, textScale: 1 };
const noDurations = { shortest: 0, shorter: 0, short: 0, standard: 0, complex: 0, enteringScreen: 0, leavingScreen: 0 };

export const createAtlasTheme = (mode: ThemeMode, display: ResolvedDisplay = standardDisplay): Theme => {
    const p = (display.highContrast ? atlasHighContrastPalettes : atlasPalettes)[mode];
    return createTheme({
        breakpoints: { values: { xs: 0, sm: 600, md: atlasLayout.drawerBreakpoint, lg: 1280, xl: 1536 } },
        palette: {
            mode,
            primary: { main: p.primary, contrastText: p.onPrimary },
            success: { main: p.positive },
            error: { main: p.negative },
            info: { main: p.information },
            background: { default: p.canvas, paper: p.panel },
            text: { primary: p.text, secondary: p.secondary, disabled: p.muted },
            divider: p.border,
        },
        ...(display.reduceMotion ? { transitions: { create: () => 'none', duration: noDurations } } : {}),
        shape: { borderRadius: atlasRadius.medium },
        typography: {
            fontFamily: atlasTypography.family,
            fontSize: atlasTypography.body * display.textScale,
            h1: { fontSize: atlasTypography.heading * display.textScale, fontWeight: 730, letterSpacing: '-0.03em' },
            button: { textTransform: 'none', fontWeight: 600 },
        },
        components: {
            MuiCssBaseline: {
                styleOverrides: {
                    body: { fontVariantNumeric: 'tabular-nums', lineHeight: atlasTypography.lineHeight },
                },
            },
            MuiPaper: { styleOverrides: { root: { backgroundImage: 'none' } } },
            MuiButtonBase: {
                defaultProps: { disableRipple: display.reduceMotion },
                styleOverrides: {
                    root: {
                        '&.Mui-focusVisible': { outline: `${display.highContrast ? 3 : 2}px solid ${p.information}`, outlineOffset: 2 },
                    },
                },
            },
        },
    });
};
