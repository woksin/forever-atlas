// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Surface } from '@cratis/components/Common';
import { Message, Tag } from '@cratis/components/Display';
import { fillTemplate } from '../Localization/fillTemplate';
import { ContentTimelineEntry } from './Timeline/Listing/Listing';
import { ContentFactKind } from './ContentFactKind';
import { ContentFactStatus } from './ContentFactStatus';
import { FactStatusChip, FixtureChip } from './FactStatusChip';
import { ContentImpactView } from './Impact/Graph/ContentImpactView';
import { VerifyFactForm } from './Facts/Verifying/VerifyFactForm';
import { RejectFactForm } from './Facts/Rejecting/RejectFactForm';
import { RescheduleReleaseForm } from './Timeline/Rescheduling/RescheduleReleaseForm';
import { CancelReleaseButton } from './Timeline/Cancellation/CancelReleaseButton';
import { contentText } from './contentText';
import { drivesPlans, factKindLabels, formatInstant } from './labels';
import './ContentReadViews.css';

const reviewer = 'Local reviewer';

export interface ContentFactPanelProps {
    fact?: ContentTimelineEntry;
}

/** One fact: status, audit trail, review actions and its impact. */
export const ContentFactPanel = ({ fact }: ContentFactPanelProps) => {
    const { common, labels, factPanel } = useTranslation(contentText);
    if (!fact) return <p className='content-read-secondary'>{factPanel.select}</p>;
    const factId = fact.id.toString();
    const proposed = fact.proposedEffectiveAt ? new Date(fact.proposedEffectiveAt).toISOString().slice(0, 16) : '';

    return (
        <Surface className='content-read-surface content-read-padded content-read-stack'>
            <div className='content-read-summary'>
                <h2 className='content-fact-title'>{fact.assertion}</h2>
                <Tag className='content-read-tag content-read-tag--outline' rounded value={factKindLabels(labels.factKind)[fact.kind]} />
                <FactStatusChip status={fact.status} />
                {fact.isFixture && <FixtureChip />}
            </div>
            <p className='content-read-body content-read-secondary'>{fillTemplate(factPanel.effective, { effective: formatInstant(fact.effectiveAt, common.unknown), verified: formatInstant(fact.verifiedAt, common.unknown) })}</p>
            <div>
                <h3 className='content-read-overline'>{factPanel.audit}</h3>
                <ul className='content-read-list content-read-body' role='list'>
                    {[...fact.audit].map((entry, index) => (
                        <li key={index}>{fillTemplate(factPanel.auditEntry, { at: formatInstant(entry.at, common.unknown), by: entry.by, action: entry.action })}{entry.note ? ` · ${entry.note}` : ''}</li>
                    ))}
                </ul>
            </div>
            {fact.status === ContentFactStatus.tentative && (
                <div className='content-fact-actions'>
                    <VerifyFactForm factId={factId} reviewer={reviewer} proposedEffectiveAt={proposed} />
                    <RejectFactForm factId={factId} reviewer={reviewer} />
                </div>
            )}
            {fact.kind === ContentFactKind.release && drivesPlans(fact.status) && (
                <div key={factId} className='content-fact-actions'>
                    <RescheduleReleaseForm factId={factId} reviewer={reviewer} />
                    <CancelReleaseButton factId={factId} reviewer={reviewer} />
                </div>
            )}
            <hr className='content-fact-divider' />
            <h3 className='content-fact-impact-heading'>{factPanel.impact}</h3>
            <ContentImpactView factId={factId} />
        </Surface>
    );
};

export const FixtureNotice = () => {
    const { factPanel } = useTranslation(contentText);
    return <div role='alert'><Message className='content-read-message' severity='info' text={factPanel.fixtureNotice} live={false} /></div>;
};
