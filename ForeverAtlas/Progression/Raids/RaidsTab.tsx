// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useCallback, useState } from 'react';
import { Box, Button, Chip, MenuItem, Paper, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, TextField, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { Button as CratisButton, Checkbox } from '@cratis/components/Common';
import { downloadRaidCalendar } from './ExportCalendar/downloadRaidCalendar';
import { RaidPlansInWorkspace } from './Plans/Plans';
import { ReadinessForPlan } from './Readiness/Readiness';
import { CatalogContent } from './Journal/Journal';
import { CreateRaidPlan } from './Planning/Planning';
import { RescheduleRaidPlan } from './Rescheduling/Rescheduling';
import { CancelRaidPlan } from './Cancellation/Cancellation';
import { AcknowledgePrepItem } from './PrepAcknowledgement/PrepAcknowledgement';
import { QueryState } from '../../Design/QueryState';
import {
    CatalogNotice, Notes, Panel, RunError, cancelReasons, contentTypes, formatInstant, label, prepCategories, readinessStates, resetRules, useRun,
} from '../progressionShared';

export interface RaidCharacterOption {
    id: Guid;
    name: string;
    isDemo: boolean;
}

const browserZone = (): string => Intl.DateTimeFormat().resolvedOptions().timeZone;
const readinessColor = (state: unknown) => Number(state) === 1 ? 'success' as const : Number(state) === 2 ? 'error' as const : Number(state) === 3 ? 'info' as const : 'default' as const;

const PlanReadiness = ({ raidPlanId }: { raidPlanId: Guid }) => {
    const [result, perform] = ReadinessForPlan.use({ raidPlanId });
    const refresh = useCallback(() => { perform({ raidPlanId }); }, [perform, raidPlanId]);
    const [acknowledge] = AcknowledgePrepItem.use();
    const { run, error, busy } = useRun(refresh);
    const data = result.data;

    const ack = (characterId: unknown, itemKey: string, state: number) => {
        acknowledge.raidPlanId = raidPlanId as never;
        acknowledge.characterId = characterId as never;
        acknowledge.itemKey = itemKey;
        acknowledge.state = state as never;
        run(acknowledge);
    };

    return (
        <QueryState isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess} isEmpty={!data || !data.contentName} emptyMessage='Plan not found.'>
            {data && (
                <Box sx={{ display: 'flex', flexDirection: 'column', gap: 1.5 }}>
                    <RunError error={error} />
                    {data.plannedWithCatalogVersion !== data.catalog.version && (
                        <Typography variant='caption' color='warning.main'>Planned with catalog {data.plannedWithCatalogVersion}; readiness is computed against {data.catalog.version}.</Typography>
                    )}
                    {data.characters.map(character => (
                        <Box key={character.characterId.toString()} sx={{ display: 'flex', flexDirection: 'column', gap: 0.5 }}>
                            <Box sx={{ display: 'flex', gap: 1, alignItems: 'center', flexWrap: 'wrap' }}>
                                <Typography variant='subtitle2'>{character.found ? String(character.name) : 'Character not found'}</Typography>
                                {character.isDemo && <Chip size='small' color='warning' label='DEMO DATA' />}
                                <Chip size='small' color={readinessColor(character.overall)} variant={Number(character.overall) === 0 ? 'outlined' : 'filled'} label={label(readinessStates, character.overall)} />
                                <Typography variant='caption' color='text.secondary'>{character.notReady} not ready · {character.unknown} unknown · {character.open} open</Typography>
                            </Box>
                            <TableContainer>
                                <Table size='small' aria-label={`Readiness of ${String(character.name)}`}>
                                    <TableBody>
                                        {character.items.map(item => (
                                            <TableRow key={item.key}>
                                                <TableCell sx={{ width: 110 }}>{label(prepCategories, item.category)}</TableCell>
                                                <TableCell>
                                                    {item.label}{!item.required && <Typography variant='caption' color='text.secondary'> (not a requirement)</Typography>}
                                                    <Typography variant='caption' color='text.secondary' component='div'>{item.detail}{item.note ? ` ${item.note}` : ''}</Typography>
                                                </TableCell>
                                                <TableCell sx={{ width: 150 }}>
                                                    <Chip size='small' color={readinessColor(item.state)} variant={Number(item.state) === 0 || Number(item.state) === 4 ? 'outlined' : 'filled'} label={label(readinessStates, item.state)} />
                                                    <Typography variant='caption' color='text.secondary' component='div'>{item.observed ? 'Observed' : item.acknowledged != null ? 'Your statement' : 'Not observed'}</Typography>
                                                </TableCell>
                                                <TableCell sx={{ width: 230 }}>
                                                    {item.canAcknowledge && !data.cancelled && (
                                                        <Box sx={{ display: 'flex', gap: 0.5 }}>
                                                            <Button size='small' disabled={busy || Number(item.acknowledged) === 0 && item.acknowledged != null} onClick={() => ack(character.characterId, item.key, 0)}>Done</Button>
                                                            <Button size='small' disabled={busy || Number(item.acknowledged) === 1} onClick={() => ack(character.characterId, item.key, 1)}>Won’t do</Button>
                                                            {item.acknowledged != null && <Button size='small' disabled={busy} onClick={() => ack(character.characterId, item.key, 2)}>Clear</Button>}
                                                        </Box>
                                                    )}
                                                </TableCell>
                                            </TableRow>
                                        ))}
                                    </TableBody>
                                </Table>
                            </TableContainer>
                        </Box>
                    ))}
                    <Notes title='Not modeled' items={data.notModeled} />
                </Box>
            )}
        </QueryState>
    );
};

