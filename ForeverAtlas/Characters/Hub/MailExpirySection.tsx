// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Chip, Typography } from '@mui/material';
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
                    <Typography variant='body2'>
                        {format.fill(text.summary, { count: mine.mailCount, time: mine.earliestExpiresAt ? format.instant(mine.earliestExpiresAt) : unknownTime })}
                    </Typography>
                    {mine.hasCashOnDelivery && <Chip size='small' color='warning' label={text.cashOnDelivery} sx={{ alignSelf: 'flex-start' }} />}
                    {(mailboxAge.stale || (mine.earliestExpiresAt && new Date(mine.earliestExpiresAt) <= now)) && <Typography variant='caption' color='text.secondary'>{text.old}</Typography>}
                </>
            )}
        </HubSection>
    );
};
