// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { Guid } from '@cratis/fundamentals';
import { Alert, Box, Button, TextField, Typography } from '@mui/material';
import { stackedFormSx } from '../../../Design/responsive';
import { QueryState } from '../../../Design/QueryState';
import { useCommandRunner } from '../../../Design/useCommandRunner';
import { useSourcesLabels } from '../useSourcesLabels';
import { PriceSourceOption, PriceSourceOptions, PriceSourcePreferenceForWorkspace, PriceSourceRule, SetPriceSourcePreference } from './Preferences';

const defaultAgeHours = '24';
const rowLayout = { display: 'flex', gap: 1, flexWrap: 'wrap', alignItems: 'center', ...stackedFormSx };

interface DraftRule { providerId: string; hours: string }

const validAge = (hours: number) => Number.isInteger(hours) && hours >= 1 && hours <= 8760;

interface PreferenceRowProps {
    rule: DraftRule;
    option?: PriceSourceOption;
    busy: boolean;
    first: boolean;
    last: boolean;
    onMove: (direction: -1 | 1) => void;
    onChange: (hours: string) => void;
    onRemove: () => void;
}

const PreferenceRow = ({ rule, option, busy, first, last, onMove, onChange, onRemove }: PreferenceRowProps) => {
    const { text: sources, format } = useSourcesLabels();
    const text = sources.preference;
    const name = option?.name ?? rule.providerId;
    return <Box component='li' sx={{ mb: 1 }}>
        <Box sx={rowLayout}>
            <Typography sx={{ minWidth: { sm: 175 } }}>{name}{option?.isFixture ? text.synthetic : ''}</Typography>
            <TextField type='number' size='small' label={format.fill(text.maxAge, { name })} value={rule.hours} disabled={busy}
                error={!validAge(Number(rule.hours))} onChange={event => onChange(event.target.value)} />
            <Button aria-label={format.fill(text.moveUpLabel, { name })} disabled={busy || first} onClick={() => onMove(-1)}>{text.up}</Button>
            <Button aria-label={format.fill(text.moveDownLabel, { name })} disabled={busy || last} onClick={() => onMove(1)}>{text.down}</Button>
            <Button aria-label={format.fill(text.removeLabel, { name })} disabled={busy} onClick={onRemove}>{text.remove}</Button>
        </Box>
    </Box>;
};

const PreferenceForm = ({ workspaceId, options, saved }: { workspaceId: Guid; options: PriceSourceOption[]; saved?: PriceSourceRule[] }) => {
    const { text: sourceLabels, format } = useSourcesLabels();
    const text = sourceLabels.preference;
    const [sources, setSources] = useState<DraftRule[]>(() => saved
        ? saved.map(rule => ({ providerId: rule.providerId, hours: String(rule.maxAgeHours) }))
        : options.filter(option => !option.isFixture).map(option => ({ providerId: option.providerId, hours: defaultAgeHours })));
    const [command] = SetPriceSourcePreference.use();
    const { busy, errors, succeeded, run } = useCommandRunner(text.fallback);
    const save = (useDefault: boolean) => run(() => {
        command.workspaceId = workspaceId;
        command.useDefault = useDefault;
        command.sources = useDefault ? [] : sources.map(rule => ({ providerId: rule.providerId, maxAgeHours: Number(rule.hours) }));
        return command.execute();
    });
    const canSave = sources.length > 0 && sources.every(rule =>
        validAge(Number(rule.hours)) && options.some(option => option.providerId === rule.providerId));
    const move = (from: number, to: number) => setSources(current => {
        const next = [...current];
        [next[from], next[to]] = [next[to], next[from]];
        return next;
    });
    const available = options.filter(option => !sources.some(rule => rule.providerId === option.providerId));

    return <Box sx={{ display: 'grid', gap: 1 }}>
        <Typography role='status'>{saved ? text.custom : text.default}</Typography>
        <Typography variant='body2' color='text.secondary'>{text.explanation}        </Typography>
        <Box component='ol' sx={{ my: 0, pl: 3 }}>
            {sources.map((rule, index) => <PreferenceRow key={rule.providerId} rule={rule}
                option={options.find(candidate => candidate.providerId === rule.providerId)} busy={busy}
                first={index === 0} last={index === sources.length - 1}
                onMove={direction => move(index, index + direction)}
                onChange={hours => setSources(current => current.map(item => item.providerId === rule.providerId ? { ...item, hours } : item))}
                onRemove={() => setSources(current => current.filter(item => item.providerId !== rule.providerId))} />)}
        </Box>
        {available.length > 0 && <Box sx={rowLayout}>
            <Typography variant='body2'>{text.unranked}</Typography>
            {available.map(option => <Button key={option.providerId} disabled={busy}
                onClick={() => setSources(current => [...current, { providerId: option.providerId, hours: defaultAgeHours }])}>
                {format.fill(text.add, { name: option.name })}{option.isFixture ? text.synthetic : ''}
            </Button>)}
        </Box>}
        <Box sx={rowLayout}>
            <Button variant='contained' disabled={busy || !canSave} onClick={() => save(false)}>{text.saveCustom}</Button>
            <Button disabled={busy || !saved} onClick={() => save(true)}>{text.restoreDefault}</Button>
        </Box>
        {succeeded && <Typography variant='body2' role='status'>{text.accepted}</Typography>}
        {errors.map(error => <Alert key={error} severity='error'>{error}</Alert>)}
    </Box>;
};

export const PriceSourceEditor = ({ workspaceId }: { workspaceId: Guid }) => {
    const [preference] = PriceSourcePreferenceForWorkspace.use({ workspaceId });
    const [options] = PriceSourceOptions.use();
    const saved = preference.data[0]?.sources;
    return <QueryState {...preference}>
        <QueryState {...options}>
            {options.isSuccess && preference.isSuccess && <PreferenceForm key={JSON.stringify(saved) ?? 'default'}
                workspaceId={workspaceId} options={options.data} saved={saved} />}
        </QueryState>
    </QueryState>;
};
