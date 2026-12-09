// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { withViewModel, type IViewContext } from '@cratis/arc.react.mvvm';
import { Guid } from '@cratis/fundamentals';
import { Button } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { QueryState } from '../../../../Design/QueryState';
import { formatRelative } from '../../../../Design/format';
import { useMessageFormat } from '../../../../Localization/useMessageFormat';
import { DemoChip, Panel } from '../../../progressionShared';
import { SetGearTarget } from '../../Targets/Setting/Setting';
import { ItemSetCardViewModel } from './ItemSetCardViewModel';
import { ItemSetProgressInWorkspace } from './Listing';
import { itemSetText } from './itemSetText';
import '../../Gear.css';

type Character = ReturnType<typeof ItemSetProgressInWorkspace.use>[0]['data'][number];
type ItemSet = Character['sets'][number];

export const ItemSetProgressPanel = ({ workspaceId }: { workspaceId: Guid }) => {
    const text = useTranslation(itemSetText);
    const [query] = ItemSetProgressInWorkspace.use({ workspaceId });
    return <Panel title={text.title}>
        <p className='gear-text gear-muted'>{text.intro}</p>
        <QueryState {...query} hasData={query.hasData} isEmpty={!query.data.length} emptyMessage={text.empty}>
            {query.data.map(character => <section key={character.characterId.toString()} className='gear-stack gear-stack--loose'>
                <div className='gear-row'>
                    <h3 className='gear-heading'>{String(character.name)}</h3>
                    <DemoChip isDemo={character.isDemo} />
                </div>
                {character.sets.map(set => <ItemSetCard key={`${set.name}:${set.total}`} set={set} workspaceId={workspaceId} characterId={character.characterId} />)}
            </section>)}
        </QueryState>
    </Panel>;
};

type ItemSetCardProps = { set: ItemSet; workspaceId: Guid; characterId: Guid };

const ItemSetCardView = ({ viewModel, props: { set, workspaceId, characterId } }: IViewContext<ItemSetCardViewModel, ItemSetCardProps>) => {
    const text = useTranslation(itemSetText);
    const { fill, locale } = useMessageFormat();
    const [command] = SetGearTarget.use();
    const { adding } = viewModel;
    const targets = set.pieces.flatMap(piece => !piece.isTarget && piece.targetSlot != null ? [{ itemId: piece.itemId, slot: piece.targetSlot }] : []);
    const places = [text.equipped, text.bags, text.bank, text.mail];
    const age = (at?: Date | string | null) => at ? formatRelative(at, undefined, locale) : text.timeUnknown;

    return <section className='gear-stack gear-stack--tight gear-section--ruled'>
        <h4 className='gear-heading'>{fill(text.setHeading, { name: set.name, equipped: set.equipped, total: set.total })}</h4>
        <span className='gear-muted gear-caption'>{fill(text.age, { age: age(set.observedAt) })}</span>
        <ul className='gear-list gear-stack gear-stack--tight'>
            {set.pieces.map(piece => <li key={piece.itemId}>
                {piece.name}: {piece.locations.length === 0 ? text.unknown : piece.locations.map(location =>
                    fill(text.location, { place: places[Number(location.place)] ?? text.unknown, age: age(location.observedAt) })).join(' · ')}
                {piece.isTarget && ` · ${text.alreadyTarget}`}
            </li>)}
            {set.unknownMembers.map((member, index) => <li key={`${member}:${index}`}>
                {member}: {text.unidentified}
            </li>)}
        </ul>
        {set.bonuses.length > 0 && <>
            <h5 className='gear-heading'>{text.bonuses}</h5>
            <ul className='gear-list'>
                {set.bonuses.map((bonus, index) => <li key={index} className='gear-pre'>{bonus}</li>)}
            </ul>
        </>}
        <span className='gear-muted gear-caption'>{text.targetHelp}</span>
        <Button size='small' variant='outline' disabled={adding.busy || targets.length === 0}
            onClick={() => { void viewModel.makeTargets(command, workspaceId, characterId, targets, text.targetFailed); }}>{text.makeTarget}</Button>
        {adding.errors.length > 0 && <Message severity='error' text={text.targetFailed} />}
        {adding.succeeded && <p role='status' className='gear-text'>{text.targetAdded}</p>}
    </section>;
};

const ItemSetCard = withViewModel(ItemSetCardViewModel, ItemSetCardView);
