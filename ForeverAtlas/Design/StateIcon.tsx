// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ReactElement } from 'react';
import { useAccessibility } from './AccessibilityContext';

/** Shape of a state glyph. Each shape differs, so the state reads without colour. */
export type StateShape = 'good' | 'partial' | 'attention' | 'bad' | 'neutral';

const glyphs: Record<StateShape, string> = {
    good: '✓',
    partial: '◐',
    attention: '!',
    bad: '✕',
    neutral: '○',
};

/**
 * The Chip `icon` for a state when the device preference "chips show icon" is on; otherwise undefined,
 * so chips keep their default appearance. The chip label always states the state in words as well.
 */
export const useStateIcon = (shape: StateShape): ReactElement | undefined => {
    const { device } = useAccessibility();
    return device?.chipIcons ? <span aria-hidden='true' style={{ fontWeight: 700, paddingLeft: 6 }}>{glyphs[shape]}</span> : undefined;
};
