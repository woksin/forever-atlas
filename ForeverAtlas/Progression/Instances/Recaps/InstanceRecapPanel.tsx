import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { Surface } from '@cratis/components/Common';
import { formatCopper } from '../../../Design/format';
import { QueryState } from '../../../Design/QueryState';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { InstanceRecapsInWorkspace } from './Recaps';
import { recapText } from './recapText';
import './InstanceRecap.css';

export const InstanceRecapPanel = ({ workspaceId }: { workspaceId: Guid }) => {
    const [result] = InstanceRecapsInWorkspace.use({ workspaceId });
    const text = useTranslation(recapText);
    const format = useMessageFormat();
    return (
        <QueryState {...result} hasData={result.hasData} isEmpty={result.data.length === 0} emptyMessage={text.empty}>
            <div className='instance-recap'>
                <p className='instance-recap__text instance-recap__muted'>{text.evidence}</p>
                {result.data.map(({ run, characterId, characterName, observedDeaths, repairQuote }) => (
                    <Surface key={`${characterId}:${run.id}`} as='article' className='instance-recap__card'>
                            <h2 className='instance-recap__title'>{run.name ?? text.instance} · {characterName}</h2>
                            <p className='instance-recap__text'>{text.entered}: {format.instant(run.enteredAt)}</p>
                            <p className='instance-recap__text'>{text.exited}: {run.exitedAt ? format.instant(run.exitedAt) : text.unknown}</p>
                            <p className='instance-recap__text'>{text.duration}: {run.exitedAt ? format.fill(text.seconds, {
                                seconds: (new Date(run.exitedAt).getTime() - new Date(run.enteredAt).getTime()) / 1000,
                            }) : text.unknown}</p>
                            <p className='instance-recap__text'>{text.deaths}: {observedDeaths == null ? text.unknown : format.number(observedDeaths)}</p>
                            <p className='instance-recap__text'>{text.repair}: {repairQuote ? format.fill(text.quote, {
                                cost: formatCopper(repairQuote.copper, format.locale), time: format.instant(repairQuote.observedAt),
                            }) : text.unknown}</p>
                            <p className='instance-recap__text'>{text.gold}: {run.goldCopper == null ? text.unknown : formatCopper(run.goldCopper, format.locale)}</p>
                            <p className='instance-recap__text'>{text.loot}: {run.loot.length ? run.loot.map(item => format.fill(text.item, { id: item.itemId, quantity: item.quantity })).join(', ') : text.unknown}</p>
                            <p className='instance-recap__text'>{text.encounters}: {run.encounters.length ? run.encounters.map(item => item.phase === 'start' || item.phase === 'end'
                                ? format.fill(text[item.phase], { name: item.name, time: format.instant(item.at) }) : text.unknown).join('; ') : text.unknown}</p>
                    </Surface>
                ))}
            </div>
        </QueryState>
    );
};
