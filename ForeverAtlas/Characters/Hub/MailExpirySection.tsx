// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Chip, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { MailExpiriesInWorkspace } from '../../Agenda/Mailbox/Expiring/Expiring';
import { formatInstant } from '../../Farming/money';
import { freshnessOf } from './freshness';
import { HubProps, HubSection } from './HubSection';

/** The earliest known mail expiry for this character. Mail may have been collected since the snapshot. */
export const MailExpirySection = ({ characterId, workspaceId }: HubProps) => {
    const [result] = MailExpiriesInWorkspace.use({ workspaceId: Guid.parse(workspaceId) });
    const mine = result.data.find(expiry => expiry.characterId.toString() === characterId);
    return (
        <HubSection
            title='Mail expiry'
            isLoading={!result.hasData && result.isPerforming}
            freshness={freshnessOf(mine?.observedAt, mine?.completeness)}
            observedAt={mine?.observedAt}
            howToImport='No mailbox was imported with expiry times. Open the mailbox in game with the addon enabled, then export again.'
            link={{ to: `/agenda?character=${characterId}`, label: 'Open Agenda' }}>
            {mine && (
                <>
                    <Typography variant='body2'>
                        {mine.mailCount} mail with attachments or money; earliest expires {formatInstant(mine.earliestExpiresAt)}.
                    </Typography>
                    {mine.hasCashOnDelivery && <Chip size='small' color='warning' label='Cash on delivery' sx={{ alignSelf: 'flex-start' }} />}
                    {mine.isStale && <Typography variant='caption' color='text.secondary'>The snapshot is old; some of this mail may already be collected or gone.</Typography>}
                </>
            )}
        </HubSection>
    );
};
