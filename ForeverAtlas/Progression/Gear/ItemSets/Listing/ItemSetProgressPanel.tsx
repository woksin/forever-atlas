// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Alert, Button, Stack, Typography } from '@mui/material';
import { QueryState } from '../../../../Design/QueryState';
import { formatRelative } from '../../../../Design/format';
import { useCommandRunner } from '../../../../Design/useCommandRunner';
import { useMessageFormat } from '../../../../Localization/useMessageFormat';
import { DemoChip, Panel } from '../../../progressionShared';
import { SetGearTarget } from '../../Targets/Setting/Setting';
import { ItemSetProgressInWorkspace } from './Listing';
import { itemSetText } from './itemSetText';

type Character = ReturnType<typeof ItemSetProgressInWorkspace.use>[0]['data'][number];
type ItemSet = Character['sets'][number];

export const ItemSetProgressPanel = ({ workspaceId }: { workspaceId: Guid }) => {
    const text = useTranslation(itemSetText);
    const [query] = ItemSetProgressInWorkspace.use({ workspaceId });
    return <Panel title={text.title}>
        <Typography color='text.secondary'>{text.intro}</Typography>
        <QueryState {...query} isEmpty={!query.data.length} emptyMessage={text.empty}>
            {query.data.map(character => <Stack key={character.characterId.toString()} component='section' spacing={1.5}>
                <Stack direction='row' spacing={1} sx={{ alignItems: 'center' }}>
                    <Typography variant='subtitle1' component='h3'>{String(character.name)}</Typography>
                    <DemoChip isDemo={character.isDemo} />
                </Stack>
                {character.sets.map(set => <ItemSetCard key={`${set.name}:${set.total}`} set={set} workspaceId={workspaceId} characterId={character.characterId} />)}
            </Stack>)}
        </QueryState>
    </Panel>;
};

const ItemSetCard = ({ set, workspaceId, characterId }: { set: ItemSet; workspaceId: Guid; characterId: Guid }) => {
    const text = useTranslation(itemSetText);
    const { fill, locale } = useMessageFormat();
    const [command] = SetGearTarget.use();
    const runner = useCommandRunner(text.targetFailed);
    const targets = set.pieces.flatMap(piece => !piece.isTarget && piece.targetSlot != null ? [{ itemId: piece.itemId, slot: piece.targetSlot }] : []);
    const places = [text.equipped, text.bags, text.bank, text.mail];
    const age = (at?: Date | string | null) => at ? formatRelative(at, undefined, locale) : text.timeUnknown;

    const makeTarget = () => runner.run(async () => {
        for (const target of targets) {
            command.workspaceId = workspaceId;
            command.characterId = characterId;
            command.slot = target.slot;
            command.itemId = target.itemId;
            const outcome = await command.execute();
            if (!outcome.isSuccess) return outcome;
        }
        return { isSuccess: true };
    });

    return <Stack component='section' spacing={0.5} sx={{ borderTop: 1, borderColor: 'divider', pt: 1 }}>
        <Typography variant='subtitle2' component='h4'>{fill(text.setHeading, { name: set.name, equipped: set.equipped, total: set.total })}</Typography>
        <Typography variant='caption' color='text.secondary'>{fill(text.age, { age: age(set.observedAt) })}</Typography>
        <Stack component='ul' spacing={0.5} sx={{ m: 0, pl: 3 }}>
            {set.pieces.map(piece => <Typography component='li' variant='body2' key={piece.itemId}>
                {piece.name}: {piece.locations.length === 0 ? text.unknown : piece.locations.map(location =>
                    fill(text.location, { place: places[Number(location.place)] ?? text.unknown, age: age(location.observedAt) })).join(' · ')}
                {piece.isTarget && ` · ${text.alreadyTarget}`}
            </Typography>)}
            {set.unknownMembers.map((member, index) => <Typography component='li' variant='body2' key={`${member}:${index}`}>
                {member}: {text.unidentified}
            </Typography>)}
        </Stack>
        {set.bonuses.length > 0 && <>
            <Typography variant='body2' component='h5'>{text.bonuses}</Typography>
            <Stack component='ul' sx={{ m: 0, pl: 3 }}>
                {set.bonuses.map((bonus, index) => <Typography component='li' variant='body2' key={index} sx={{ whiteSpace: 'pre-wrap' }}>{bonus}</Typography>)}
            </Stack>
        </>}
        <Typography variant='caption' color='text.secondary'>{text.targetHelp}</Typography>
        <Button size='small' variant='outlined' sx={{ alignSelf: 'start' }} disabled={runner.busy || targets.length === 0}
            onClick={() => { void makeTarget(); }}>{text.makeTarget}</Button>
        {runner.errors.length > 0 && <Alert severity='error'>{text.targetFailed}</Alert>}
        {runner.succeeded && <Typography role='status' variant='body2'>{text.targetAdded}</Typography>}
    </Stack>;
};
