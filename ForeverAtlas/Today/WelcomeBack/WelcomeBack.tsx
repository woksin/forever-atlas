// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useEffect, useState, type ReactNode } from 'react';
import { Link as RouterLink } from 'react-router-dom';
import { useTranslation } from '@cratis/arc.react';
import { Dialog, DialogInitialFocus } from '@cratis/components/Dialogs';
import type { Guid } from '@cratis/fundamentals';
import { Alert, Button, Stack, Typography } from '@mui/material';
import { QueryState } from '../../Design/QueryState';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { useGroupUndoToast } from '../../Workspaces/Changes/GroupUndoToast';
import { useVisitDigest } from '../SinceLastVisit/visitContext';
import { ChecklistForReturn, WelcomeBackOpportunity } from './Reading/Reading';
import { ReturnAgenda } from './ReturnAgenda';
import { welcomeBackText } from './welcomeBackText';

const steps = ['stale', 'agenda', 'expiries', 'market', 'goals'] as const;
const memory = new Map<string, string>();
const storageKey = (workspaceId: Guid) => `forever-atlas.welcome-back.${workspaceId}`;
const dismissed = (key: string, anchor: string) => {
    if (memory.get(key) === anchor) return true;
    try { return localStorage.getItem(key) === anchor; } catch { return false; }
};

const ReturnList = ({ rows }: { rows: ReactNode[] }) => {
    const text = useTranslation(welcomeBackText);
    return rows.length > 0 ? <Stack component='ul' spacing={0.75} sx={{ pl: 3, my: 0 }}>{rows}</Stack> : <Typography>{text.empty}</Typography>;
};

const ReturnDialog = ({ workspaceId, anchor, onDismiss, onApplied }: {
    workspaceId: Guid; anchor: string; onDismiss: () => void; onApplied: (ids: string[]) => void;
}) => {
    const text = useTranslation(welcomeBackText);
    const { dateTime, fill } = useMessageFormat();
    const visit = useVisitDigest();
    const previousVisit = (visit?.workspaceId === workspaceId.toString() ? visit.previous.toISOString() : anchor);
    const workspace = encodeURIComponent(workspaceId.toString());
    const [result] = ChecklistForReturn.use({ workspaceId, newestEvidence: anchor, previousVisit });
    const [step, setStep] = useState(0);
    const [busy, setBusy] = useState(false);
    const [applied, setApplied] = useState(false);
    const key = steps[step];
    const data = result.data;
    const unavailable = <Alert severity='warning'>{text.unavailable}</Alert>;
    const advance = () => step === steps.length - 1 ? onDismiss() : setStep(index => index + 1);
    const sectionName = (section: string) => text.sections[section as keyof typeof text.sections] ?? section;

    const content = () => {
        if (!data) return unavailable;
        switch (key) {
        case 'stale': return <>
            <ReturnList rows={data.characters.map(row => <li key={row.id.toString()}>
                {fill(text.character, { name: row.name, at: dateTime(row.observedAt) })}
                {row.sections.length > 0 && <Typography variant='body2'>{row.sections.map(sectionName).join(', ')}</Typography>}
            </li>)} />
            <Button component={RouterLink} to={`/settings/coverage?workspace=${workspace}`} onClick={onDismiss} sx={{ alignSelf: 'start' }}>{text.coverage}</Button>
        </>;
        case 'agenda': return <ReturnAgenda workspaceId={workspaceId} reminders={data.reminders} timers={data.timers} busy={busy}
            onBusy={setBusy} onApplied={ids => { setApplied(true); onApplied(ids); }} />;
        case 'expiries': return <>
            <Typography>{text.expiryHelp}</Typography>
            {data.mail == null && unavailable}
            {(data.auctions.length > 0 || data.mail != null) && <ReturnList rows={[
                ...data.auctions.map(row => <li key={row.key}>{fill(text.auction, {
                    name: row.characterName, item: row.itemId, at: dateTime(row.expiresAt),
                })}</li>),
                ...(data.mail ?? []).map(row => <li key={`mail:${row.id}`}>{fill(text.mail, {
                    name: row.characterName, at: dateTime(row.expiresAt),
                })}</li>),
            ]} />}
        </>;
        case 'market': return <>
            <Typography>{text.marketHelp}</Typography>
            {data.market == null ? unavailable : <ReturnList rows={data.market.map(row => <li key={`${row.market}:${row.source}`}>
                {fill(text.marketRow, { market: row.market, source: row.source, at: dateTime(row.observedAt) })}
            </li>)} />}
        </>;
        case 'goals': return data.goals == null ? unavailable : <ReturnList rows={data.goals.map(row => <li key={row.id.toString()}>
            {fill(text.goal, { name: row.name, at: dateTime(row.deadline) })}{' '}
            <Button component={RouterLink} to={`/goals?workspace=${workspace}&edit=${encodeURIComponent(row.id.toString())}`} size='small' onClick={onDismiss}>{text.editGoal}</Button>
        </li>)} />;
        }
    };

    return <Dialog title={text.title} buttons={null} initialFocus={DialogInitialFocus.Content} isBusy={busy} dismissable={!busy}
        closeAriaLabel={text.close} onClose={() => { if (!busy) onDismiss(); }}>
        <Stack spacing={1.5} sx={{ overflowWrap: 'anywhere' }}>
            <Typography color='text.secondary'>{fill(text.intro, { at: dateTime(anchor) })}</Typography>
            <Typography role='status'>{fill(text.progress, { step: step + 1, total: steps.length })}</Typography>
            <Typography component='h2' variant='h3'>{text[key]}</Typography>
            <QueryState {...result} isEmpty={false}>{content()}</QueryState>
            {applied && <Alert severity='success' action={<Button component={RouterLink} to={`/settings?workspace=${workspace}#recent-changes`} onClick={onDismiss}>{text.changes}</Button>}>
                {text.changed}
            </Alert>}
            <Stack direction='row' spacing={1} flexWrap='wrap' useFlexGap>
                <Button disabled={busy} onClick={onDismiss}>{text.close}</Button>
                {step < steps.length - 1 && <Button disabled={busy} onClick={advance}>{text.skip}</Button>}
                <Button variant='contained' disabled={busy} onClick={advance}>{step === steps.length - 1 ? text.finish : text.next}</Button>
            </Stack>
        </Stack>
    </Dialog>;
};

const ReturnPrompt = ({ workspaceId, anchor }: { workspaceId: Guid; anchor: string }) => {
    const key = storageKey(workspaceId);
    const [closed, setClosed] = useState(() => dismissed(key, anchor));
    const [undoWorkspace, setUndoWorkspace] = useState<Guid>();
    const undo = useGroupUndoToast(undoWorkspace);
    useEffect(() => {
        if (closed) return;
        memory.set(key, anchor);
        try { localStorage.setItem(key, anchor); } catch { /* Remember in this session. */ }
    }, [closed, key, anchor]);
    return <>{!closed && <ReturnDialog workspaceId={workspaceId} anchor={anchor} onDismiss={() => setClosed(true)} onApplied={ids => { setUndoWorkspace(workspaceId); undo.expect(ids); }} />}{undo.element}</>;
};

export const WelcomeBack = ({ workspaceId }: { workspaceId: Guid }) => {
    const [gate] = WelcomeBackOpportunity.use({ workspaceId });
    if (!gate.isSuccess || !gate.data?.isDue || !gate.data.newestEvidence) return null;
    const anchor = new Date(gate.data.newestEvidence).toISOString();
    return <ReturnPrompt key={anchor} workspaceId={workspaceId} anchor={anchor} />;
};
