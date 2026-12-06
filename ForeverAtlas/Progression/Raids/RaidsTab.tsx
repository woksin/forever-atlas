// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useCallback, useState } from 'react';
import { Box, Button, Chip, Link, MenuItem, Paper, TableBody, TableCell, TableContainer, TableHead, TableRow, TextField, Typography } from '@mui/material';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Checkbox } from '@cratis/components/Common';
import { Link as RouterLink } from 'react-router-dom';
import { RaidCalendarPanel } from './ExportCalendar/RaidCalendarPanel';
import { formatRaidTime } from './raidTime';
import { RaidPlansInWorkspace } from './Plans/Plans';
import { ReadinessForPlan } from './Readiness/Readiness';
import { CatalogContent } from './Journal/Journal';
import { CreateRaidPlan } from './Planning/Planning';
import { RescheduleRaidPlan } from './Rescheduling/Rescheduling';
import { CancelRaidPlan } from './Cancellation/Cancellation';
import { AcknowledgePrepItem } from './PrepAcknowledgement/PrepAcknowledgement';
import { QueryState } from '../../Design/QueryState';
import { fillTemplate } from '../../Localization/fillTemplate';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import {
    CatalogNotice, DemoChip, Notes, Panel, RunError, label, useProgressionLabels, useRun,
} from '../progressionShared';
import { progressionText } from '../progressionText';
import { raidsText } from './raidsText';
import { CombatLogPanel } from '../CombatLogs/CombatLogPanel';
import { stackedRowsSx } from '../../Design/responsive';
import { CardTable } from '../../Design/CardTable';
import { stackedFormSx } from '../../Design/responsive';

export interface RaidCharacterOption {
    id: Guid;
    name: string;
    isDemo: boolean;
}

const browserZone = (): string => Intl.DateTimeFormat().resolvedOptions().timeZone;
const readinessColor = (state: unknown) => Number(state) === 1 ? 'success' as const : Number(state) === 2 ? 'error' as const : Number(state) === 3 ? 'info' as const : 'default' as const;

const PlanReadiness = ({ workspaceId, raidPlanId }: { workspaceId: Guid; raidPlanId: Guid }) => {
    const { readiness: text } = useTranslation(raidsText);
    const { common: shared } = useTranslation(progressionText);
    const labels = useProgressionLabels();
    const [result, perform] = ReadinessForPlan.use({ workspaceId, raidPlanId });
    const refresh = useCallback(() => { perform({ workspaceId, raidPlanId }); }, [perform, raidPlanId, workspaceId]);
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
        <QueryState isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess} isEmpty={!data || !data.contentName} emptyMessage={text.notFound}>
            {data && (
                <Box sx={{ display: 'flex', flexDirection: 'column', gap: 1.5 }}>
                    <RunError error={error} />
                    {data.plannedWithCatalogVersion !== data.catalog.version && (
                        <Typography variant='caption' color='warning.main'>{fillTemplate(text.catalogDiffers, { planned: data.plannedWithCatalogVersion, current: data.catalog.version })}</Typography>
                    )}
                    {data.characters.map(character => (
                        <Box key={character.characterId.toString()} sx={{ display: 'flex', flexDirection: 'column', gap: 0.5 }}>
                            <Box sx={{ display: 'flex', gap: 1, alignItems: 'center', flexWrap: 'wrap' }}>
                                <Typography variant='subtitle2'>{character.found ? String(character.name) : text.characterNotFound}</Typography>
                                <DemoChip isDemo={character.isDemo} />
                                <Chip size='small' color={readinessColor(character.overall)} variant={Number(character.overall) === 0 ? 'outlined' : 'filled'} label={label(labels.readinessStates, character.overall, shared.unknown)} />
                                <Typography variant='caption' color='text.secondary'>{fillTemplate(text.counts, { notReady: character.notReady, unknown: character.unknown, open: character.open })}</Typography>
                            </Box>
                            {character.found && !data.cancelled && <Link component={RouterLink} variant='body2' sx={{ alignSelf: 'start' }}
                                to={{ pathname: '/raid-prep', search: new URLSearchParams({ character: character.characterId.toString(), plan: raidPlanId.toString() }).toString() }}>
                                {fillTemplate(text.characterPrep, { name: String(character.name) })}
                            </Link>}
                            <TableContainer>
                                <CardTable size='small' aria-label={fillTemplate(text.tableLabel, { name: String(character.name) })} sx={stackedRowsSx}>
                                    <TableBody>
                                        {character.items.map(item => (
                                            <TableRow key={item.key}>
                                                <TableCell sx={{ width: 110 }}>{label(labels.prepCategories, item.category, shared.unknown)}</TableCell>
                                                <TableCell>
                                                    {item.label}{!item.required && <Typography variant='caption' color='text.secondary'>{text.notRequirement}</Typography>}
                                                    <Typography variant='caption' color='text.secondary' component='div'>{item.detail}{item.note ? ` ${item.note}` : ''}</Typography>
                                                </TableCell>
                                                <TableCell sx={{ width: 150 }}>
                                                    <Chip size='small' color={readinessColor(item.state)} variant={Number(item.state) === 0 || Number(item.state) === 4 ? 'outlined' : 'filled'} label={label(labels.readinessStates, item.state, shared.unknown)} />
                                                    <Typography variant='caption' color='text.secondary' component='div'>{item.observed ? text.observed : item.acknowledged != null ? text.yourStatement : text.notObserved}</Typography>
                                                </TableCell>
                                                <TableCell sx={{ width: 230 }}>
                                                    {item.canAcknowledge && !data.cancelled && (
                                                        <Box sx={{ display: 'flex', gap: 0.5 }}>
                                                            <Button size='small' disabled={busy || Number(item.acknowledged) === 0 && item.acknowledged != null} onClick={() => ack(character.characterId, item.key, 0)}>{text.done}</Button>
                                                            <Button size='small' disabled={busy || Number(item.acknowledged) === 1} onClick={() => ack(character.characterId, item.key, 1)}>{text.wontDo}</Button>
                                                            {item.acknowledged != null && <Button size='small' disabled={busy} onClick={() => ack(character.characterId, item.key, 2)}>{text.clear}</Button>}
                                                        </Box>
                                                    )}
                                                </TableCell>
                                            </TableRow>
                                        ))}
                                    </TableBody>
                                </CardTable>
                            </TableContainer>
                        </Box>
                    ))}
                    <Notes title={text.notModeled} items={data.notModeled} />
                </Box>
            )}
        </QueryState>
    );
};

