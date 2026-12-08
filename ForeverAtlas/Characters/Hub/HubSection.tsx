// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ReactNode, useId } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Surface } from '@cratis/components/Common';
import { Tag } from '@cratis/components/Display';
import { AtlasLinkButton } from '../../Design/AtlasLink';
import { Freshness } from './freshness';
import { assessEvidenceAge, evidenceAgeMarkers, type EvidenceSource } from '../../Design/evidence';
import { useEvidenceAgeLimits } from '../../Design/EvidenceAgeContext';
import { formatRelative } from '../../Design/format';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { charactersText } from '../charactersText';
import './CharacterHub.css';

export interface HubSectionProps {
    title: string;
    freshness: Freshness;
    observedAt?: Date | string;
    evidenceSource?: EvidenceSource;
    /** What to do to get data when nothing was imported. */
    howToImport: string;
    link?: { to: string; label: string };
    /** Shown while the section's own data is still loading. */
    isLoading?: boolean;
    children?: ReactNode;
    footer?: ReactNode;
}

/** A compact hub section: title, freshness chip, the top rows, and a link to the page that owns the data. Never an empty box. */
export const HubSection = ({ title, freshness: coverage, observedAt, evidenceSource = 'characterSection', howToImport, link, isLoading, children, footer }: HubSectionProps) => {
    const { hub: text } = useTranslation(charactersText);
    const format = useMessageFormat();
    const headingId = useId();
    const assessment = assessEvidenceAge(observedAt, evidenceSource, useEvidenceAgeLimits());
    const freshness = coverage === 'none' ? coverage : assessment.stale ? 'stale' : 'fresh';
    const markers = evidenceAgeMarkers(assessment, format.locale);
    const relative = formatRelative(observedAt, undefined, format.locale);
    return (
        <Surface as='section' aria-labelledby={headingId} className='hub-section'>
            <div className='hub-section__header'>
                <h2 id={headingId} className='hub-section__title'>{title}</h2>
                {!isLoading && freshness === 'none' && <Tag severity='secondary' value={text.noData} />}
                {!isLoading && freshness === 'stale' && <Tag severity='warn' value={format.fill(text.stale, { time: relative })} />}
                {!isLoading && freshness === 'fresh' && <Tag severity='success' value={format.fill(text.observed, { time: relative })} />}
            </div>
            {!isLoading && markers.length > 0 && <span className='hub-section__caption'>{markers.join(' · ')}</span>}
            {isLoading && <p className='hub-section__text hub-section__text--secondary'>{text.loading}</p>}
            {!isLoading && freshness === 'none' && <p className='hub-section__text hub-section__text--secondary'>{howToImport}</p>}
            {!isLoading && freshness !== 'none' && children}
            {footer}
            {link && <AtlasLinkButton to={link.to} size='small' variant='ghost' style={{ alignSelf: 'flex-start' }}>{link.label}</AtlasLinkButton>}
        </Surface>
    );
};

export const HubRows = ({ label, children }: { label: string; children: ReactNode }) => (
    <ul aria-label={label} className='hub-rows'>{children}</ul>
);

export interface HubProps { characterId: string; workspaceId: string }
