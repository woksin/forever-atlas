// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { type ChangeEvent, useId, useLayoutEffect, useRef, useState } from 'react';
import { Alert, Box, Button, Typography } from '@mui/material';
import { type ICommandResult } from '@cratis/arc/commands';
import { Guid } from '@cratis/fundamentals';
import { formatInstant } from '../../../Farming/money';
import { ImportAutoBiographerJourney } from '../Importing/Importing';
import { PreviewAutoBiographerJourney, type AutoBiographerJourneyPreview } from '../Previewing/Previewing';
import { JourneyMomentKind } from '../JourneyMoment';

type Review = { fileName: string; content: string; preview: AutoBiographerJourneyPreview };

type Props = { characterId: string; workspaceId: string; isDemo: boolean };

const kindLabels: Record<number, string> = {
    [JourneyMomentKind.levelReached]: 'Level-ups',
    [JourneyMomentKind.died]: 'Deaths',
    [JourneyMomentKind.zoneFirstVisited]: 'Zone first visits',
    [JourneyMomentKind.subZoneFirstVisited]: 'Subzone first visits',
    [JourneyMomentKind.questTurnedIn]: 'Quest turn-ins',
    [JourneyMomentKind.bossKilled]: 'Boss kills',
};

const commandFailure = (outcome: Pick<ICommandResult, 'isAuthorized' | 'isValid' | 'validationResults'>, fallback: string) => {
    if (!outcome.isAuthorized) return 'You are not authorized to import a journey in this workspace.';
    if (!outcome.isValid) return outcome.validationResults.map(result => result.message).filter(Boolean).join(' ') || fallback;
    return fallback;
};

export const JourneyImport = ({ characterId, workspaceId, isDemo }: Props) => {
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

    if (isDemo) return <Alert severity='info'>A journey cannot be imported into a demo character.</Alert>;

    const onFile = async (event: ChangeEvent<HTMLInputElement>) => {
        const file = event.currentTarget.files?.[0];
        event.currentTarget.value = '';
        if (!file || busy) return;

        setReview(undefined);
        setDone(false);
        setError(undefined);
        if (file.size > 16 * 1024 * 1024) {
            setError('Choose an AutoBiographer file no larger than 16 MiB.');
            return;
        }

        let failure = 'The file could not be read as UTF-8 Lua.';
        setBusy(true);
        try {
            const content = new TextDecoder('utf-8', { fatal: true }).decode(await file.arrayBuffer());
            if (!mounted.current) return;
            failure = 'The journey preview could not be loaded.';
            previewCommand.workspaceId = Guid.parse(workspaceId);
            previewCommand.characterId = Guid.parse(characterId);
            previewCommand.content = content;
            const outcome = await previewCommand.execute();
            if (!outcome.isSuccess || !outcome.response) {
                setError(commandFailure(outcome, failure));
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
        const failure = 'The journey could not be imported. Choose the file again for an updated preview before retrying.';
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
                setError(commandFailure(outcome, failure));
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
            <Typography color='text.secondary'>
                Choose this character&rsquo;s own AutoBiographer.lua (WTF/Account/&lt;account&gt;/&lt;realm&gt;/&lt;character&gt;/SavedVariables).
                The file does not name the character, so it is added to this one. Previewing does not import anything. Other players&rsquo; names are never kept.
            </Typography>
            <Box sx={{ display: 'flex', alignItems: 'center', flexWrap: 'wrap', gap: 1 }}>
                <Typography component='label' htmlFor={inputId}>Choose AutoBiographer.lua</Typography>
                <input id={inputId} type='file' accept='.lua' onChange={onFile} disabled={busy} />
            </Box>
            {busy && <Typography role='status'>Working…</Typography>}
            {done && <Alert severity='success'>Journey imported. Importing the same file again adds nothing.</Alert>}
            {error && <Alert severity='error'>{error}</Alert>}
            {review && preview && (
                <Box sx={{ display: 'grid', gap: 1 }}>
                    <Typography variant='subtitle1'>Preview: {review.fileName} for {preview.characterName}</Typography>
                    {!preview.sameSourceCharacter && <Alert severity='error'>This file came from a different AutoBiographer character than the one already imported here.</Alert>}
                    {preview.warnings.length > 0 && (
                        <Alert severity='warning'>
                            <Box component='ul' sx={{ m: 0, pl: 2 }}>{preview.warnings.map(warning => <li key={warning}>{warning}</li>)}</Box>
                        </Alert>
                    )}
                    <Box component='ul' aria-label='Moments in this file' sx={{ m: 0, pl: 2 }}>
                        {preview.kinds.map(item => (
                            <li key={item.kind}>{kindLabels[item.kind] ?? 'Other'}: {item.total} ({item.new} new)</li>
                        ))}
                    </Box>
                    {preview.earliestAt && preview.latestAt && (
                        <Typography variant='body2'>From {formatInstant(preview.earliestAt)} to {formatInstant(preview.latestAt)}.</Typography>
                    )}
                    {preview.skipped.length > 0 && (
                        <Typography variant='body2' color='text.secondary'>
                            Skipped: {preview.skipped.map(item => `${item.label} (${item.count})`).join(', ')}.
                        </Typography>
                    )}
                    <Box>
                        <Button variant='contained' disabled={busy || preview.newCount === 0 || !preview.sameSourceCharacter} onClick={confirm}>
                            {preview.newCount === 0 ? 'Nothing new to import' : `Import ${preview.newCount} new moments`}
                        </Button>
                    </Box>
                </Box>
            )}
        </Box>
    );
};
