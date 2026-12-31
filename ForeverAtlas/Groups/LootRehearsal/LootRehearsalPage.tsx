// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useMemo, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Button } from '@cratis/components/Common';
import { AtlasLink } from '../../Design/AtlasLink';
import { LabeledTextInput } from '../../Design/LabeledTextInput';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { parseWhole } from '../KeepOrPass/keepOrPass';
import { lootRules, rehearse, seasonsRehearsed, type SeasonSetup } from './lootRehearsal';
import { lootRehearsalText } from './lootRehearsalText';
import { RuleBars } from './RuleBars';
import '../../Agenda/agenda.css';
import './LootRehearsalPage.css';

const fields = [
    { key: 'raiders', label: 'raiders', least: 2, most: 40 },
    { key: 'weeks', label: 'weeks', least: 1, most: 52 },
    { key: 'dropsPerWeek', label: 'drops', least: 1, most: 40 },
    { key: 'lootTable', label: 'table', least: 1, most: 200 },
    { key: 'wishes', label: 'wishes', least: 1, most: 30 },
] as const satisfies readonly { key: keyof SeasonSetup; label: string; least: number; most: number }[];

const example: Record<keyof SeasonSetup, string> = { raiders: '20', weeks: '12', dropsPerWeek: '8', lootTable: '60', wishes: '8' };

/** Made-up seasons played under each loot rule, for a group that has not agreed on one. Nothing is stored and nothing is recommended. */
export const LootRehearsalPage = () => {
    const text = useTranslation(lootRehearsalText);
    const { fill, number } = useMessageFormat();
    const [typed, setTyped] = useState(example);
    const [seed, setSeed] = useState(1);

    const outcomes = useMemo(() => {
        const read = Object.fromEntries(fields.map(({ key, least, most }) => [key, parseWhole(typed[key], least, most)])) as Partial<SeasonSetup>;
        const { raiders, weeks, dropsPerWeek, lootTable, wishes } = read;
        if (!raiders || !weeks || !dropsPerWeek || !lootTable || !wishes || wishes > lootTable) return undefined;
        return rehearse({ raiders, weeks, dropsPerWeek, lootTable, wishes }, seed);
    }, [typed, seed]);

    const errorOf = ({ key, least, most }: typeof fields[number]): string | undefined => {
        const value = parseWhole(typed[key], least, most);
        if (value === undefined) return fill(text.range, { least, most });
        const table = parseWhole(typed.lootTable, 1, 200);
        return key === 'wishes' && table !== undefined && value > table ? text.wishesOverTable : undefined;
    };
    const short = (value: number) => number(value, 1);
    const raiders = Number(typed.raiders);
    const [beforeLink, afterLink] = text.advice.split('{link}');

    return (
        <section className='agenda-stack agenda-stack--loose loot-rehearsal'>
            <h1 className='agenda-title'>{text.title}</h1>
            <p className='agenda-text agenda-secondary'>{fill(text.intro, { seasons: seasonsRehearsed })}</p>
            <section className='agenda-stack'>
                <h2 className='agenda-heading'>{text.group}</h2>
                <div className='loot-rehearsal__numbers'>
                    {fields.map(field => <LabeledTextInput key={field.key} label={text[field.label]} value={typed[field.key]} inputMode='numeric' autoComplete='off'
                        onChange={value => setTyped(previous => ({ ...previous, [field.key]: value }))} error={errorOf(field)} />)}
                </div>
            </section>
            {outcomes ? <>
                <div className='agenda-stack agenda-stack--tight'>
                    <div><Button variant='outline' onClick={() => setSeed(previous => previous + 1)}>{text.again}</Button></div>
                    <p className='agenda-text agenda-secondary'>{text.average} {text.againHelp}</p>
                </div>
                <RuleBars title={text.firstWish} outcomes={outcomes} full={raiders} bar={outcome => [0, outcome.gotFirstWish]}
                    value={outcome => fill(text.firstWishValue, { count: short(outcome.gotFirstWish), total: raiders })} />
                <RuleBars title={text.longestWait} outcomes={outcomes} full={Number(typed.weeks)} bar={outcome => [0, outcome.longestWait]}
                    value={outcome => fill(text.longestWaitValue, { count: short(outcome.longestWait) })} />
                <RuleBars title={text.withoutItem} outcomes={outcomes} full={raiders} bar={outcome => [0, outcome.withoutItem]}
                    value={outcome => fill(text.withoutItemValue, { count: short(outcome.withoutItem), total: raiders })} />
                <RuleBars title={text.spread} outcomes={outcomes} full={Math.max(1, ...outcomes.map(outcome => outcome.most))} bar={outcome => [outcome.fewest, outcome.most]}
                    value={outcome => fill(text.spreadValue, { fewest: short(outcome.fewest), most: short(outcome.most) })} />
            </> : <p role='status' className='agenda-text agenda-secondary'>{text.missing}</p>}
            <details>
                <summary>{text.howTitle}</summary>
                <dl className='loot-rehearsal__how'>
                    {lootRules.map(rule => <div key={rule}><dt>{text.rules[rule]}</dt><dd>{text.how[rule]}</dd></div>)}
                </dl>
            </details>
            <section className='agenda-stack agenda-stack--tight'>
                <h2 className='agenda-heading agenda-heading--sub'>{text.limitsTitle}</h2>
                <p className='agenda-text'>{text.limits}</p>
                <p className='agenda-text'>{beforeLink}<AtlasLink to='/groups/loot-rules'>{text.lootRules}</AtlasLink>{afterLink}</p>
            </section>
            <p className='agenda-text agenda-secondary'>{text.local}</p>
        </section>
    );
};
