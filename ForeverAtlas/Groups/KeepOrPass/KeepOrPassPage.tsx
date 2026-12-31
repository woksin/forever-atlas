// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { useSearchParams } from 'react-router-dom';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { AtlasLink } from '../../Design/AtlasLink';
import { LabeledTextInput } from '../../Design/LabeledTextInput';
import { parseEstimate } from '../../Farming/DropAttempts/Tracking/dropAttemptText';
import { itemName, useItemNames } from '../../Inventory/ItemCatalog/Listing/ItemLabel';
import { useSelectedWorkspace } from '../../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { CopyMessage } from '../CopyMessage/CopyMessage';
import { parseWhole, readTarget, weeksToEvenChance, type NextTime } from './keepOrPass';
import { keepMessage, passMessage } from './keepOrPassMessages';
import { keepOrPassText } from './keepOrPassText';
import { PassingNow } from './PassingNow';
import '../../Agenda/agenda.css';
import './KeepOrPassPage.css';

/** What passing on a won item means for the player, with their own estimates. Nothing is stored and nothing is recommended. */
export const KeepOrPassPage = () => {
    const [params] = useSearchParams();
    // Another target in the address is another question, so the form starts over.
    return <KeepOrPassForm key={params.toString()} params={params} />;
};

const KeepOrPassForm = ({ params }: { params: URLSearchParams }) => {
    const text = useTranslation(keepOrPassText);
    const { selected: workspace } = useSelectedWorkspace();
    const names = useItemNames(workspace && Guid.parse(workspace.id.toString()));
    const target = readTarget(params);
    // Item names arrive after the first render, so a field follows the link until the player types in it.
    const [typedItem, setItem] = useState<string>();
    const [typedWearing, setWearing] = useState<string>();
    const [rankText, setRank] = useState(target?.rank?.toString() ?? '');
    const [chanceText, setChance] = useState('');
    const [runsText, setRuns] = useState('1');
    const [othersText, setOthers] = useState('1');

    const item = typedItem ?? (target ? itemName(target.itemId, names) : '');
    const wearing = typedWearing ?? (target?.wearingId ? itemName(target.wearingId, names) : '');
    const rank = parseWhole(rankText, 1, 99);
    const dropChance = parseEstimate(chanceText);
    const runsPerWeek = parseWhole(runsText, 1, 100);
    const others = parseWhole(othersText, 0, 39);
    const next: NextTime | undefined = dropChance && runsPerWeek !== undefined && others !== undefined ? { dropChance, runsPerWeek, others } : undefined;
    const facts = { item: item.trim(), rank, wearing: wearing.trim(), evenWeeks: next && weeksToEvenChance(next) };
    const [beforeLink, afterLink] = text.stepAside.split('{link}');

    return (
        <section className='agenda-stack agenda-stack--loose keep-or-pass'>
            <h1 className='agenda-title'>{text.title}</h1>
            <p className='agenda-text agenda-secondary'>{text.intro}</p>
            <p className='agenda-text'>{text.yours}</p>
            <div className='agenda-stack'>
                <LabeledTextInput label={text.item} value={item} onChange={setItem} maxLength={120} autoComplete='off' />
                <LabeledTextInput label={text.wearing} help={text.wearingHelp} value={wearing} onChange={setWearing} maxLength={120} autoComplete='off' />
                <LabeledTextInput label={text.rank} help={text.rankHelp} value={rankText} onChange={setRank} width='160px' inputMode='numeric' autoComplete='off'
                    error={rankText.trim() && rank === undefined ? text.rankInvalid : undefined} />
            </div>
            <section className='agenda-stack'>
                <h2 className='agenda-heading'>{text.nextTime}</h2>
                <div className='keep-or-pass__numbers'>
                    <LabeledTextInput label={text.chance} help={text.chanceHelp} value={chanceText} onChange={setChance} inputMode='decimal' autoComplete='off'
                        error={dropChance === undefined ? text.chanceInvalid : undefined} />
                    <LabeledTextInput label={text.runs} value={runsText} onChange={setRuns} inputMode='numeric' autoComplete='off'
                        error={runsPerWeek === undefined ? text.runsInvalid : undefined} />
                    <LabeledTextInput label={text.others} help={text.othersHelp} value={othersText} onChange={setOthers} inputMode='numeric' autoComplete='off'
                        error={others === undefined ? text.othersInvalid : undefined} />
                </div>
            </section>
            <section className='agenda-stack' aria-live='polite'>
                <h2 className='agenda-heading'>{text.afterGiving}</h2>
                {next ? <PassingNow next={next} /> : <p className='agenda-text agenda-secondary'>{text.chanceMissing}</p>}
            </section>
            {facts.item ? <>
                <CopyMessage title={text.keepTitle} message={keepMessage(text.message, facts)} copyLabel={text.copyKeep} />
                <CopyMessage title={text.giveTitle} message={passMessage(text.message, facts)} copyLabel={text.copyGive} />
                <p className='agenda-text agenda-secondary'>{beforeLink}<AtlasLink to='/groups/loot-rules'>{text.lootRules}</AtlasLink>{afterLink}</p>
            </> : <p className='agenda-text agenda-secondary'>{text.itemMissing}</p>}
            <p className='agenda-text agenda-secondary'>{text.local}</p>
        </section>
    );
};
