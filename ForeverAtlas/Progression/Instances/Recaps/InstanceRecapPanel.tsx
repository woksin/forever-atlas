import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { Surface } from '@cratis/components/Common';
import { formatCopper } from '../../../Design/format';
import { QueryState } from '../../../Design/QueryState';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { bossFights, runClock, type BossFight } from '../runTimes';
import { InstanceRecapsInWorkspace, type InstanceRecapCard } from './Recaps';
import { recapText } from './recapText';
import './InstanceRecap.css';

export const InstanceRecapPanel = ({ workspaceId }: { workspaceId: Guid }) => {
    const [result] = InstanceRecapsInWorkspace.use({ workspaceId });
    const text = useTranslation(recapText);
    return (
        <QueryState {...result} hasData={result.hasData} isEmpty={result.data.length === 0} emptyMessage={text.empty}>
            <div className='instance-recap'>
                <p className='instance-recap__text instance-recap__muted'>{text.evidence}</p>
                {result.data.map(card => <RunCard key={`${card.characterId}:${card.run.id}`} card={card} />)}
            </div>
        </QueryState>
    );
};

const RunCard = ({ card: { run, characterName, observedDeaths, repairQuote } }: { card: InstanceRecapCard }) => {
    const text = useTranslation(recapText);
    const format = useMessageFormat();
    const clock = new Intl.DateTimeFormat(format.locale, { timeStyle: 'short' });
    const facts: { key: Exclude<keyof typeof text.missing, 'encounters'>; value?: string }[] = [
        { key: 'exited', value: run.exitedAt && format.instant(run.exitedAt) },
        { key: 'duration', value: run.exitedAt && runClock((new Date(run.exitedAt).getTime() - new Date(run.enteredAt).getTime()) / 1000) },
        { key: 'deaths', value: observedDeaths == null ? undefined : format.number(observedDeaths) },
        { key: 'repair', value: repairQuote && format.fill(text.quote, {
            cost: formatCopper(repairQuote.copper, format.locale), time: format.instant(repairQuote.observedAt),
        }) },
        { key: 'gold', value: run.goldCopper == null ? undefined : formatCopper(run.goldCopper, format.locale) },
        { key: 'loot', value: run.loot.map(item => format.fill(text.item, { id: item.itemId, quantity: item.quantity })).join(', ') },
    ];
    const fights = bossFights(run.encounters);
    const missing = [...facts.filter(fact => !fact.value).map(fact => text.missing[fact.key]), ...(fights.length ? [] : [text.missing.encounters])];
    const fightLabel = ({ name, startedAt, endedAt }: BossFight) => {
        if (startedAt && endedAt) return format.fill(text.fight, {
            name, from: clock.format(startedAt), to: clock.format(endedAt), duration: runClock((endedAt.getTime() - startedAt.getTime()) / 1000),
        });
        return startedAt ? format.fill(text.start, { name, time: clock.format(startedAt) })
            : format.fill(text.end, { name, time: endedAt ? clock.format(endedAt) : text.unknown });
    };
    return <Surface as='article' className='instance-recap__card'>
        <h2 className='instance-recap__title'>{run.name ?? text.instance} · {characterName}</h2>
        <p className='instance-recap__text'>{text.entered}: {format.instant(run.enteredAt)}</p>
        {facts.map(({ key, value }) => value && <p key={key} className='instance-recap__text'>{text[key]}: {value}</p>)}
        {fights.length > 0 && <>
            <h3 className='instance-recap__fights-title'>{text.encounters}</h3>
            <ul className='instance-recap__fights'>
                {fights.map((fight, index) => <li key={index}>{fightLabel(fight)}</li>)}
            </ul>
        </>}
        {missing.length > 0 && <p className='instance-recap__text instance-recap__muted'>{format.fill(text.notObserved, { facts: missing.join(' · ') })}</p>}
    </Surface>;
};
