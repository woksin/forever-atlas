// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { useLocale, useTranslation } from '@cratis/arc.react';
import { Button, Surface } from '@cratis/components/Common';
import { Chip, Message } from '@cratis/components/Display';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { FarmSessionView } from './Journal';
import { FarmSessionState } from '../FarmSessionState';
import { FarmCostCategory } from '../FarmCostCategory';
import { StartFarmSession } from '../Starting/Starting';
import { PauseFarmSession } from '../Pausing/Pausing';
import { ResumeFarmSession } from '../Resuming/Resuming';
import { EndFarmSession } from '../Ending/Ending';
import { RecordFarmLoot } from '../RecordingLoot/RecordingLoot';
import { RecordFarmRawGold } from '../RecordingGold/RecordingGold';
import { RecordFarmCost } from '../RecordingCost/RecordingCost';
import { AddFarmSessionNote } from '../Noting/Noting';
import { AllReferencePrices } from '../../Pricing/Reference/Reference';
import { RankingForWorkspace } from '../../Routes/Ranking/Ranking';
import { CharacterNames } from '../../useCharacterNames';
import { formatInstant, formatSignedCopper, parseGoldToCopper } from '../../money';
import { fillTemplate } from '../../../Localization/fillTemplate';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { farmingText } from '../../farmingText';
import { costCategoryLabels } from './labels';
import { OpenSessionViewModel, type SessionTransition } from './OpenSessionViewModel';
import { StartSessionViewModel } from './StartSessionViewModel';
import { LabeledTextInput } from '../../../Design/LabeledTextInput';
import { LabeledDropdown } from '../../../Design/LabeledDropdown';
import './ActiveSessionPanel.css';

export interface ActiveSessionPanelProps {
    workspaceId: string;
    sessions: FarmSessionView[];
    characters: CharacterNames;
}

const StartSession = withViewModel<StartSessionViewModel, { workspaceId: string; characters: CharacterNames }>(StartSessionViewModel, ({ viewModel: runner, props: { workspaceId, characters } }) => {
    const [start] = StartFarmSession.use();
    const [routes] = RankingForWorkspace.use({ workspaceId: workspaceId as never });
    const [characterId, setCharacterId] = useState('');
    const [routeId, setRouteId] = useState('');
    const { activeSession: text } = useTranslation(farmingText);

    const begin = () => runner.start(start, workspaceId, characterId, routeId, text.startFailed);

    return (
        <div className='active-session-panel__row'>
            <LabeledDropdown label={text.character} value={characterId} onChange={setCharacterId} width='180px'
                options={[{ value: '', label: text.notSet }, ...characters.options.map(option => ({ value: option.id, label: option.name }))]} />
            <LabeledDropdown label={text.route} value={routeId} onChange={setRouteId} width='240px' help={text.routeHint}
                options={[{ value: '', label: text.noRoute }, ...routes.data.map(route => ({ value: route.routeId.toString(), label: route.name }))]} />
            <Button onClick={begin} disabled={runner.busy}>{text.start}</Button>
            {runner.error && <div className='active-session-panel__error'><Message severity='error' text={runner.error} /></div>}
        </div>
    );
});

