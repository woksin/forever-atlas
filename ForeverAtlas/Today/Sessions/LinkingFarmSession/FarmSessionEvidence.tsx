// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useEffect, useRef, useState } from 'react';
import { Link } from 'react-router-dom';
import { useTranslation } from '@cratis/arc.react';
import { Alert, Button, MenuItem, Stack, TextField, Typography } from '@mui/material';
import { DialogButtons, DialogResult, useConfirmationDialog } from '@cratis/arc.react/dialogs';
import { Guid } from '@cratis/fundamentals';
import { Money, Panel } from '../../../Design/Planning';
import { QueryState } from '../../../Design/QueryState';
import { useCommandRunner } from '../../../Design/useCommandRunner';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { todayText } from '../../todayText';
import { FarmSessionSource } from '../../../Farming/FarmSessionSource';
import { formatDuration, formatInstant } from '../../../Farming/money';
import { useCharacterNames } from '../../../Farming/useCharacterNames';
import { FarmSessionEvidenceForRecommendation, FarmSessionEvidenceOption, FarmSessionEvidenceOutcome, LinkRecommendationFarmSession } from './LinkingFarmSession';

interface FarmSessionEvidenceProps {
    workspaceId: Guid;
    recommendationId: Guid;
}

const SessionOutcome = ({ outcome, workspaceId, label }: { outcome: FarmSessionEvidenceOutcome; workspaceId: Guid; label: string }) => {
    const { farm: text } = useTranslation(todayText);
    const format = useMessageFormat();
    return (
        <>
            <Typography>{label}</Typography>
            <Typography>{format.fill(text.activeTime, { duration: formatDuration(outcome.activeSeconds) })}</Typography>
            <Typography>{format.parts(text.realizedNet, { money: <Money copper={outcome.recordedNetCashCopper} unknown={text.noCashEntries} /> })}</Typography>
            <Typography>{format.parts(text.unsoldLoot, { money: <Money copper={outcome.estimatedUnsoldLootCopper} /> })}
                {outcome.unpricedLootLines > 0 && format.fill(text.unpricedLines, { count: outcome.unpricedLootLines })}
            </Typography>
            <Typography variant='body2' color='text.secondary'>
                {format.fill(text.purse, {
                    movement: outcome.session.source === FarmSessionSource.addonTelemetry
                        ? text.purseAddon
                        : outcome.session.source === FarmSessionSource.lootAppraiserReloaded ? text.purseUnknown : text.purseManual,
                })}
            </Typography>
            <Button component={Link} to={`/farming?workspace=${workspaceId}`}>{text.journal}</Button>
        </>
    );
};

interface SessionPickerProps extends FarmSessionEvidenceProps {
    options: FarmSessionEvidenceOption[];
    label: (session: FarmSessionEvidenceOption) => string;
}

const SessionPicker = ({ workspaceId, recommendationId, options, label }: SessionPickerProps) => {
    const { farm: text } = useTranslation(todayText);
    const format = useMessageFormat();
    const [command] = LinkRecommendationFarmSession.use();
    const [showConfirmation] = useConfirmationDialog();
    const [selectedId, setSelectedId] = useState('');
    const [confirming, setConfirming] = useState(false);
    const [confirmationFailed, setConfirmationFailed] = useState(false);
    const mounted = useRef(false);
    const runner = useCommandRunner(text.linkFailure);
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
            const result = await showConfirmation(text.confirmTitle,
                format.fill(text.confirmBody, { session: label(selected) }), DialogButtons.YesNo);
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
        <Typography variant='body2'>{text.linkIntro}</Typography>
        {options.length > 0 ? <>
            <TextField select label={text.finishedSession} value={selected ? selectedId : ''} disabled={busy}
                onChange={event => setSelectedId(event.target.value)}>
                {options.map(session => <MenuItem key={session.id.toString()} value={session.id.toString()}>{label(session)}</MenuItem>)}
            </TextField>
            <Button variant='outlined' disabled={busy || !selected} onClick={() => void link()}>{text.link}</Button>
        </> : <Typography color='text.secondary'>{text.noEligible}</Typography>}
        {confirmationFailed && <Alert severity='error'>{text.linkFailure}</Alert>}
        {runner.errors.map(message => <Alert key={message} severity='error'>{message}</Alert>)}
        {runner.succeeded && <Alert severity='success'>{text.linkSaved}</Alert>}
    </Stack>;
};

export const FarmSessionEvidence = ({ workspaceId, recommendationId }: FarmSessionEvidenceProps) => {
    const { farm: text } = useTranslation(todayText);
    const format = useMessageFormat();
    const [query] = FarmSessionEvidenceForRecommendation.use({ workspaceId, recommendationId });
    const { nameOf } = useCharacterNames(workspaceId.toString());
    const evidence = query.data;
    const label = (session: FarmSessionEvidenceOption) => {
        const character = session.characterId ? nameOf(session.characterId) : text.noCharacter;
        const source = session.source === FarmSessionSource.lootAppraiserReloaded
            ? 'LootAppraiser Reloaded' : session.source === FarmSessionSource.addonTelemetry ? text.sourceAddon : text.sourceManual;
        return format.fill(text.sessionLabel, {
            started: formatInstant(session.startedAt), ended: formatInstant(session.endedAt), character, route: session.route ?? text.noRoute, source,
        });
    };

    return <Panel title={text.title}>
        <QueryState isAuthorized={query.isAuthorized} isSuccess={query.isSuccess} hasData={query.hasData} isPerforming={query.isPerforming}>
            {evidence?.isLinked ? (evidence.outcome
                ? <SessionOutcome outcome={evidence.outcome} workspaceId={workspaceId} label={label(evidence.outcome.session)} />
                : <Alert severity='warning'>{text.unavailable}</Alert>) :
                <SessionPicker workspaceId={workspaceId} recommendationId={recommendationId} options={evidence?.eligibleSessions ?? []} label={label} />}
        </QueryState>
    </Panel>;
};
