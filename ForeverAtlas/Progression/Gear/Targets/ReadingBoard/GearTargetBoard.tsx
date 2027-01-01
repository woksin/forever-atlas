// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { Guid } from '@cratis/fundamentals';
import { useTranslation } from '@cratis/arc.react';
import { withViewModel, type IViewContext } from '@cratis/arc.react.mvvm';
import { Button } from '@cratis/components/Common';
import { Message, Tag } from '@cratis/components/Display';
import { LootHistoryLink } from '../../../../Accounts/Import/LootAddons/Reading/LootAddonPanel';
import { LootAddonHistoryForCharacter } from '../../../../Accounts/Import/LootAddons/Reading/Reading';
import { AtlasLink } from '../../../../Design/AtlasLink';
import { FoldedSection } from '../../../../Design/FoldedSection';
import { useScrollToAnchor } from '../../../../Design/useScrollToAnchor';
import type { SectionSign } from '../../../../Design/fold';
import { QueryState } from '../../../../Design/QueryState';
import { formatCopper, formatRelative } from '../../../../Design/format';
import { keepOrPassPath } from '../../../../Groups/KeepOrPass/keepOrPass';
import { ItemNames, useItemNames } from '../../../../Inventory/ItemCatalog/Listing/ItemLabel';
import { useMessageFormat } from '../../../../Localization/useMessageFormat';
import { ClearGearTarget } from '../Clearing/Clearing';
import { GearTargetDetails, GearTargetDetailsEditor } from '../Horizon/GearTargetDetails';
import { GearTargetRankControl } from '../Ranking/GearTargetRankControl';
import { GearTargetForm } from '../Setting/GearTargetForm';
import { gearTargetText } from '../gearTargetText';
import type { GearTargetAsk } from './GearTargetAsk';
import { GearTargetBoardViewModel } from './GearTargetBoardViewModel';
import { GearTargetRow, GearTargetsForCharacter } from './ReadingBoard';
import '../../Gear.css';

interface GearTargetBoardProps {
    workspaceId: Guid;
    characterId: Guid;
}

const GearTargetBoardView = ({ viewModel, props: { workspaceId, characterId } }: IViewContext<GearTargetBoardViewModel, GearTargetBoardProps>) => {
    useScrollToAnchor();
    const [choice, setChoice] = useState<boolean>();
    const [formSign, setFormSign] = useState<SectionSign>();
    const [entrySigns, setEntrySigns] = useState<Record<string, SectionSign>>({});
    const text = useTranslation(gearTargetText);
    const { fill, number } = useMessageFormat();
    const names = useItemNames(workspaceId);
    const [result] = GearTargetsForCharacter.use({ workspaceId, characterId });
    const [loot] = LootAddonHistoryForCharacter.use({ workspaceId, characterId });
    const awards = new Set(loot.data.find(row => row.workspaceId.toString() === workspaceId.toString() && row.id.toString() === characterId.toString())
        ?.entries.filter(entry => !entry.isSoftReserve).map(entry => entry.itemId));
    const [command] = ClearGearTarget.use();
    const targets = result.data.filter(row => row.workspaceId.toString() === workspaceId.toString() && row.characterId.toString() === characterId.toString());

    const { clearing } = viewModel;

    const signs = [formSign, ...targets.map(target => entrySigns[`${target.slot}:${target.itemId}`])];
    const sign = clearing.errors.length || signs.includes('problem') ? 'problem' : signs.includes('unsaved') ? 'unsaved' : undefined;

    return <FoldedSection title={`${text.title} (${number(targets.length)})`} titleId='gear-goals' level='h2'
        choice={choice} onChoose={setChoice} sign={sign}>
        <div className='gear-stack gear-stack--loose'>
            <p className='gear-text'>{text.personalList}</p>
            <p className='gear-text gear-muted'>{text.help}</p>
            <GearTargetForm workspaceId={workspaceId} characterId={characterId} names={names}
                startsOpen={result.isReady && result.isSuccess && targets.length === 0} onSignChange={setFormSign} />
            {!!clearing.errors.length && <Message severity='error' text={text.clearFailed} />}
            <QueryState isReady={result.isReady} isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess}
                isEmpty={targets.length === 0} emptyMessage={text.empty}>
                <div className='gear-stack gear-stack--tight'>
                    <p role='status' className='gear-text'>{fill(text.summary, {
                        missing: targets.filter(row => row.status === 'missing').length,
                        notRead: targets.filter(row => row.status === 'notRead').length,
                    })}</p>
                    <p className='gear-text gear-muted'>{text.coverage}</p>
                </div>
                <ul className='gear-plain-list'>
                    {targets.map(target => {
                        const slotTargets = targets.filter(row => row.slot === target.slot);
                        const key = `${target.slot}:${target.itemId}`;
                        return <GearTargetEntry key={key} target={target} names={names}
                            onSignChange={next => setEntrySigns(previous => previous[key] === next ? previous : { ...previous, [key]: next })}
                            slotTotal={slotTargets.length} rankedCount={slotTargets.filter(row => row.rank != null).length}
                            received={awards.has(target.itemId)}
                            onClear={() => { void viewModel.clear(command, workspaceId, characterId, target, text.clearFailed); }} busy={clearing.busy} />;
                    })}
                </ul>
            </QueryState>
        </div>
    </FoldedSection>;
};

