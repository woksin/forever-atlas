// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { Alert, Box, Button, Chip, Stack, Typography } from '@mui/material';
import { useState } from 'react';
import { QueryState } from '../../../../Design/QueryState';
import { useCharacterNames } from '../../../../Farming/useCharacterNames';
import { useLedgerLabels } from '../../../../Ledger/useLedgerLabels';
import { opportunitiesText } from '../../opportunitiesText';
import { useOpportunityFormat } from '../../Screener/useOpportunityFormat';
import { OutcomeForPlan, type OpportunityLedgerRow } from './Outcomes';
import { useOpportunityLedgerActions } from './useOpportunityLedgerActions';

interface PlanLedgerProps { workspaceId: Guid; planId: Guid; }

export const PlanLedgerDetails = (props: PlanLedgerProps) => {
    const { outcomes: text } = useTranslation(opportunitiesText);
    const [open, setOpen] = useState(false);
    return <Box>
        <Button size='small' aria-expanded={open} onClick={() => setOpen(value => !value)}>{text.title}</Button>
        {open && <PlanLedger {...props} />}
    </Box>;
};

const PlanLedger = ({ workspaceId, planId }: PlanLedgerProps) => {
    const { outcomes: text } = useTranslation(opportunitiesText);
    const { copper, format } = useOpportunityFormat();
    const [result] = OutcomeForPlan.use({ workspaceId, planId });
    const actions = useOpportunityLedgerActions(workspaceId, planId, text.failed);
    const outcome = result.data?.[0];
    return <QueryState {...result} isEmpty={result.hasData && !outcome} emptyMessage={text.noLinks}>
        {outcome && <Stack gap={1}>
            <Typography variant='body2'>{format.fill(text.realized, { amount: copper(outcome.realizedCopper) })}</Typography>
            <Typography variant='body2'>{format.fill(text.proceeds, { amount: copper(outcome.proceedsCopper) })}</Typography>
            <Typography variant='body2'>{format.fill(text.costs, { amount: copper(outcome.costsCopper) })}</Typography>
            {actions.error && <Alert severity='error'>{actions.error}</Alert>}
            <Typography variant='subtitle2'>{text.linked}</Typography>
            <CashRows workspaceId={workspaceId} rows={outcome.linked} empty={text.noLinks} action={text.unlink} busy={actions.busy} submit={actions.unlink} />
            <Typography variant='subtitle2'>{text.candidates}</Typography>
            <Typography variant='body2'>{text.intro}</Typography>
            <CashRows workspaceId={workspaceId} rows={outcome.candidates} empty={text.none} action={text.link} busy={actions.busy} submit={actions.link} />
        </Stack>}
    </QueryState>;
};

interface CashRowsProps {
    workspaceId: Guid;
    rows: OpportunityLedgerRow[];
    empty: string;
    action: string;
    busy: boolean;
    submit: (id: string) => Promise<void>;
}

const CashRows = ({ workspaceId, rows, empty, action, busy, submit }: CashRowsProps) => {
    const { outcomes: text } = useTranslation(opportunitiesText);
    const { copper, format } = useOpportunityFormat();
    const { originLabels } = useLedgerLabels();
    const { nameOf } = useCharacterNames(String(workspaceId));
    if (!rows.length) return <Typography variant='body2'>{empty}</Typography>;
    return <Stack component='ul' gap={0.5} sx={{ pl: 2, my: 0 }}>
        {rows.map(row => <li key={row.ledgerEntryId}>
            <Stack direction='row' alignItems='center' flexWrap='wrap' gap={1}>
                <Typography variant='body2'>{row.origin == null ? row.ledgerEntryId : [originLabels[row.origin],
                    row.description, nameOf(row.characterId), row.at && format.instant(row.at)].filter(Boolean).join(' · ')}</Typography>
                <Typography variant='body2'>{row.copper == null ? text.missing : copper(row.copper)}</Typography>
                {row.suggested && <Chip size='small' label={text.suggested} />}
                <Button size='small' disabled={busy} onClick={() => void submit(row.ledgerEntryId)}>{action}</Button>
            </Stack>
        </li>)}
    </Stack>;
};
