// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Guid } from '@cratis/fundamentals';
import { useTranslation } from '@cratis/arc.react';
import { Alert, Button, Card, CardContent, Chip, Stack, Typography } from '@mui/material';
import { LootHistoryLink } from '../../../../Accounts/Import/LootAddons/Reading/LootAddonPanel';
import { LootAddonHistoryForCharacter } from '../../../../Accounts/Import/LootAddons/Reading/Reading';
import { QueryState } from '../../../../Design/QueryState';
import { useCommandRunner } from '../../../../Design/useCommandRunner';
import { formatCopper, formatRelative } from '../../../../Design/format';
import { ItemNames, useItemNames } from '../../../../Inventory/ItemCatalog/Listing/ItemLabel';
import { useMessageFormat } from '../../../../Localization/useMessageFormat';
import { ClearGearTarget } from '../Clearing/Clearing';
import { GearTargetForm } from '../Setting/GearTargetForm';
import { gearTargetText } from '../gearTargetText';
import { GearTargetAsk, GearTargetRow, GearTargetsForCharacter } from './ReadingBoard';

interface GearTargetBoardProps {
    workspaceId: Guid;
    characterId: Guid;
}

export const GearTargetBoard = ({ workspaceId, characterId }: GearTargetBoardProps) => {
    const text = useTranslation(gearTargetText);
    const { fill } = useMessageFormat();
    const names = useItemNames(workspaceId);
    const [result] = GearTargetsForCharacter.use({ workspaceId, characterId });
    const [loot] = LootAddonHistoryForCharacter.use({ workspaceId, characterId });
    const awards = new Set(loot.data.find(row => row.workspaceId.toString() === workspaceId.toString() && row.id.toString() === characterId.toString())
        ?.entries.filter(entry => !entry.isSoftReserve).map(entry => entry.itemId));
    const [command] = ClearGearTarget.use();
    const runner = useCommandRunner(text.clearFailed);
    const targets = result.data.filter(row => row.workspaceId.toString() === workspaceId.toString() && row.characterId.toString() === characterId.toString());

    const clear = (target: GearTargetRow) => runner.run(() => {
        command.workspaceId = workspaceId;
        command.characterId = characterId;
        command.slot = target.slot;
        command.itemId = target.itemId;
        return command.execute();
    });

    return <Card>
        <CardContent sx={{ display: 'flex', flexDirection: 'column', gap: 2 }}>
            <Typography variant='h6' component='h2'>{text.title}</Typography>
            <Typography color='text.secondary'>{text.help}</Typography>
            <GearTargetForm workspaceId={workspaceId} characterId={characterId} names={names} />
            {!!runner.errors.length && <Alert severity='error'>{text.clearFailed}</Alert>}
            <QueryState isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess}
                isEmpty={targets.length === 0} emptyMessage={text.empty}>
                <Stack spacing={0.5}>
                    <Typography role='status'>{fill(text.summary, {
                        missing: targets.filter(row => row.status === 'missing').length,
                        notRead: targets.filter(row => row.status === 'notRead').length,
                    })}</Typography>
                    <Typography variant='body2' color='text.secondary'>{text.coverage}</Typography>
                </Stack>
                <Stack component='ul' spacing={1.5} sx={{ listStyle: 'none', p: 0, m: 0 }}>
                    {targets.map(target => <GearTargetEntry key={`${target.slot}:${target.itemId}`} target={target} names={names}
                        received={awards.has(target.itemId)}
                        onClear={() => { void clear(target); }} busy={runner.busy} />)}
                </Stack>
            </QueryState>
        </CardContent>
    </Card>;
};

const GearTargetEntry = ({ target, names, onClear, busy, received }: {
    target: GearTargetRow; names: ItemNames; onClear: () => void; busy: boolean; received: boolean;
}) => {
    const text = useTranslation(gearTargetText);
    const { fill, locale } = useMessageFormat();
    const name = (id: number) => names.get(id)?.name ?? fill(text.itemId, { id });
    const age = (date?: Date | string | null) => formatRelative(date ?? undefined, undefined, locale);
    const slots: Readonly<Record<number, string>> = text.slots;
    const slot = slots[target.slot];
    const item = name(target.itemId);
    const state = target.status === 'observed' ? text.observed : target.status === 'missing' ? text.missing : text.notRead;
    const equipment = target.equippedItemId != null ? fill(text.equipped, { item: name(target.equippedItemId), age: age(target.equipmentObservedAt) })
        : target.slotRead ? fill(text.slotEmpty, { age: age(target.equipmentObservedAt) }) : text.slotNotRead;
    const locations: Readonly<Record<string, string>> = text.locations;

    return <Stack component='li' spacing={0.5} sx={{ borderTop: 1, borderColor: 'divider', pt: 1 }}>
        <Stack direction='row' spacing={1} useFlexGap sx={{ alignItems: 'center', flexWrap: 'wrap' }}>
            <Typography variant='subtitle2' component='h3'>{slot}: {item}</Typography>
            <Chip size='small' label={state} variant='outlined' />
            {received && <LootHistoryLink workspaceId={target.workspaceId} characterId={target.characterId} />}
            <Button size='small' disabled={busy} onClick={onClear} aria-label={fill(text.clearItem, { slot, item })}>{text.clear}</Button>
        </Stack>
        <Typography variant='body2'>{equipment}</Typography>
        {target.holdings.map(holding => <Typography key={`${holding.characterId}:${holding.location}`} variant='body2'>
            {fill(text.holding, { owner: holding.characterName, location: locations[holding.location], quantity: holding.quantity, age: age(holding.observedAt) })}
        </Typography>)}
        <GearTargetPrice ask={target.ask} />
    </Stack>;
};

const GearTargetPrice = ({ ask }: { ask?: GearTargetAsk | null }) => {
    const text = useTranslation(gearTargetText);
    const { fill, locale } = useMessageFormat();
    if (!ask) return <Typography variant='body2' color='text.secondary'>{text.noAsk}</Typography>;

    const minimum = formatCopper(ask.minimumCopper, locale);
    const price = ask.medianCopper == null ? fill(text.askMinimum, { minimum }) :
        fill(text.askRange, { minimum, median: formatCopper(ask.medianCopper, locale) });
    const facts: Readonly<Record<string, string>> = text.facts;
    return <Stack>
        <Typography variant='body2'>{price}</Typography>
        <Typography variant='caption' color='text.secondary'>{fill(text.askEvidence, {
            provider: ask.provider, fact: ask.isFixture ? text.facts.fixture : facts[ask.factType],
            age: formatRelative(ask.observedAt, undefined, locale),
        })}</Typography>
    </Stack>;
};