export const GearTargetBoard = withViewModel(GearTargetBoardViewModel, GearTargetBoardView);

const GearTargetEntry = ({ target, names, onClear, busy, received, slotTotal, rankedCount, onSignChange }: {
    target: GearTargetRow; names: ItemNames; onClear: () => void; busy: boolean; received: boolean; slotTotal: number; rankedCount: number; onSignChange: (sign: SectionSign) => void;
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

    return <li className='gear-stack gear-stack--tight gear-section--ruled'>
        <div className='gear-row'>
            <h3 className='gear-heading'>{slot}: {item}</h3>
            {target.rank != null && <Tag value={fill(text.rankChip, { rank: target.rank, total: slotTotal })} severity='secondary' />}
            <GearTargetDetails target={target} />
            <Tag value={state} severity='secondary' />
            {received && <LootHistoryLink workspaceId={target.workspaceId} characterId={target.characterId} />}
            <AtlasLink to={keepOrPassPath({ itemId: target.itemId, rank: target.rank ?? undefined, wearingId: target.equippedItemId ?? undefined })}
                aria-label={fill(text.keepOrPassItem, { item })}>{text.keepOrPass}</AtlasLink>
            <Button size='small' disabled={busy} onClick={onClear} aria-label={fill(text.clearItem, { slot, item })}>{text.clear}</Button>
        </div>
        <p className='gear-text'>{equipment}</p>
        {target.holdings.map(holding => <p key={`${holding.characterId}:${holding.location}`} className='gear-text'>
            {fill(text.holding, { owner: holding.characterName, location: locations[holding.location], quantity: holding.quantity, age: age(holding.observedAt) })}
        </p>)}
        <GearTargetPrice ask={target.ask} />
        <GearTargetRankControl target={target} rankedCount={rankedCount} label={fill(text.rankChoice, { item, slot })} disabled={busy} />
        <GearTargetDetailsEditor target={target} disabled={busy} onSignChange={onSignChange} />
    </li>;
};

const GearTargetPrice = ({ ask }: { ask?: GearTargetAsk | null }) => {
    const text = useTranslation(gearTargetText);
    const { fill, locale } = useMessageFormat();
    if (!ask) return <p className='gear-text gear-muted'>{text.noAsk}</p>;

    const minimum = formatCopper(ask.minimumCopper, locale);
    const price = ask.medianCopper == null ? fill(text.askMinimum, { minimum }) :
        fill(text.askRange, { minimum, median: formatCopper(ask.medianCopper, locale) });
    const facts: Readonly<Record<string, string>> = text.facts;
    return <div className='gear-stack gear-stack--none'>
        <p className='gear-text'>{price}</p>
        <span className='gear-muted gear-caption'>{fill(text.askEvidence, {
            provider: ask.provider, fact: ask.isFixture ? text.facts.fixture : facts[ask.factType],
            age: formatRelative(ask.observedAt, undefined, locale),
        })}</span>
    </div>;
};
