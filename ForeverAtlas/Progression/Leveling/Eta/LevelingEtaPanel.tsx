// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Box, TextField, Typography } from '@mui/material';
import { QueryState } from '../../../Design/QueryState';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { DemoChip, Panel } from '../../progressionShared';
import { formatPlayed } from '../formatPlayed';
import { levelingText } from '../levelingText';
import { LevelingEtaForCharacter, type LevelingEta, type LevelPace } from './Eta';
import { levelingEtaText } from './levelingEtaText';

const PaceRange = ({ label, sample, pace, levels }: { label: string; sample: string; pace: LevelPace; levels: number }) => {
    const text = useTranslation(levelingEtaText);
    const { played } = useTranslation(levelingText);
    const { fill } = useMessageFormat();
    const { minimumSeconds, medianSeconds, maximumSeconds, sampleCount } = pace;
    const format = (perLevel: number) => perLevel * levels < 60 ? text.underMinute : formatPlayed(perLevel * levels, played);
    const range = minimumSeconds != null && medianSeconds != null && maximumSeconds != null
        ? fill(text.range, { low: format(minimumSeconds), middle: format(medianSeconds), high: format(maximumSeconds) })
        : text.insufficient;

    return (
        <Box>
            <Typography component='h3' variant='subtitle1'>{label}</Typography>
            <Typography variant='body2'>{range}</Typography>
            <Typography variant='caption' color='text.secondary'>{fill(sample, { count: sampleCount })}</Typography>
        </Box>
    );
};

const Estimate = ({ eta }: { eta: LevelingEta }) => {
    const text = useTranslation(levelingEtaText);
    const { fill } = useMessageFormat();
    const [entered, setEntered] = useState('');
    const { level, levelCap } = eta;
    if (level == null) return <Typography color='text.secondary'>{text.noLevel}</Typography>;
    if (levelCap != null && level >= levelCap) return <Typography>{fill(text.capReached, { level: levelCap })}</Typography>;

    const target = levelCap ?? (entered === '' ? level + 1 : Number(entered));
    const valid = Number.isSafeInteger(target) && target > level;
    return (
        <>
            {levelCap != null ? (
                <Typography variant='body2' color='text.secondary'>{fill(text.cap, { level: levelCap })}</Typography>
            ) : (
                <TextField
                    type='number' size='small' label={text.target} value={entered} onChange={event => setEntered(event.target.value)}
                    error={!valid} helperText={valid ? text.defaultTarget : fill(text.invalidTarget, { level })}
                    slotProps={{ htmlInput: { min: level + 1, step: 1 } }}
                />
            )}
            {valid && (
                <>
                    <Typography>{fill(text.estimate, { current: level, target })}</Typography>
                    <PaceRange label={text.played} sample={text.playedSample} pace={eta.playedTime} levels={target - level} />
                    <PaceRange label={text.calendar} sample={text.calendarSample} pace={eta.calendarTime} levels={target - level} />
                    <Typography variant='caption' color='text.secondary'>{text.method}</Typography>
                </>
            )}
        </>
    );
};

/** The character's estimated played and elapsed calendar time to the target level. */
export const LevelingEtaPanel = ({ workspaceId, characterId }: { workspaceId: Guid; characterId: Guid }) => {
    const text = useTranslation(levelingEtaText);
    const [result] = LevelingEtaForCharacter.use({ workspaceId, characterId });
    const eta = result.data[0];

    return (
        <Panel title={text.title} action={<DemoChip isDemo={eta?.isDemo} />}>
            <QueryState isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess} isEmpty={!eta} emptyMessage={text.noCharacter}>
                {eta && <Estimate eta={eta} />}
            </QueryState>
        </Panel>
    );
};
