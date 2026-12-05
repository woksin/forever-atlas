// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { createContext, useContext } from 'react';
import { DisplayPreferences, ResolvedDisplay } from './DisplayPreferences';

export interface AccessibilityContextValue {
    preferences: DisplayPreferences;
    resolved: ResolvedDisplay;
    /** Replaces the applied preferences; `undefined` returns to the OS defaults. */
    apply: (preferences: DisplayPreferences | undefined) => void;
    /** Preferences stored on this device only. */
    device: Partial<DisplayPreferences> | undefined;
    setDevice: (preferences: Partial<DisplayPreferences> | undefined) => void;
}

export const AccessibilityContext = createContext<AccessibilityContextValue | null>(null);

export const useAccessibility = (): AccessibilityContextValue => {
    const value = useContext(AccessibilityContext);
    if (value === null) {
        throw new Error('useAccessibility must be used inside AtlasThemeProvider.');
    }
    return value;
};
