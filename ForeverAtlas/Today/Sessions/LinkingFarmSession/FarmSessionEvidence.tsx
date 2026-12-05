// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useEffect, useRef, useState } from 'react';
import { Link } from 'react-router-dom';
import { Alert, Button, MenuItem, Stack, TextField, Typography } from '@mui/material';
import { DialogButtons, DialogResult, useConfirmationDialog } from '@cratis/arc.react/dialogs';
import { Guid } from '@cratis/fundamentals';
import { Money, Panel } from '../../../Design/Planning';
import { QueryState } from '../../../Design/QueryState';
import { useCommandRunner } from '../../../Design/useCommandRunner';
import { FarmSessionSource } from '../../../Farming/FarmSessionSource';
import { formatDuration, formatInstant } from '../../../Farming/money';
import { useCharacterNames } from '../../../Farming/useCharacterNames';
import { FarmSessionEvidenceForRecommendation, FarmSessionEvidenceOption, FarmSessionEvidenceOutcome, LinkRecommendationFarmSession } from './LinkingFarmSession';

interface FarmSessionEvidenceProps {
    workspaceId: Guid;
    recommendationId: Guid;
}

const SessionOutcome = ({ outcome, workspaceId, label }: { outcome: FarmSessionEvidenceOutcome; workspaceId: Guid; label: string }) => (
    <>
        <Typography>{label}</Typography>
        <Typography>Active time: {formatDuration(outcome.activeSeconds)}</Typography>
        <Typography>Realized net cash (recorded gold and sales less costs): <Money copper={outcome.recordedNetCashCopper} unknown='No cash entries recorded' /></Typography>
        <Typography>Current estimate of unsold loot (priced portion only): <Money copper={outcome.estimatedUnsoldLootCopper} />
            {outcome.unpricedLootLines > 0 && ` · ${outcome.unpricedLootLines} unpriced loot lines`}
        </Typography>
        <Typography variant='body2' color='text.secondary'>
            Observed net purse movement: {outcome.session.source === FarmSessionSource.addonTelemetry
                ? 'See the addon observation in the journal notes. Purse movement is not profit.'
                : outcome.session.source === FarmSessionSource.lootAppraiserReloaded ? 'Unknown.' : 'Not tracked for manual sessions.'}
        </Typography>
        <Button component={Link} to={`/farming?workspace=${workspaceId}`}>Farming journal</Button>
    </>
);

interface SessionPickerProps extends FarmSessionEvidenceProps {
    options: FarmSessionEvidenceOption[];
    label: (session: FarmSessionEvidenceOption) => string;
}

const SessionPicker = ({ workspaceId, recommendationId, options, label }: SessionPickerProps) => {
    const [command] = LinkRecommendationFarmSession.use();
    const [showConfirmation] = useConfirmationDialog();
    const [selectedId, setSelectedId] = useState('');
    const [confirming, setConfirming] = useState(false);
    const [confirmationFailed, setConfirmationFailed] = useState(false);
    const mounted = useRef(false);
    const runner = useCommandRunner('The farm session could not be linked.');
    const selected = options.find(session => session.id.toString() === selectedId);
    const busy = confirming || runner.busy || runner.succeeded;

    useEffect(() => {
        mounted.current = true;
        return () => { mounted.current = false; };
    }, []);

    const link = async () => {
        if (!selected || busy) return;
        setConfirming(true);
        setConfirmationFailed(false);
        try {
            const result = await showConfirmation('Link this farm session?',
                `${label(selected)}. This session can only be linked to one saved recommendation.`, DialogButtons.YesNo);
            if (result !== DialogResult.Yes || !mounted.current) return;
            command.workspaceId = workspaceId;
            command.recommendationId = recommendationId;
            command.farmSessionId = selected.id;
            command.confirmed = true;
            await runner.run(() => command.execute());
        } catch {
            if (mounted.current) setConfirmationFailed(true);
        } finally {
            if (mounted.current) setConfirming(false);
        }
    };

    return <Stack spacing={1.5}>
        <Typography variant='body2'>Link the session you used for this recommendation. This records evidence only; it does not change totals or rankings.</Typography>
        {options.length > 0 ? <>
            <TextField select label='Finished farm session' value={selected ? selectedId : ''} disabled={busy}
                onChange={event => setSelectedId(event.target.value)}>
                {options.map(session => <MenuItem key={session.id.toString()} value={session.id.toString()}>{label(session)}</MenuItem>)}
            </TextField>
            <Button variant='outlined' disabled={busy || !selected} onClick={() => void link()}>Link farm session</Button>
        </> : <Typography color='text.secondary'>No eligible unlinked sessions in this workspace.</Typography>}
        {confirmationFailed && <Alert severity='error'>The farm session could not be linked.</Alert>}
        {runner.errors.map(message => <Alert key={message} severity='error'>{message}</Alert>)}
        {runner.succeeded && <Alert severity='success'>Link saved. Waiting for the journal evidence.</Alert>}
    </Stack>;
};

export const FarmSessionEvidence = ({ workspaceId, recommendationId }: FarmSessionEvidenceProps) => {
    const [query] = FarmSessionEvidenceForRecommendation.use({ workspaceId, recommendationId });
    const { nameOf } = useCharacterNames(workspaceId.toString());
    const evidence = query.data;
    const label = (session: FarmSessionEvidenceOption) => {
        const character = session.characterId ? nameOf(session.characterId) : 'No recorded character';
        const source = session.source === FarmSessionSource.lootAppraiserReloaded
            ? 'LootAppraiser Reloaded' : session.source === FarmSessionSource.addonTelemetry ? 'Addon' : 'Manual';
        return `${formatInstant(session.startedAt)} – ${formatInstant(session.endedAt)} · ${character} · ${session.route ?? 'No recorded route'} · ${source}`;
    };

    return <Panel title='Farm session outcome'>
        <QueryState isAuthorized={query.isAuthorized} isSuccess={query.isSuccess} hasData={query.hasData} isPerforming={query.isPerforming}>
            {evidence?.isLinked ? (evidence.outcome
                ? <SessionOutcome outcome={evidence.outcome} workspaceId={workspaceId} label={label(evidence.outcome.session)} />
                : <Alert severity='warning'>The linked session is not available.</Alert>) :
                <SessionPicker workspaceId={workspaceId} recommendationId={recommendationId} options={evidence?.eligibleSessions ?? []} label={label} />}
        </QueryState>
    </Panel>;
};