const OpenSession = withViewModel<OpenSessionViewModel, { session: FarmSessionView; characters: CharacterNames }>(OpenSessionViewModel, ({ viewModel: runner, props: { session, characters } }) => {
    const [pause] = PauseFarmSession.use();
    const [resume] = ResumeFarmSession.use();
    const [end] = EndFarmSession.use();
    const [loot] = RecordFarmLoot.use();
    const [gold] = RecordFarmRawGold.use();
    const [cost] = RecordFarmCost.use();
    const [note] = AddFarmSessionNote.use();
    const [prices] = AllReferencePrices.use();
    const { common, activeSession: text, labels } = useTranslation(farmingText);
    const locale = useLocale()?.formatLocale;
    const { parts } = useMessageFormat();

    const [itemId, setItemId] = useState('');
    const [quantity, setQuantity] = useState('1');
    const [goldText, setGoldText] = useState('');
    const [costText, setCostText] = useState('');
    const [costCategory, setCostCategory] = useState<FarmCostCategory>(FarmCostCategory.repairs);
    const [noteText, setNoteText] = useState('');

    const sessionId = session.id as never;
    const paused = session.state === FarmSessionState.paused;
    const item = prices.data.find(price => String(price.itemId) === itemId);
    const quantityValue = /^\d{1,7}$/.test(quantity) ? Number(quantity) : 0;
    const goldCopper = parseGoldToCopper(goldText);
    const costCopper = parseGoldToCopper(costText);

    const addLoot = async () => {
        if (!item || quantityValue < 1) return;
        const done = await runner.recordLoot(loot, sessionId, item, quantityValue, common.saveFailed);
        if (done) setQuantity('1');
    };

    const addGold = async () => {
        if (!goldCopper) return;
        const done = await runner.recordGold(gold, sessionId, goldCopper, common.saveFailed);
        if (done) setGoldText('');
    };

    const addCost = async () => {
        if (!costCopper) return;
        const done = await runner.recordCost(cost, sessionId, costCategory, costCopper, common.saveFailed);
        if (done) setCostText('');
    };

    const addNote = async () => {
        if (!noteText.trim()) return;
        const done = await runner.addNote(note, session.workspaceId, sessionId, noteText.trim(), common.saveFailed);
        if (done) setNoteText('');
    };

    const transition = (command: SessionTransition) => runner.transition(command, sessionId, common.saveFailed);

    return (
        <div className='active-session-panel__open'>
            <div className='active-session-panel__row active-session-panel__row--center'>
                <Chip className={paused ? 'active-session-panel__chip--paused' : 'active-session-panel__chip--running'} label={paused ? text.paused : text.running} />
                <p className='active-session-panel__text'>{characters.nameOf(session.characterId)} · {session.routeName ?? text.noRoute}</p>
                <p className='active-session-panel__secondary'>{fillTemplate(text.started, { when: formatInstant(session.startedAt, common.unknown, locale) })}</p>
                <div className='active-session-panel__spacer' />
                {paused
                    ? <Button size='small' variant='outline' disabled={runner.busy} onClick={() => transition(resume)}>{text.resume}</Button>
                    : <Button size='small' variant='outline' disabled={runner.busy} onClick={() => transition(pause)}>{text.pause}</Button>}
                <Button size='small' disabled={runner.busy} onClick={() => transition(end)}>{text.end}</Button>
            </div>

            <p className='active-session-panel__text'>
                {parts(text.realized, {
                    net: <strong>{formatSignedCopper(session.realizedNetCopper, false, locale)}</strong>,
                    gold: formatSignedCopper(session.rawGoldCopper, false, locale),
                    costs: formatSignedCopper(session.costsCopper, false, locale),
                })}
                {text.lootValuedAtEnd}
            </p>
            {session.loot.length > 0 && (
                <div className='active-session-panel__row'>
                    {session.loot.map(line => <Chip key={line.itemId} className='active-session-panel__chip' label={`${line.quantity} × ${line.itemName}`} />)}
                </div>
            )}

            <div className='active-session-panel__row'>
                <LabeledDropdown label={text.lootItem} value={itemId} onChange={setItemId} width='220px' help={text.lootItemHint}
                    options={prices.data.map(price => ({ value: String(price.itemId), label: price.itemName }))} />
                <LabeledTextInput label={text.quantity} value={quantity} onChange={setQuantity} invalid={quantityValue < 1} width='110px' inputMode='numeric' />
                <Button variant='outline' disabled={runner.busy || !item || quantityValue < 1} onClick={addLoot}>{text.addLoot}</Button>
            </div>
            <div className='active-session-panel__row'>
                <LabeledTextInput label={text.rawGold} value={goldText} onChange={setGoldText} invalid={!!goldText && !goldCopper} width='150px' inputMode='decimal' />
                <Button variant='outline' disabled={runner.busy || !goldCopper} onClick={addGold}>{text.addRawGold}</Button>
                <LabeledDropdown label={text.cost} value={costCategory} onChange={setCostCategory} width='150px'
                    options={Object.entries(costCategoryLabels(labels)).map(([value, label]) => ({ value: Number(value) as FarmCostCategory, label }))} />
                <LabeledTextInput label={text.costGold} value={costText} onChange={setCostText} invalid={!!costText && !costCopper} width='130px' inputMode='decimal' />
                <Button variant='outline' disabled={runner.busy || !costCopper} onClick={addCost}>{text.addCost}</Button>
            </div>
            <div className='active-session-panel__row'>
                <LabeledTextInput label={text.note} value={noteText} onChange={setNoteText} width='320px' className='active-session-panel__note' maxLength={500} />
                <Button variant='outline' disabled={runner.busy || !noteText.trim()} onClick={addNote}>{text.addNote}</Button>
            </div>
            {session.notes.length > 0 && (
                <ul className='active-session-panel__notes'>
                    {session.notes.map((entry, index) => <li key={index}>{entry.text}</li>)}
                </ul>
            )}
            {runner.error && <Message severity='error' text={runner.error} />}
        </div>
    );
});

/** Start a session, and record what happens in the sessions that are still open. */
export const ActiveSessionPanel = ({ workspaceId, sessions, characters }: ActiveSessionPanelProps) => {
    const open = sessions.filter(session => session.state !== FarmSessionState.ended);
    const { activeSession: text } = useTranslation(farmingText);

    return (
        <Surface as='section' aria-labelledby='active-session-title' className='active-session-panel'>
            <h2 id='active-session-title' className='active-session-panel__title'>{text.title}</h2>
            <StartSession workspaceId={workspaceId} characters={characters} />
            {open.length === 0
                ? <p className='active-session-panel__secondary'>{text.none}</p>
                : open.map(session => <OpenSession key={session.id.toString()} session={session} characters={characters} />)}
        </Surface>
    );
};
