// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Chip, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { StatementForWorkspace } from '../../Ledger/Statement/Statement';
import { categoryLabels } from '../../Ledger/labels';
import { formatSignedCopper } from '../../Design/Planning';
import { formatInstant } from '../../Farming/money';
import { HubProps, HubRows, HubSection } from './HubSection';

const top = 5;

/** Realized cash flows for this character. Estimated loot is never part of these numbers. */
export const LedgerSection = ({ characterId, workspaceId }: HubProps) => {
    const [result] = StatementForWorkspace.use({ workspaceId: Guid.parse(workspaceId) as never });
    const statement = result.hasData && result.data?.account ? result.data : undefined;
    const lines = (statement?.lines ?? []).filter(line => line.characterId?.toString() === characterId)
        .sort((a, b) => new Date(b.at).getTime() - new Date(a.at).getTime());
    const totals = statement?.perCharacter.find(entry => entry.characterId?.toString() === characterId);
    return (
        <HubSection
            title='Cash flow'
            isLoading={!result.hasData && result.isPerforming}
            freshness={lines.length > 0 ? 'fresh' : 'none'}
            observedAt={lines[0]?.at}
            howToImport='No cash flows are recorded for this character. Record entries on the Ledger; auction mail is read when the mailbox is imported.'
            link={{ to: `/ledger?character=${characterId}`, label: 'Open Ledger' }}>
            {totals && <Typography variant='body2'>Realized net {formatSignedCopper(totals.netCopper)} (income {formatSignedCopper(totals.incomeCopper)}, expenses {formatSignedCopper(totals.expenseCopper)}).</Typography>}
            {lines.some(line => line.isSample) && <Chip size='small' variant='outlined' label='Includes sample data' sx={{ alignSelf: 'flex-start' }} />}
            <HubRows label='Recent cash flows'>
                {lines.slice(0, top).map(line => (
                    <li key={line.key}>{formatInstant(line.at)} — {categoryLabels[line.category]}: {formatSignedCopper(line.signedCopper)}{line.description ? ` (${line.description})` : ''}</li>
                ))}
            </HubRows>
        </HubSection>
    );
};
