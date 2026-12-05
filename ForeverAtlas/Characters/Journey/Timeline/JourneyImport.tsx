// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useAdapterDriftCheck } from '../../../Accounts/Import/AdapterDrift/AdapterDriftNotice';
import { ImportDriftNotices } from '../../../Accounts/Import/ImportDriftNotices';
import { type ChangeEvent, useId, useLayoutEffect, useRef, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Alert, Box, Button, Typography } from '@mui/material';
import { type ICommandResult } from '@cratis/arc/commands';
import { Guid } from '@cratis/fundamentals';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { charactersText, type CharactersText } from '../../charactersText';
import { ImportAutoBiographerJourney } from '../Importing/Importing';
import { PreviewAutoBiographerJourney, type AutoBiographerJourneyPreview } from '../Previewing/Previewing';
import { JourneyMomentKind } from '../JourneyMoment';

type Review = { fileName: string; content: string; preview: AutoBiographerJourneyPreview };

type Props = { characterId: string; workspaceId: string; isDemo: boolean };

const kindKeys: Record<number, 'kindLevels' | 'kindDeaths' | 'kindZones' | 'kindSubzones' | 'kindQuests' | 'kindBosses'> = {
    [JourneyMomentKind.levelReached]: 'kindLevels',
    [JourneyMomentKind.died]: 'kindDeaths',
    [JourneyMomentKind.zoneFirstVisited]: 'kindZones',
    [JourneyMomentKind.subZoneFirstVisited]: 'kindSubzones',
    [JourneyMomentKind.questTurnedIn]: 'kindQuests',
    [JourneyMomentKind.bossKilled]: 'kindBosses',
};

const commandFailure = (outcome: Pick<ICommandResult, 'isAuthorized' | 'isValid' | 'validationResults'>, fallback: string, text: CharactersText['journeyImport']) => {
    if (!outcome.isAuthorized) return text.unauthorized;
    if (!outcome.isValid) return outcome.validationResults.map(result => result.message).filter(Boolean).join(' ') || fallback;
    return fallback;
};

export const JourneyImport = ({ characterId, workspaceId, isDemo }: Props) => {
    const { journeyImport: text } = useTranslation(charactersText);
    const format = useMessageFormat();
    const drift = useAdapterDriftCheck();
    const [previewCommand, , clearPreviewCommand] = PreviewAutoBiographerJourney.use();
    const [importCommand, , clearImportCommand] = ImportAutoBiographerJourney.use();
    const [review, setReview] = useState<Review>();
    const [busy, setBusy] = useState(false);
    const [done, setDone] = useState(false);
    const [error, setError] = useState<string>();
    const inputId = useId();
    const mounted = useRef(false);

    useLayoutEffect(() => {
        mounted.current = true;
        return () => { mounted.current = false; };
    }, []);

    if (isDemo) return <Alert severity='info'>{text.demo}</Alert>;

    const onFile = async (event: ChangeEvent<HTMLInputElement>) => {
        const file = event.currentTarget.files?.[0];
        event.currentTarget.value = '';
        if (!file || busy) return;

        setReview(undefined);
        setDone(false);
        setError(undefined);
        drift.clear();
        if (file.size > 16 * 1024 * 1024) {
            setError(text.tooLarge);
            return;
        }

        let failure = text.unreadable;
        setBusy(true);
        try {
            const content = new TextDecoder('utf-8', { fatal: true }).decode(await file.arrayBuffer());
            if (await drift.refuses(workspaceId, 'autobiographer', [content])) return;
            if (!mounted.current) return;
            failure = text.previewFailed;
            previewCommand.workspaceId = Guid.parse(workspaceId);
            previewCommand.characterId = Guid.parse(characterId);
            previewCommand.content = content;
            const outcome = await previewCommand.execute();
            if (!outcome.isSuccess || !outcome.response) {
                setError(commandFailure(outcome, failure, text));
                return;
            }
            setReview({ fileName: file.name, content, preview: outcome.response });
        } catch {
            setError(failure);
        } finally {
            clearPreviewCommand();
            setBusy(false);
        }
    };

    const confirm = async () => {
        if (!review || busy) return;
        const failure = text.importFailed;
        setBusy(true);
        setError(undefined);
        try {
            importCommand.workspaceId = Guid.parse(workspaceId);
            importCommand.characterId = Guid.parse(characterId);
            importCommand.content = review.content;
            const outcome = await importCommand.execute();
            if (outcome.isSuccess) {
                setDone(true);
                setReview(undefined);
            } else {
                setError(commandFailure(outcome, failure, text));
            }
        } catch {
            setError(failure);
        } finally {
            clearImportCommand();
            setBusy(false);
        }
    };

    const preview = review?.preview;

    return (
        <Box sx={{ display: 'grid', gap: 1 }}>
            <ImportDriftNotices finding={drift.finding} workspaceId={workspaceId} />
            <Typography color='text.secondary'>
                {text.intro}
            </Typography>
            <Box sx={{ display: 'flex', alignItems: 'center', flexWrap: 'wrap', gap: 1 }}>
                <Typography component='label' htmlFor={inputId}>{text.choose}</Typography>
                <input id={inputId} type='file' accept='.lua' onChange={onFile} disabled={busy} />
            </Box>
            {busy && <Typography role='status'>{text.working}</Typography>}
            {done && <Alert severity='success'>{text.done}</Alert>}
            {error && <Alert severity='error'>{error}</Alert>}
            {review && preview && (
                <Box sx={{ display: 'grid', gap: 1 }}>
                    <Typography variant='subtitle1'>{format.fill(text.preview, { file: review.fileName, character: preview.characterName })}</Typography>
                    {!preview.sameSourceCharacter && <Alert severity='error'>{text.differentCharacter}</Alert>}
                    {preview.warnings.length > 0 && (
                        <Alert severity='warning'>
                            <Box component='ul' sx={{ m: 0, pl: 2 }}>{preview.warnings.map(warning => <li key={warning}>{warning}</li>)}</Box>
                        </Alert>
                    )}
                    <Box component='ul' aria-label={text.momentsInFile} sx={{ m: 0, pl: 2 }}>
                        {preview.kinds.map(item => (
                            <li key={item.kind}>{format.fill(text.kindLine, { kind: kindKeys[item.kind] ? text[kindKeys[item.kind]] : text.kindOther, total: item.total, new: item.new })}</li>
                        ))}
                    </Box>
                    {preview.earliestAt && preview.latestAt && (
                        <Typography variant='body2'>{format.fill(text.range, { from: format.instant(preview.earliestAt), to: format.instant(preview.latestAt) })}</Typography>
                    )}
                    {preview.skipped.length > 0 && (
                        <Typography variant='body2' color='text.secondary'>
                            {format.fill(text.skipped, { items: preview.skipped.map(item => format.fill(text.skippedItem, { label: item.label, count: item.count })).join(', ') })}
                        </Typography>
                    )}
                    <Box>
                        <Button variant='contained' disabled={busy || preview.newCount === 0 || !preview.sameSourceCharacter} onClick={confirm}>
                            {preview.newCount === 0 ? text.nothingNew : format.fill(text.importNew, { count: preview.newCount })}
                        </Button>
                    </Box>
                </Box>
            )}
        </Box>
    );
};