const CreatePlan = ({ workspaceId, characters }: { workspaceId: Guid; characters: RaidCharacterOption[] }) => {
    const { create: text } = useTranslation(raidsText);
    const { common: shared } = useTranslation(progressionText);
    const labels = useProgressionLabels();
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
            <Box sx={{ display: 'flex', gap: 1, flexWrap: 'wrap', alignItems: 'center', ...stackedFormSx }}>
                <TextField select size='small' label={text.content} value={contentKey} onChange={e => setContentKey(e.target.value)} sx={{ minWidth: 220 }}>
                    {entries.map(entry => <MenuItem key={String(entry.key)} value={String(entry.key)}>{entry.name} ({label(labels.contentTypes, entry.type, shared.unknown)})</MenuItem>)}
                </TextField>
                <TextField size='small' type='datetime-local' label={fillTemplate(text.when, { zone: browserZone() })} value={when} onChange={e => setWhen(e.target.value)} slotProps={{ inputLabel: { shrink: true } }} />
                <TextField select size='small' label={text.characters} value={chosen} onChange={e => setChosen(typeof e.target.value === 'string' ? e.target.value.split(',') : e.target.value as unknown as string[])}
                    slotProps={{ select: { multiple: true } }} sx={{ minWidth: 220 }}>
                    {characters.map(c => <MenuItem key={c.id.toString()} value={c.id.toString()}>{c.name}{c.isDemo ? text.demo : ''}</MenuItem>)}
                </TextField>
                <Button variant='contained' onClick={submit} disabled={busy || !valid}>{text.plan}</Button>
            </Box>
            <Typography variant='caption' color='text.secondary'>{text.note}</Typography>
            <RunError error={error} />
        </Box>
    );
};

const emptyCalendarSelection = (workspaceKey: string) => ({ workspaceKey, ids: new Set<string>() });

