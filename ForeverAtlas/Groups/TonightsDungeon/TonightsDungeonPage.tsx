// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Button, TextArea } from '@cratis/components/Common';
import { Guid } from '@cratis/fundamentals';
import { LabeledTextInput } from '../../Design/LabeledTextInput';
import { fillTemplate } from '../../Localization/fillTemplate';
import { DungeonSplitsInWorkspace } from '../../Progression/Instances/Splits/Splits';
import { useSelectedWorkspace } from '../../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { parseWhole } from '../KeepOrPass/keepOrPass';
import { EveningPlan } from './EveningPlan';
import { maxDungeons, maxPlayers, nameKey, parseHours, parseWishes, type TimedDungeon } from './tonightsDungeon';
import { tonightsDungeonText } from './tonightsDungeonText';
import '../../Agenda/agenda.css';
import './TonightsDungeonPage.css';

const usualMinutes = 60;
const longestRun = 720;

/** The median of the runs this workspace has seen, in whole minutes, by dungeon. */
const useOwnMinutes = (): ReadonlyMap<string, number> => {
    const { selected } = useSelectedWorkspace();
    const [result] = DungeonSplitsInWorkspace.when(!!selected).use(selected ? { workspaceId: Guid.parse(selected.id.toString()) } : undefined);
    const known = (result.data ?? []).flatMap(group => {
        const minutes = Math.ceil((group.medianClearSeconds ?? 0) / 60);
        return group.name && minutes > 0 && minutes <= longestRun ? [[nameKey(group.name), minutes] as const] : [];
    });
    return new Map(known);
};

/** Which dungeons help most of the group tonight. Everything stays in the page. */
export const TonightsDungeonPage = () => {
    const text = useTranslation(tonightsDungeonText);
    const id = useId();
    const ownMinutes = useOwnMinutes();
    const [draft, setDraft] = useState('');
    const [hoursText, setHours] = useState('2');
    const [typedMinutes, setTypedMinutes] = useState<Readonly<Record<string, string>>>({});

    const { players, dungeons, unread, overLimit } = parseWishes(draft);
    const available = parseHours(hoursText);
    const minutesText = (name: string) => typedMinutes[nameKey(name)] ?? String(ownMinutes.get(nameKey(name)) ?? usualMinutes);
    const minutesOf = (name: string) => parseWhole(minutesText(name), 1, longestRun);
    const timed = dungeons.flatMap((dungeon): TimedDungeon[] => {
        const minutes = minutesOf(dungeon.name);
        return minutes === undefined ? [] : [{ ...dungeon, minutes }];
    });

    return (
        <section className='agenda-stack agenda-stack--loose tonights-dungeon'>
            <h1 className='agenda-title'>{text.title}</h1>
            <p className='agenda-text agenda-secondary'>{text.intro}</p>
            <div className='agenda-stack'>
                <label htmlFor={id}>{text.wishes}</label>
                <TextArea id={id} rows={6} value={draft} onChange={setDraft} aria-describedby={`${id}-help ${id}-notes`} />
                <small id={`${id}-help`} className='agenda-secondary'>{text.wishesHelp}</small>
                <div id={`${id}-notes`} role='status' className='agenda-stack agenda-stack--tight'>
                    {unread.length > 0 && <p className='agenda-text agenda-wrap'>{fillTemplate(text.unread, { lines: unread.join(' / ') })}</p>}
                    {overLimit.length > 0 && <p className='agenda-text agenda-wrap'>{fillTemplate(text.overLimit, { players: maxPlayers, dungeons: maxDungeons, names: overLimit.join(', ') })}</p>}
                </div>
                {!draft.trim() && <div><Button variant='outline' onClick={() => setDraft(text.exampleWishes)}>{text.example}</Button></div>}
                <LabeledTextInput label={text.hours} value={hoursText} onChange={setHours} width='160px' inputMode='decimal' autoComplete='off'
                    error={available === undefined ? text.hoursInvalid : undefined} />
            </div>
            <section className='agenda-stack' aria-live='polite'>
                <h2 className='agenda-heading'>{text.plan}</h2>
                {dungeons.length === 0 ? <p className='agenda-text agenda-secondary'>{text.empty}</p>
                    : available === undefined || timed.length < dungeons.length ? <p className='agenda-text'>{text.fixNumbers}</p>
                        : <EveningPlan players={players} dungeons={timed} available={available} />}
            </section>
            {dungeons.length > 0 && <section className='agenda-stack'>
                <h2 className='agenda-heading'>{text.times}</h2>
                <p className='agenda-text agenda-secondary'>{text.timesHelp}{dungeons.some(({ name }) => ownMinutes.has(nameKey(name))) && ` ${text.timesOwn}`}</p>
                <div className='tonights-dungeon__times'>
                    {dungeons.map(({ name }) => (
                        <LabeledTextInput key={nameKey(name)} label={fillTemplate(text.minutes, { dungeon: name })} value={minutesText(name)}
                            onChange={value => setTypedMinutes(typed => ({ ...typed, [nameKey(name)]: value }))} inputMode='numeric' autoComplete='off'
                            error={minutesOf(name) === undefined ? text.minutesInvalid : undefined} />
                    ))}
                </div>
            </section>}
            <p className='agenda-text agenda-secondary'>{text.rule} {text.level}</p>
            <p className='agenda-text agenda-secondary'>{text.local}</p>
        </section>
    );
};
