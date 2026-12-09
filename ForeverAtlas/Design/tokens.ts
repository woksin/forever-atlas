// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { AtlasPalette } from './AtlasPalette';
import { ThemeMode } from './ThemeMode';

// Mirrors docs/design/design-tokens.json (product-owned names, not Cratis API names).
export const atlasPalettes: Record<ThemeMode, AtlasPalette> = {
    [ThemeMode.Dark]: {
        canvas: '#0B1119',
        navigation: '#0E1620',
        panel: '#131E2A',
        elevated: '#192635',
        border: '#29394A',
        text: '#E7EEF5',
        secondary: '#A4B5C8',
        muted: '#8396AB',
        primary: '#E4B76D',
        positive: '#59C6B1',
        negative: '#F08E86',
        information: '#82A9F6',
        onPrimary: '#19212B',
    },
    [ThemeMode.Light]: {
        canvas: '#F4F6F9',
        navigation: '#FFFFFF',
        panel: '#FFFFFF',
        elevated: '#EBF0F5',
        border: '#D3DCE6',
        text: '#142538',
        secondary: '#40586E',
        muted: '#53677C',
        primary: '#805315',
        positive: '#176B60',
        negative: '#A72D36',
        information: '#315CA2',
        onPrimary: '#FFFFFF',
    },
};

/** High-contrast variants: near-black or near-white surfaces, full-strength text and borders. Not part of design-tokens.json. */
export const atlasHighContrastPalettes: Record<ThemeMode, AtlasPalette> = {
    [ThemeMode.Dark]: {
        canvas: '#000000',
        navigation: '#000000',
        panel: '#000000',
        elevated: '#0A0A0A',
        border: '#FFFFFF',
        text: '#FFFFFF',
        secondary: '#F0F0F0',
        muted: '#D8D8D8',
        primary: '#FFD27A',
        positive: '#7DF0D6',
        negative: '#FFB1AA',
        information: '#A9C6FF',
        onPrimary: '#000000',
    },
    [ThemeMode.Light]: {
        canvas: '#FFFFFF',
        navigation: '#FFFFFF',
        panel: '#FFFFFF',
        elevated: '#F2F2F2',
        border: '#000000',
        text: '#000000',
        secondary: '#1A1A1A',
        muted: '#333333',
        primary: '#5C3500',
        positive: '#005247',
        negative: '#8A0014',
        information: '#00378F',
        onPrimary: '#FFFFFF',
    },
};

export const atlasSpacing = [4, 8, 12, 16, 20, 24, 32, 48] as const;
export const atlasRadius = { small: 6, medium: 10, large: 14 } as const;
export const atlasTypography = {
    family: 'Inter, system-ui, -apple-system, BlinkMacSystemFont, "Segoe UI", sans-serif',
    body: 14,
    table: 13,
    caption: 12,
    heading: 28,
    metric: 29,
    lineHeight: 1.5,
} as const;
export const atlasLayout = {
    sidebar: 228,
    topbar: 64,
    contentPaddingDesktop: 28,
    contentPaddingMobile: 16,
    maximumContentWidth: 1800,
    /** Below this viewport width the sidebar becomes a drawer. */
    drawerBreakpoint: 1024,
} as const;
