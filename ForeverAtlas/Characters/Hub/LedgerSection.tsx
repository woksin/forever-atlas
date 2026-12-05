// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Chip, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { StatementForWorkspace } from '../../Ledger/Statement/Statement';
import { useLedgerLabels } from '../../Ledger/useLedgerLabels';
import { formatSignedCopper } from '../../Design/Planning';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { charactersText } from '../charactersText';
import { HubProps, HubRows, HubSection } from './HubSection';

const top = 5;

/** Realized cash flows for this character. Estimated loot is never part of these numbers. */
export const LedgerSection = ({ characterId, workspaceId }: HubProps) => {
    const { hub: { ledger: text } } = useTranslation(charactersText);
    const { categoryLabels } = useLedgerLabels();
    const format = useMessageFormat();
    const signed = (copper: number) => formatSignedCopper(copper, format.locale);
    const [result] = StatementForWorkspace.use({ workspaceId: Guid.parse(workspaceId) as never });
    const statement = result.hasData && result.data?.account ? result.data : undefined;
    const lines = (statement?.lines ?? []).filter(line => line.characterId?.toString() === characterId)
        .sort((a, b) => new Date(b.at).getTime() - new Date(a.at).getTime());
    const totals = statement?.perCharacter.find(entry => entry.characterId?.toString() === characterId);
    return (
        <HubSection
            title={text.title}
            isLoading={!result.hasData && result.isPerforming}
            freshness={lines.length > 0 ? 'fresh' : 'none'}
            observedAt={lines[0]?.at}
            howToImport={text.howToImport}
            link={{ to: `/ledger?character=${characterId}`, label: text.open }}>
            {totals && <Typography variant='body2'>{format.fill(text.totals, { net: signed(totals.netCopper), income: signed(totals.incomeCopper), expenses: signed(totals.expenseCopper) })}</Typography>}
            {lines.some(line => line.isSample) && <Chip size='small' variant='outlined' label={text.sample} sx={{ alignSelf: 'flex-start' }} />}
            <HubRows label={text.ariaLabel}>
                {lines.slice(0, top).map(line => (
                    <li key={line.key}>{format.fill(text.row, { time: format.instant(line.at), category: categoryLabels[line.category], amount: signed(line.signedCopper), description: line.description ? format.fill(text.description, { description: line.description }) : '' })}</li>
                ))}
            </HubRows>
        </HubSection>
    );
};