const CreatePlan = ({ workspaceId, characters }: { workspaceId: Guid; characters: RaidCharacterOption[] }) => {
    const [content] = CatalogContent.use();
    const [create] = CreateRaidPlan.use();
    const [contentKey, setContentKey] = useState('');
    const [when, setWhen] = useState('');
    const [chosen, setChosen] = useState<string[]>([]);
    const done = useCallback(() => { setWhen(''); setChosen([]); }, []);
    const { run, error, busy } = useRun(done);
    const entries = content.data?.entries ?? [];
    const instant = when ? new Date(when) : undefined;
    const valid = !!contentKey && !!instant && !Number.isNaN(instant.getTime()) && chosen.length > 0;

    const submit = () => {
        if (!valid || !instant) return;
        create.workspaceId = workspaceId as never;
        create.content = contentKey as never;
        create.plannedAt = instant;
        create.characters = characters.filter(c => chosen.includes(c.id.toString())).map(c => c.id) as never;
        create.timeZoneId = browserZone();
        run(create);
    };

    return (
        <Box sx={{ display: 'flex', flexDirection: 'column', gap: 1 }}>
            <Box sx={{ display: 'flex', gap: 1, flexWrap: 'wrap', alignItems: 'center' }}>
                <TextField select size='small' label='Content' value={contentKey} onChange={e => setContentKey(e.target.value)} sx={{ minWidth: 220 }}>
                    {entries.map(entry => <MenuItem key={String(entry.key)} value={String(entry.key)}>{entry.name} ({label(contentTypes, entry.type)})</MenuItem>)}
                </TextField>
                <TextField size='small' type='datetime-local' label={`When (${browserZone()})`} value={when} onChange={e => setWhen(e.target.value)} slotProps={{ inputLabel: { shrink: true } }} />
                <TextField select size='small' label='Characters' value={chosen} onChange={e => setChosen(typeof e.target.value === 'string' ? e.target.value.split(',') : e.target.value as unknown as string[])}
                    slotProps={{ select: { multiple: true } }} sx={{ minWidth: 220 }}>
                    {characters.map(c => <MenuItem key={c.id.toString()} value={c.id.toString()}>{c.name}{c.isDemo ? ' (demo)' : ''}</MenuItem>)}
                </TextField>
                <Button variant='contained' onClick={submit} disabled={busy || !valid}>Plan</Button>
            </Box>
            <Typography variant='caption' color='text.secondary'>The time is stored as a UTC instant. Nothing is posted to any calendar.</Typography>
            <RunError error={error} />
        </Box>
    );
};

