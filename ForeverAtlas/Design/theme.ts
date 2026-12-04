// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { createTheme, Theme } from '@mui/material/styles';
import { atlasLayout, atlasPalettes, atlasRadius, atlasTypography } from './tokens';
import { ThemeMode } from './ThemeMode';

export const createAtlasTheme = (mode: ThemeMode): Theme => {
    const p = atlasPalettes[mode];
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
        shape: { borderRadius: atlasRadius.medium },
        typography: {
            fontFamily: atlasTypography.family,
            fontSize: atlasTypography.body,
            h1: { fontSize: atlasTypography.heading, fontWeight: 730, letterSpacing: '-0.03em' },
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
                styleOverrides: {
                    root: {
                        '&.Mui-focusVisible': { outline: `2px solid ${p.information}`, outlineOffset: 2 },
                    },
                },
            },
        },
    });
};
