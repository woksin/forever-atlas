// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Surface } from '@cratis/components/Common';
import { Message, Tag } from '@cratis/components/Display';
import { AtlasLink } from '../../../Design/AtlasLink';
import { DemoChip } from '../../../Design/Planning';
import { QueryState } from '../../../Design/QueryState';
import { formatCopper } from '../../../Design/format';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { useSelectedWorkspace } from '../../../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { ResetCadence } from '../../Resets/ResetCadence';
import { repeatablesText } from '../repeatablesText';
import { RepeatableQuestState } from './RepeatableQuestState';
import { RepeatableAlt, RepeatablesInWorkspace } from './Listing';
import '../../agenda.css';

const AltRepeatables = ({ alt }: { alt: RepeatableAlt }) => {
    const text = useTranslation(repeatablesText);
    const format = useMessageFormat();
    const labels = {
        [RepeatableQuestState.done]: text.done,
        [RepeatableQuestState.owed]: text.owed,
        [RepeatableQuestState.doneByAssumedFlag]: text.doneAssumed,
        [RepeatableQuestState.owedByAssumedFlag]: text.owedAssumed,
        [RepeatableQuestState.unknown]: text.unknown,
    };
    return (
        <Surface as='section' className='agenda-panel agenda-panel--loose'>
            <div className='agenda-stack agenda-stack--tight'>
                <div className='agenda-inline'>
                    <h2 className='agenda-heading'>{alt.name}</h2>
                    {alt.isDemo && <DemoChip />}
                </div>
                {alt.observedAt && <p className='agenda-text agenda-text--small agenda-secondary'>{format.fill(text.observation, { time: format.instant(alt.observedAt) })}</p>}
                {alt.dailyResetAt && <p className='agenda-text agenda-text--small agenda-secondary'>{format.fill(text.observedReset, { time: format.instant(alt.dailyResetAt) })}</p>}
                {alt.quests.length === 0 && <p className='agenda-text agenda-text--small'>{alt.observedAt ? text.emptyCharacter : text.noObservation}</p>}
                {alt.quests.map(({ reading, state, resetsAt }) => {
                    const cadence = reading.cadence === ResetCadence.daily ? text.daily : text.weekly;
                    return (
                        <div key={reading.questId} className='agenda-stack agenda-stack--tight agenda-divided'>
                            <div className='agenda-inline'>
                                <h3 className='agenda-heading agenda-heading--sub'>{reading.name && `${reading.name} · `}{format.fill(text.questId, { id: reading.questId })}</h3>
                                <Tag severity='secondary' value={labels[state]} />
                            </div>
                            <p className='agenda-text agenda-text--small agenda-secondary'>
                                {reading.cadenceAssumed ? format.fill(text.assumedCadence, { cadence }) : cadence}{' · '}
                                {resetsAt ? format.fill(text.reset, { time: format.instant(resetsAt) }) : text.resetUnknown}
                            </p>
                            <p className='agenda-text agenda-text--small'>
                                {reading.rewardCopper == null ? text.goldUnknown : format.fill(text.gold, { amount: formatCopper(reading.rewardCopper, format.locale) })}{' · '}
                                {reading.reputation == null ? text.reputationUnknown : format.fill(text.reputation, { amount: reading.reputation })}
                            </p>
                        </div>
                    );
                })}
            </div>
        </Surface>
    );
};

const WorkspaceRepeatables = ({ workspaceId }: { workspaceId: Guid }) => {
    const text = useTranslation(repeatablesText);
    const [result] = RepeatablesInWorkspace.use({ workspaceId });
    return (
        <QueryState {...result} hasData={result.hasData} isEmpty={result.data.length === 0} emptyMessage={text.emptyRoster}>
            {result.data.map(alt => <AltRepeatables key={alt.characterId.toString()} alt={alt} />)}
        </QueryState>
    );
};

export const RepeatablesPage = () => {
    const text = useTranslation(repeatablesText);
    const { selected, isLoading, isFailed } = useSelectedWorkspace();
    return (
        <div className='agenda-stack agenda-stack--loose'>
            <h1 className='agenda-title'>{text.title}</h1>
            <AtlasLink to={selected ? `/agenda?workspace=${selected.id}` : '/agenda'} className='agenda-start'>{text.back}</AtlasLink>
            <div role='alert'><Message severity='info' text={`${text.schedule} ${text.assumptions}`} live={false} /></div>
            {selected
                ? <WorkspaceRepeatables key={selected.id.toString()} workspaceId={selected.id} />
                : <QueryState isReady isPerforming={isLoading} hasData={false} isAuthorized isSuccess={!isFailed} isEmpty emptyMessage={text.emptyWorkspace}>{null}</QueryState>}
        </div>
    );
};
