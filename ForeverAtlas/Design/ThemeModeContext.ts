// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { createContext } from 'react';
import { ThemeMode } from './ThemeMode';

export interface ThemeModeContextValue {
    mode: ThemeMode;
    toggle: () => void;
}

export const ThemeModeContext = createContext<ThemeModeContextValue | null>(null);
