// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { ReactNode } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { designText } from './designText';
import './AboutNumbers.css';

/**
 * The longer explanation behind a panel's figures, closed until asked for. Keep anything that changes how a
 * figure reads in the visible text beside it. The explanation is always printed.
 */
export const AboutNumbers = ({ summary, children }: { summary?: string; children: ReactNode }) => {
    const { about } = useTranslation(designText);
    return (
        <>
            <details className='about-numbers atlas-no-print'>
                <summary className='about-numbers__summary'>{summary ?? about.numbers}</summary>
                <p className='about-numbers__text'>{children}</p>
            </details>
            {/* A closed disclosure does not print, so paper gets its own copy. */}
            <p className='about-numbers__print'>{children}</p>
        </>
    );
};
