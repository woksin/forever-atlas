// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Surface } from '@cratis/components/Common';
import { coins } from '../../Design/coins';
import { designText } from '../../Design/designText';
import { FoldedSection } from '../../Design/FoldedSection';
import { QueryState } from '../../Design/QueryState';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { GoldHistoriesInWorkspace } from './GoldHistory';
import type { GoldBalanceHistory } from './GoldHistory';
import { GoldHistoryChart } from './GoldHistoryChart';
import { LabeledDropdown } from '../../Design/LabeledDropdown';
import { goldHistoryText } from './goldHistoryText';
import '../Ledger.css';

interface GoldHistoryPanelProps {
    workspaceId: string;
    characterId?: string;
    ruleset?: string;
    folded?: boolean;
}

export const GoldHistoryPanel = ({ workspaceId, characterId, ruleset, folded = false }: GoldHistoryPanelProps) => {
    const text = useTranslation(goldHistoryText);
    const format = useMessageFormat();
    const { evidence } = useTranslation(designText);
    const [openChoice, setOpenChoice] = useState<boolean>();
    const titleId = useId();
    const [choice, setChoice] = useState('');
    const [result] = GoldHistoriesInWorkspace.use({
        workspaceId: Guid.parse(workspaceId), characterId: characterId ? Guid.parse(characterId) : undefined, ruleset,
    });
    const labelOf = (history: GoldBalanceHistory) => {
        const label = history.isAccount ? format.fill(text.account, { name: history.name, region: history.region, ruleset: history.ruleset }) : history.name;
        return history.isDemo ? format.fill(text.sample, { name: label }) : label;
    };
    const histories = (result.data ?? []).filter(history => history.workspaceId?.toString() === workspaceId &&
        (!characterId || (!history.isAccount && history.id?.toString() === characterId)) &&
        (!ruleset || history.ruleset.toLowerCase() === ruleset.toLowerCase()));
    const options = histories.map(history => ({ history, id: history.id.toString(), label: labelOf(history) }))
        .sort((a, b) => Number(b.history.isAccount) - Number(a.history.isAccount) || a.label.localeCompare(b.label, format.locale));
    const selected = options.find(option => option.id === choice) ?? options[0];

    const latest = result.isAuthorized && result.isSuccess
        ? selected?.history.points.reduce<string | undefined>((last, point) => !point.isGap && point.copper != null ? point.copper : last, undefined)
        : undefined;
    const problem = !result.isAuthorized || (result.isReady && !result.isPerforming && !result.isSuccess);
    const body = <>
        <p className='ledger-text ledger-text--secondary'>{text.intro}</p>
        <QueryState {...result} hasData={result.hasData} isEmpty={!selected} emptyMessage={text.empty}>
            {selected && (
                <>
                    {!characterId && <LabeledDropdown width='170px' label={text.scope} value={selected.id} onChange={setChoice}
                        options={options.map(option => ({ value: option.id, label: option.label }))} />}
                    {selected.history.isAccount && <p className='ledger-body-small ledger-text--secondary'>{text.accountNote}</p>}
                    <GoldHistoryChart key={selected.id} history={selected.history} label={selected.label} />
                </>
            )}
        </QueryState>
    </>;

    if (folded) return <FoldedSection title={<>{text.title}<span className='ledger-history-balance'>{latest == null ? evidence.unknown : coins(BigInt(latest), format.locale)}</span></>}
        level='h2' choice={openChoice} onChoose={setOpenChoice} sign={problem ? 'problem' : undefined}>
        {body}
    </FoldedSection>;

    return (
        <Surface as='section' className='ledger-panel' aria-labelledby={titleId}>
            <h2 id={titleId} className='ledger-heading'>{text.title}</h2>
            {body}
        </Surface>
    );
};