const emptyCalendarSelection = (workspaceKey: string) => ({ workspaceKey, ids: new Set<string>(), failed: false });

/** Content journal, raid plans and per-plan readiness. */
export const RaidsTab = ({ workspaceId, isDemo, characters }: { workspaceId: Guid; isDemo: boolean; characters: RaidCharacterOption[] }) => {
    const [plans] = RaidPlansInWorkspace.use({ workspaceId });
    const [content] = CatalogContent.use();
    const [reschedule] = RescheduleRaidPlan.use();
    const [cancel] = CancelRaidPlan.use();
    const { run, error, busy } = useRun();
    const [open, setOpen] = useState<string>();
    const [moves, setMoves] = useState<Record<string, string>>({});
    const [readinessVersion, setReadinessVersion] = useState(0);
    const workspaceKey = workspaceId.toString();
    const [calendar, setCalendar] = useState(() => emptyCalendarSelection(workspaceKey));
    if (calendar.workspaceKey !== workspaceKey) setCalendar(emptyCalendarSelection(workspaceKey));

    const sorted = plans.data.filter(plan => plan.workspaceId.toString() === workspaceKey)
        .sort((a, b) => new Date(a.plannedAt).getTime() - new Date(b.plannedAt).getTime());
    const selectedPlans = sorted.filter(plan => calendar.ids.has(plan.id.toString()));
    const canExport = plans.isAuthorized && plans.isSuccess && plans.hasData && !plans.isPerforming && !busy && selectedPlans.length > 0;

    const selectForCalendar = (id: string, checked: boolean) => {
        setCalendar(previous => {
            const ids = new Set(previous.ids);
            if (checked) ids.add(id);
            else ids.delete(id);
            return { ...previous, ids, failed: false };
        });
    };
    const exportCalendar = () => {
        if (!canExport) return;
        try {
            downloadRaidCalendar(selectedPlans, isDemo);
            setCalendar({ ...calendar, failed: false });
        } catch {
            setCalendar({ ...calendar, failed: true });
        }
    };

    const move = async (id: Guid) => {
        const value = moves[id.toString()];
        const instant = value ? new Date(value) : undefined;
        if (!instant || Number.isNaN(instant.getTime())) return;
        reschedule.raidPlanId = id as never;
        reschedule.plannedAt = instant;
        reschedule.timeZoneId = browserZone();
        if (await run(reschedule)) setReadinessVersion(v => v + 1);
    };
    const cancelPlan = (id: Guid) => {
        cancel.raidPlanId = id as never;
        cancel.reason = 0 as never;
        run(cancel);
    };

    return (
        <Box sx={{ display: 'flex', flexDirection: 'column', gap: 2 }}>
            <CatalogNotice catalog={content.data?.catalog} />
            <Panel title='Plan a run'>
                <CreatePlan workspaceId={workspaceId} characters={characters} />
            </Panel>
            <Panel title='Raid plans'>
                <RunError error={error} />
                <QueryState isPerforming={plans.isPerforming} hasData={plans.hasData} isAuthorized={plans.isAuthorized} isSuccess={plans.isSuccess} isEmpty={sorted.length === 0} emptyMessage='No raid plan yet.'>
                    <Typography variant='caption' color='text.secondary'>Download a one-time snapshot of the selected plans. It marks cancellations, but does not include resets or sync later changes.</Typography>
                    {sorted.map(plan => {
                        const id = plan.id.toString();
                        const start = formatInstant(plan.plannedAt, plan.timeZoneId);
                        return (
                            <Paper key={id} variant='outlined' sx={{ p: 1.5, display: 'flex', flexDirection: 'column', gap: 1 }}>
                                <Box sx={{ display: 'flex', gap: 1, alignItems: 'center', flexWrap: 'wrap' }}>
                                    <Typography variant='subtitle1' component='h3'>{plan.contentName}</Typography>
                                    <Typography variant='body2'>{start}</Typography>
                                    <Typography variant='caption' color='text.secondary'>UTC {new Date(plan.plannedAt).toISOString()}</Typography>
                                    <Chip size='small' variant='outlined' label={`${plan.characters.length} character(s)`} />
                                    {plan.cancelled && <Chip size='small' color='default' label={`Cancelled: ${label(cancelReasons, plan.cancelReason).toLowerCase()}`} />}
                                </Box>
                                {plan.history.length > 0 && (
                                    <Typography variant='caption' color='text.secondary'>
                                        Earlier times: {plan.history.map(change => formatInstant(change.plannedAt, change.timeZoneId)).join('; ')}
                                    </Typography>
                                )}
                                <Box sx={{ display: 'flex', gap: 1, alignItems: 'center', flexWrap: 'wrap' }}>
                                    <Button size='small' onClick={() => setOpen(open === id ? undefined : id)}>{open === id ? 'Hide readiness' : 'Readiness'}</Button>
                                    {!plan.cancelled && (
                                        <>
                                            <TextField size='small' type='datetime-local' label='New time' value={moves[id] ?? ''} onChange={e => setMoves(previous => ({ ...previous, [id]: e.target.value }))} slotProps={{ inputLabel: { shrink: true } }} />
                                            <Button size='small' disabled={busy || !moves[id]} onClick={() => move(plan.id)}>Reschedule</Button>
                                            <Button size='small' color='warning' disabled={busy} onClick={() => cancelPlan(plan.id)}>Cancel plan</Button>
                                        </>
                                    )}
                                    <Checkbox label='Include in calendar export' aria-label={`Include in calendar export: ${plan.contentName}, ${start}`}
                                        checked={calendar.ids.has(id)} onChange={checked => selectForCalendar(id, checked)} />
                                </Box>
                                {open === id && <PlanReadiness key={`${id}-${readinessVersion}`} raidPlanId={plan.id} />}
                            </Paper>
                        );
                    })}
                    <Box>
                        <CratisButton variant='outline' label='Download selected plans (.ics)' disabled={!canExport} onClick={exportCalendar} />
                    </Box>
                    <RunError error={calendar.failed ? 'Could not download the raid calendar. Try again.' : undefined} />
                </QueryState>
            </Panel>
            <Panel title='Content journal'>
                <QueryState isPerforming={content.isPerforming} hasData={content.hasData} isAuthorized={content.isAuthorized} isSuccess={content.isSuccess} isEmpty={(content.data?.entries ?? []).length === 0} emptyMessage='The catalog has no content.'>
                    <TableContainer>
                        <Table size='small' aria-label='Content journal'>
                            <TableHead>
                                <TableRow>{['Content', 'Type', 'Level', 'Attunement', 'Reset', 'Release', 'Bosses'].map(h => <TableCell key={h}>{h}</TableCell>)}</TableRow>
                            </TableHead>
                            <TableBody>
                                {(content.data?.entries ?? []).map(entry => (
                                    <TableRow key={String(entry.key)}>
                                        <TableCell>{entry.name}{entry.provenance.isFixture && <Chip size='small' variant='outlined' label='Fixture' sx={{ ml: 1 }} />}</TableCell>
                                        <TableCell>{label(contentTypes, entry.type)}</TableCell>
                                        <TableCell>{entry.minLevel ?? 'Unknown'}</TableCell>
                                        <TableCell>{entry.attunementName ?? (entry.attunement ? String(entry.attunement) : 'None known')}</TableCell>
                                        <TableCell>{label(resetRules, entry.reset)}</TableCell>
                                        <TableCell>{entry.releaseConfirmed && entry.releaseSourceUrl ? <a href={entry.releaseSourceUrl} target='_blank' rel='noreferrer'>Confirmed (source)</a> : 'Not confirmed'}</TableCell>
                                        <TableCell>{entry.bosses.join(', ') || 'Unknown'}</TableCell>
                                    </TableRow>
                                ))}
                            </TableBody>
                        </Table>
                    </TableContainer>
                </QueryState>
            </Panel>
        </Box>
    );
};
