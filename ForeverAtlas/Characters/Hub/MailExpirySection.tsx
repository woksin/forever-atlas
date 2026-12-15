// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { RuleHelp } from '../../RuleHelp/RuleHelp';
import { useTranslation } from '@cratis/arc.react';
import { Tag } from '@cratis/components/Display';
import { Guid } from '@cratis/fundamentals';
import { MailExpiriesInWorkspace } from '../../Agenda/Mailbox/Expiring/Expiring';
import { useEvidenceAgeLimits } from '../../Design/EvidenceAgeContext';
import { assessEvidenceAge } from '../../Design/evidence';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { charactersText } from '../charactersText';
import { freshnessOf } from './freshness';
import { HubProps, HubSection } from './HubSection';

/** The earliest known mail expiry for this character. Mail may have been collected since the snapshot. */
export const MailExpirySection = ({ characterId, workspaceId }: HubProps) => {
    const { hub } = useTranslation(charactersText);
    const text = hub.mail;
    const unknownTime = hub.unknownTime;
    const format = useMessageFormat();
    const [result] = MailExpiriesInWorkspace.use({ workspaceId: Guid.parse(workspaceId) });
    const mine = result.data.find(expiry => expiry.characterId.toString() === characterId);
    const now = new Date();
    const mailboxAge = assessEvidenceAge(mine?.observedAt, 'mailbox', useEvidenceAgeLimits(), now);
    return (
        <HubSection
            title={text.title}
            isLoading={!result.hasData && result.isPerforming}
            freshness={freshnessOf(mine?.observedAt, mine?.completeness)}
            observedAt={mine?.observedAt}
            evidenceSource='mailbox'
            howToImport={text.howToImport}
            link={{ to: `/agenda?character=${characterId}`, label: text.open }}>
            {mine && (
                <>
                    <p className='hub-section__text'>
                        {format.fill(text.summary, { count: mine.mailCount, time: mine.earliestExpiresAt ? format.instant(mine.earliestExpiresAt) : unknownTime })}
                        <RuleHelp rule='mail-return-time' />
                    </p>
                    {mine.hasCashOnDelivery && <Tag severity='warn' value={text.cashOnDelivery} className='hub-section__tag' />}
                    {(mailboxAge.stale || (mine.earliestExpiresAt && new Date(mine.earliestExpiresAt) <= now)) && <span className='hub-section__caption'>{text.old}</span>}
                </>
            )}
        </HubSection>
    );
};
