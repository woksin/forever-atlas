// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import type { Guid } from '@cratis/fundamentals';
import { Button } from '@cratis/components/Common';
import { Message, Tag } from '@cratis/components/Display';
import { useState } from 'react';
import { QueryState } from '../../../../Design/QueryState';
import { useCharacterNames } from '../../../../Farming/useCharacterNames';
import { useLedgerLabels } from '../../../../Ledger/useLedgerLabels';
import { opportunitiesText } from '../../opportunitiesText';
import { useOpportunityFormat } from '../../Screener/useOpportunityFormat';
import '../../opportunities.css';
import { OutcomeForPlan, type OpportunityLedgerRow } from './Outcomes';
import { LinkOpportunityLedgerEntry } from '../Linking/Linking';
import { UnlinkOpportunityLedgerEntry } from '../Unlinking/Unlinking';
import { PlanLedgerViewModel } from './PlanLedgerViewModel';

interface PlanLedgerProps { workspaceId: Guid; planId: Guid; }

export const PlanLedgerDetails = (props: PlanLedgerProps) => {
    const { outcomes: text } = useTranslation(opportunitiesText);
    const [open, setOpen] = useState(false);
    return <div>
        <Button size='small' aria-expanded={open} onClick={() => setOpen(value => !value)}>{text.title}</Button>
        {open && <PlanLedger {...props} />}
    </div>;
};

const PlanLedger = withViewModel<PlanLedgerViewModel, PlanLedgerProps>(PlanLedgerViewModel, ({ viewModel, props: { workspaceId, planId } }) => {
    const { outcomes: text } = useTranslation(opportunitiesText);
    const { copper, format } = useOpportunityFormat();
    const [result] = OutcomeForPlan.use({ workspaceId, planId });
    const [link] = LinkOpportunityLedgerEntry.use({ workspaceId, planId });
    const [unlink] = UnlinkOpportunityLedgerEntry.use({ workspaceId, planId });
    const actions = {
        error: viewModel.error, busy: viewModel.busy,
        link: (id: string) => viewModel.submit(link, id, text.failed),
        unlink: (id: string) => viewModel.submit(unlink, id, text.failed),
    };
    const outcome = result.data?.[0];
    return <QueryState {...result} hasData={result.hasData} isEmpty={result.hasData && !outcome} emptyMessage={text.noLinks}>
        {outcome && <div className='opportunities-stack'>
            <p className='opportunities-text'>{format.fill(text.realized, { amount: copper(outcome.realizedCopper) })}</p>
            <p className='opportunities-text'>{format.fill(text.proceeds, { amount: copper(outcome.proceedsCopper) })}</p>
            <p className='opportunities-text'>{format.fill(text.costs, { amount: copper(outcome.costsCopper) })}</p>
            {actions.error && <Message severity='error' text={actions.error} />}
            <h5 className='opportunities-heading opportunities-heading--6'>{text.linked}</h5>
            <CashRows workspaceId={workspaceId} rows={outcome.linked} empty={text.noLinks} action={text.unlink} busy={actions.busy} submit={actions.unlink} />
            <h5 className='opportunities-heading opportunities-heading--6'>{text.candidates}</h5>
            <p className='opportunities-text'>{text.intro}</p>
            <CashRows workspaceId={workspaceId} rows={outcome.candidates} empty={text.none} action={text.link} busy={actions.busy} submit={actions.link} />
        </div>}
    </QueryState>;
});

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
    if (!rows.length) return <p className='opportunities-text'>{empty}</p>;
    return <ul className='opportunities-list opportunities-list--tight'>
        {rows.map(row => <li key={row.ledgerEntryId}>
            <div className='opportunities-row'>
                <span>{row.origin == null ? row.ledgerEntryId : [originLabels[row.origin],
                    row.description, nameOf(row.characterId), row.at && format.instant(row.at)].filter(Boolean).join(' · ')}</span>
                <span>{row.copper == null ? text.missing : copper(row.copper)}</span>
                {row.suggested && <Tag severity='secondary' value={text.suggested} />}
                <Button size='small' disabled={busy} onClick={() => void submit(row.ledgerEntryId)}>{action}</Button>
            </div>
        </li>)}
    </ul>;
};
