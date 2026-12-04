// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useContext } from 'react';
import { ThemeModeContext, ThemeModeContextValue } from './ThemeModeContext';

export const useThemeMode = (): ThemeModeContextValue => {
    const value = useContext(ThemeModeContext);
    if (value === null) {
        throw new Error('useThemeMode must be used inside AtlasThemeProvider.');
    }
    return value;
};