/** Content journal, raid plans and per-plan readiness. */
export const RaidsTab = ({ workspaceId, isDemo, characters }: { workspaceId: Guid; isDemo: boolean; characters: RaidCharacterOption[] }) => {
    const { tab: text } = useTranslation(raidsText);
    const { common: shared } = useTranslation(progressionText);
    const labels = useProgressionLabels();
    const { locale } = useMessageFormat();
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
    const plansReady = plans.isAuthorized && plans.isSuccess && plans.hasData && !plans.isPerforming;

    const selectForCalendar = (id: string, checked: boolean) => {
        setCalendar(previous => {
            const ids = new Set(previous.ids);
            if (checked) ids.add(id);
            else ids.delete(id);
            return { ...previous, ids };
        });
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
            <Panel title={text.planRun}>
                <CreatePlan workspaceId={workspaceId} characters={characters} />
            </Panel>
            {!isDemo && <CombatLogPanel key={workspaceId.toString()} workspaceId={workspaceId} characters={characters} />}
            <Panel title={text.plans}>
                <RunError error={error} />
                <QueryState isPerforming={plans.isPerforming} hasData={plans.hasData} isAuthorized={plans.isAuthorized} isSuccess={plans.isSuccess} isEmpty={sorted.length === 0} emptyMessage={text.noPlans}>
                    {sorted.map(plan => {
                        const id = plan.id.toString();
                        const start = formatRaidTime(plan.plannedAt, plan.timeZoneId, locale);
                        return (
                            <Paper key={id} variant='outlined' sx={{ p: 1.5, display: 'flex', flexDirection: 'column', gap: 1 }}>
                                <Box sx={{ display: 'flex', gap: 1, alignItems: 'center', flexWrap: 'wrap' }}>
                                    <Typography variant='subtitle1' component='h3'>{plan.contentName}</Typography>
                                    <Typography variant='body2'>{start}</Typography>
                                    <Typography variant='caption' color='text.secondary'>{fillTemplate(text.utc, { time: new Date(plan.plannedAt).toISOString() })}</Typography>
                                    <Chip size='small' variant='outlined' label={fillTemplate(text.characterCount, { count: plan.characters.length })} />
                                    {plan.cancelled && <Chip size='small' color='default' label={fillTemplate(text.cancelled, { reason: label(labels.cancelReasons, plan.cancelReason, shared.unknown).toLowerCase() })} />}
                                </Box>
                                {plan.history.length > 0 && (
                                    <Typography variant='caption' color='text.secondary'>
                                        {fillTemplate(text.earlier, { times: plan.history.map(change => formatRaidTime(change.plannedAt, change.timeZoneId, locale)).join('; ') })}
                                    </Typography>
                                )}
                                <Box sx={{ display: 'flex', gap: 1, alignItems: 'center', flexWrap: 'wrap' }}>
                                    <Button size='small' onClick={() => setOpen(open === id ? undefined : id)}>{open === id ? text.hideReadiness : text.readiness}</Button>
                                    {!plan.cancelled && (
                                        <>
                                            <TextField size='small' type='datetime-local' label={text.newTime} value={moves[id] ?? ''} onChange={e => setMoves(previous => ({ ...previous, [id]: e.target.value }))} slotProps={{ inputLabel: { shrink: true } }} />
                                            <Button size='small' disabled={busy || !moves[id]} onClick={() => move(plan.id)}>{text.reschedule}</Button>
                                            <Button size='small' color='warning' disabled={busy} onClick={() => cancelPlan(plan.id)}>{text.cancelPlan}</Button>
                                        </>
                                    )}
                                    <Checkbox label={text.includeInCalendar} aria-label={fillTemplate(text.includeInCalendarLabel, { content: plan.contentName, start })}
                                        checked={calendar.ids.has(id)} onChange={checked => selectForCalendar(id, checked)} />
                                </Box>
                                {open === id && <PlanReadiness key={`${id}-${readinessVersion}`} workspaceId={workspaceId} raidPlanId={plan.id} />}
                            </Paper>
                        );
                    })}
                </QueryState>
            </Panel>
            <RaidCalendarPanel key={workspaceKey} workspaceId={workspaceId} isDemo={isDemo} plans={selectedPlans} plansReady={plansReady} busy={busy} />
            <Panel title={text.journal}>
                <QueryState isPerforming={content.isPerforming} hasData={content.hasData} isAuthorized={content.isAuthorized} isSuccess={content.isSuccess} isEmpty={(content.data?.entries ?? []).length === 0} emptyMessage={text.noContent}>
                    <TableContainer>
                        <CardTable size='small' aria-label={text.journal}>
                            <TableHead>
                                <TableRow>{Object.values(text.columns).map(h => <TableCell key={h}>{h}</TableCell>)}</TableRow>
                            </TableHead>
                            <TableBody>
                                {(content.data?.entries ?? []).map(entry => (
                                    <TableRow key={String(entry.key)}>
                                        <TableCell component='th' scope='row'>{entry.name}{entry.provenance.isFixture && <Chip size='small' variant='outlined' label={text.fixture} sx={{ ml: 1 }} />}</TableCell>
                                        <TableCell>{label(labels.contentTypes, entry.type, shared.unknown)}</TableCell>
                                        <TableCell>{entry.minLevel ?? text.unknown}</TableCell>
                                        <TableCell>{entry.attunementName ?? (entry.attunement ? String(entry.attunement) : text.noneKnown)}</TableCell>
                                        <TableCell>{label(labels.resetRules, entry.reset, shared.unknown)}</TableCell>
                                        <TableCell>{entry.releaseConfirmed && entry.releaseSourceUrl ? <a href={entry.releaseSourceUrl} target='_blank' rel='noreferrer'>{text.confirmed}</a> : text.notConfirmed}</TableCell>
                                        <TableCell>{entry.bosses.join(', ') || text.unknown}</TableCell>
                                    </TableRow>
                                ))}
                            </TableBody>
                        </CardTable>
                    </TableContainer>
                </QueryState>
            </Panel>
        </Box>
    );
};
