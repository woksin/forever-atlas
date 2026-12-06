// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Alert, Chip, Link, Paper, Stack, Typography } from '@mui/material';
import { Link as RouterLink } from 'react-router-dom';
import { DemoChip } from '../../../Design/Planning';
import { QueryState } from '../../../Design/QueryState';
import { formatCopper } from '../../../Design/format';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { useSelectedWorkspace } from '../../../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { ResetCadence } from '../../Resets/ResetCadence';
import { repeatablesText } from '../repeatablesText';
import { RepeatableQuestState } from './RepeatableQuestState';
import { RepeatableAlt, RepeatablesInWorkspace } from './Listing';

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
        <Paper variant='outlined' component='section' sx={{ p: 2 }}>
            <Stack spacing={1}>
                <Stack direction='row' spacing={1} alignItems='center'>
                    <Typography variant='h2'>{alt.name}</Typography>
                    {alt.isDemo && <DemoChip />}
                </Stack>
                {alt.observedAt && <Typography variant='body2' color='text.secondary'>{format.fill(text.observation, { time: format.instant(alt.observedAt) })}</Typography>}
                {alt.dailyResetAt && <Typography variant='body2' color='text.secondary'>{format.fill(text.observedReset, { time: format.instant(alt.dailyResetAt) })}</Typography>}
                {alt.quests.length === 0 && <Typography variant='body2'>{alt.observedAt ? text.emptyCharacter : text.noObservation}</Typography>}
                {alt.quests.map(({ reading, state, resetsAt }) => {
                    const cadence = reading.cadence === ResetCadence.daily ? text.daily : text.weekly;
                    return (
                        <Stack key={reading.questId} spacing={0.5} sx={{ borderTop: 1, borderColor: 'divider', pt: 1 }}>
                            <Stack direction='row' spacing={1} alignItems='center' useFlexGap sx={{ flexWrap: 'wrap' }}>
                                <Typography component='h3' variant='subtitle1'>{reading.name && `${reading.name} · `}{format.fill(text.questId, { id: reading.questId })}</Typography>
                                <Chip size='small' variant='outlined' label={labels[state]} />
                            </Stack>
                            <Typography variant='body2' color='text.secondary'>
                                {reading.cadenceAssumed ? format.fill(text.assumedCadence, { cadence }) : cadence}{' · '}
                                {resetsAt ? format.fill(text.reset, { time: format.instant(resetsAt) }) : text.resetUnknown}
                            </Typography>
                            <Typography variant='body2'>
                                {reading.rewardCopper == null ? text.goldUnknown : format.fill(text.gold, { amount: formatCopper(reading.rewardCopper, format.locale) })}{' · '}
                                {reading.reputation == null ? text.reputationUnknown : format.fill(text.reputation, { amount: reading.reputation })}
                            </Typography>
                        </Stack>
                    );
                })}
            </Stack>
        </Paper>
    );
};

const WorkspaceRepeatables = ({ workspaceId }: { workspaceId: Guid }) => {
    const text = useTranslation(repeatablesText);
    const [result] = RepeatablesInWorkspace.use({ workspaceId });
    return (
        <QueryState {...result} isEmpty={result.data.length === 0} emptyMessage={text.emptyRoster}>
            {result.data.map(alt => <AltRepeatables key={alt.characterId.toString()} alt={alt} />)}
        </QueryState>
    );
};

export const RepeatablesPage = () => {
    const text = useTranslation(repeatablesText);
    const { selected, isLoading, isFailed } = useSelectedWorkspace();
    return (
        <Stack spacing={2}>
            <Typography variant='h1'>{text.title}</Typography>
            <Link component={RouterLink} to={selected ? `/agenda?workspace=${selected.id}` : '/agenda'} sx={{ alignSelf: 'start' }}>{text.back}</Link>
            <Alert severity='info'>{text.schedule} {text.assumptions}</Alert>
            {selected
                ? <WorkspaceRepeatables key={selected.id.toString()} workspaceId={selected.id} />
                : <QueryState isPerforming={isLoading} hasData={false} isAuthorized isSuccess={!isFailed} isEmpty emptyMessage={text.emptyWorkspace}>{null}</QueryState>}
        </Stack>
    );
};
