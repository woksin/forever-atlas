// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { withViewModel, type IViewContext } from '@cratis/arc.react.mvvm';
import { Checkbox, ComboBox, Surface } from '@cratis/components/Common';
import { Dropdown } from '@cratis/components/Dropdown';
import { useId, useMemo } from 'react';
import { useMarketFormat } from '../../../Market/useMarketFormat';
import type { CollectionProgress } from './Progress';
import { WhoStillNeedsItViewModel, kinds, type Kind } from './WhoStillNeedsItViewModel';
import { collectionProgressText } from './collectionProgressText';
import './WhoStillNeedsIt.css';

export const WhoStillNeedsIt = withViewModel(WhoStillNeedsItViewModel, (
    { props: { rows }, viewModel }: IViewContext<WhoStillNeedsItViewModel, { rows: CollectionProgress[] }>,
) => {
    const { needs, unknown } = useTranslation(collectionProgressText);
    const { format, dateTime, relative } = useMarketFormat();
    const titleId = useId();
    const { kind, assumeMissing } = viewModel;
    const { rulesets, activeRuleset, options, selected, characters } = viewModel.lookup(rows);
    const rulesetId = useId();
    const kindId = useId();
    const itemId = useId();
    const itemOptions = useMemo(() => options.map(option => ({ key: String(option.id), label: option.label })), [options]);
    return <Surface as='section' aria-labelledby={titleId} className='who-still-needs-it'>
        <h3 id={titleId} className='who-still-needs-it__title'>{needs.title}</h3>
        <p className='who-still-needs-it__coverage'>{needs.coverage}</p>
        {rulesets.length > 1 && <div className='who-still-needs-it__field'>
            <label id={`${rulesetId}-label`} htmlFor={rulesetId}>{needs.ruleset}</label>
            <Dropdown<string | null> id={rulesetId} aria-labelledby={`${rulesetId}-label`} placeholder='' value={activeRuleset}
                onChange={next => { if (next != null) viewModel.selectRuleset(next); }}
                options={rulesets.map(key => ({ value: key, label: key }))} />
        </div>}
        <div className='who-still-needs-it__field'>
            <label id={`${kindId}-label`} htmlFor={kindId}>{needs.kind}</label>
            <Dropdown<string | null> id={kindId} aria-labelledby={`${kindId}-label`} placeholder='' value={kind}
                onChange={next => { if (next != null) viewModel.selectKind(next as Kind); }}
                options={kinds.map(key => ({ value: key, label: needs.kinds[key] }))} />
        </div>
        <div className='who-still-needs-it__field'>
            <label htmlFor={itemId}>{needs.item}</label>
            <ComboBox id={itemId} options={itemOptions} value={selected ? String(selected.id) : null} emptyMessage={needs.empty}
                onChange={key => viewModel.selectItem(key === null ? null : Number(key))} />
        </div>
        {selected && <Checkbox label={needs.assumeMissing} checked={assumeMissing}
            onChange={checked => viewModel.setAssumeMissing(checked)} />}
        {selected && <ul className='who-still-needs-it__characters'>
            {characters.map(({ row, characterId, state, observedAt }) => <li key={characterId.toString()}>
                {format.fill(needs.character, { name: row.character ?? unknown, account: row.accountAlias ?? unknown, ruleset: row.ruleset ?? unknown })}
                {' · '}{observedAt ? format.fill(needs.withEvidence, {
                    state: needs[state], source: needs.sources[kind], time: dateTime(observedAt),
                    age: relative(observedAt),
                }) : needs[state]}
            </li>)}
        </ul>}
    </Surface>;
});
