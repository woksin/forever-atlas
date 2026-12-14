// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { ReactNode } from 'react';
import { Surface } from '@cratis/components/Common';
// The "one answer first" look is defined once, with the Today headline (B-577, ADR 0359).
import '../Today/Advice/Current/ActivityViews.css';

export interface HeadlineAlternative {
    key: string;
    title: string;
    value: string;
    /** Spoken name of the button, such as "Make X the headline". */
    ariaLabel: string;
}

export interface HeadlineCardProps {
    ariaLabel: string;
    label: string;
    /** Omitted when the page already names the subject. */
    title?: ReactNode;
    /** The one large figure. */
    value: string;
    valueTitle?: string;
    /** What the figure was calculated from. */
    basis: string;
    alternativesLabel?: string;
    alternatives?: readonly HeadlineAlternative[];
    onChoose?: (key: string) => void;
    children?: ReactNode;
}

/** A headline card: the one answer in large type, what it rests on, and optionally a few one-click alternatives. */
export const HeadlineCard = ({ ariaLabel, label, title, value, valueTitle, basis, alternativesLabel, alternatives = [], onChoose, children }: HeadlineCardProps) => (
    <Surface as='section' className='activity-views__hero' aria-label={ariaLabel}>
        <span className='activity-views__hero-label'>{label}</span>
        {title && <h2 className='activity-views__hero-title'>{title}</h2>}
        <p className='activity-views__headline-value' title={valueTitle}>{value}</p>
        <p className='activity-views__basis'>{basis}</p>
        {children}
        {alternatives.length > 0 && (
            <div className='activity-views__alternatives'>
                <span className='activity-views__hero-label'>{alternativesLabel}</span>
                <ul className='activity-views__alternative-list'>
                    {alternatives.map(alternative => (
                        <li key={alternative.key}>
                            <button type='button' className='activity-views__alternative' aria-label={alternative.ariaLabel} onClick={() => onChoose?.(alternative.key)}>
                                <span className='activity-views__alternative-title'>{alternative.title}</span>
                                <span>{alternative.value}</span>
                            </button>
                        </li>
                    ))}
                </ul>
            </div>
        )}
    </Surface>
);
