// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useSearchParams } from 'react-router-dom';
import { useMemo, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Button } from '@cratis/components/Common';
import { Guid } from '@cratis/fundamentals';
import { AtlasLink } from '../../Design/AtlasLink';
import { TargetsDownload } from '../../Addon/Targets/TargetsDownload';
import { Panel } from '../../Design/Planning';
import { QueryState } from '../../Design/QueryState';
import type { CharacterNames } from '../../Farming/useCharacterNames';
import { ShoppingListExport } from '../../Workshop/Production/Plan/ShoppingListExport';
import type { ShoppingExportLine } from '../../Workshop/Production/Plan/ShoppingExportLine';
import { type ItemNames, itemName } from '../ItemCatalog/Listing/ItemLabel';
import { useBulkSelection } from '../../Design/BulkEdit/bulkEdit';
import { RestockBulkEdit } from './RestockBulkEdit';
import { RestockProfileEditor, type RestockItemOption } from './Profile/RestockProfileEditor';
import { ConsumableGroupsPanel } from './Substitutions/ConsumableGroupsPanel';
import { confirmedReplacement, type ReplacementChoices } from './Substitutions/SubstitutionNeeds';
import { substitutionsText } from './Substitutions/substitutionsText';
import { RestockTemplatesPanel } from './Templates/RestockTemplatesPanel';
import { RestockInWorkspace } from './Shortfall/Shortfall';
import { inventoryText } from '../inventoryText';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { CharacterShortfall, type RestockCharacter } from './CharacterShortfall';
import '../inventory.css';

/** One row per item across the shown characters. Only known shortfalls enter the list. */
const shoppingLines = (characters: readonly RestockCharacter[], names: ItemNames, choices: CharacterChoices): ShoppingExportLine[] => {
    const lines = new Map<number, ShoppingExportLine>();
    const add = (itemId: number, quantity: number, name?: string) => {
        const current = lines.get(itemId);
        lines.set(itemId, current ? { ...current, quantity: current.quantity + quantity }
            : { itemId, name: itemName(itemId, names, name), quantity, source: 'restock' });
    };
    for (const character of characters) {
        const grouped = new Set(character.substitutions?.flatMap(need => need.group.itemIds));
        for (const line of character.lines) {
            if (line.shortfall && line.shortfall > 0 && !grouped.has(line.itemId)) add(line.itemId, line.shortfall, line.itemName);
        }
        for (const need of character.substitutions ?? []) {
            const confirmed = confirmedReplacement(need, choices[character.characterId.toString()] ?? {});
            if (confirmed) add(confirmed.itemId, confirmed.quantity);
        }
    }
    return [...lines.values()].sort((a, b) => a.itemId - b.itemId);
};

type CharacterChoices = Readonly<Record<string, ReplacementChoices>>;

export interface RestockSectionProps {
    workspaceId: Guid;
    names: ItemNames;
    /** Items already observed in the workspace inventory, offered next to the observed item catalog. */
    observedItems: readonly RestockItemOption[];
    characters: CharacterNames;
    /** The page's character filter, when one is active. */
    characterId?: string;
    sectionChoices: Readonly<Record<string, boolean>>;
    onChooseSection: (section: string, open: boolean) => void;
}

/**
 * Restock targets per character against the last bag and bank observation (ADR 0125).
 * Atlas ships no item list: targets are picked from observed items or resolved from a catalog match.
 */
export const RestockSection = (props: RestockSectionProps) => <WorkspaceRestock key={props.workspaceId.toString()} {...props} />;

const WorkspaceRestock = ({ workspaceId, names, observedItems, characters, characterId, sectionChoices, onChooseSection }: RestockSectionProps) => {
    const { restock: text } = useTranslation(inventoryText);
    const format = useMessageFormat();
    const substitutions = useTranslation(substitutionsText);
    const [result] = RestockInWorkspace.use({ workspaceId });
    const [params] = useSearchParams();
    const [showShopping, setShowShopping] = useState(false);
    const selection = useBulkSelection();
    const [choices, setChoices] = useState<CharacterChoices>({});
    const choose = (character: Guid, key: string, item?: number) => setChoices(previous => {
        const id = character.toString();
        const next = { ...previous[id] };
        if (item === undefined) delete next[key];
        else next[key] = item;
        return { ...previous, [id]: next };
    });
    const all = useMemo(() => result.data[0]?.characters ?? [], [result.data]);
    const shown = useMemo(() => all.filter(character => !characterId || character.characterId.toString() === characterId), [all, characterId]);
    const lines = useMemo(() => shoppingLines(shown, names, choices), [shown, names, choices]);
    const pending = shown.some(character => (character.substitutions ?? []).some(need => need.shortfall != null && need.shortfall > 0 &&
        !confirmedReplacement(need, choices[character.characterId.toString()] ?? {})));
    const unknown = shown.reduce((sum, character) => sum + character.unknownCount, 0);
    const options = useMemo(() => {
        const merged = new Map<number, RestockItemOption>();
        for (const item of observedItems) merged.set(item.itemId, item);
        for (const [itemId, entry] of names) merged.set(itemId, { itemId, name: entry.name });
        return [...merged.values()].sort((a, b) => a.itemId - b.itemId);
    }, [observedItems, names]);

    return (
        <div className='inventory-stack inventory-stack--page'>
            <QueryState isReady={result.isReady} isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess}>
                <p className='inventory-body inventory-secondary'>
                    {text.intro}
                </p>
                <p className='inventory-body inventory-secondary'>{text.consumptionHint}</p>
                <RestockBulkEdit workspaceId={workspaceId} profiles={all} visibleProfiles={shown} names={names} characters={characters} selection={selection} />
                {shown.length === 0
                    ? <p className='inventory-body inventory-secondary'>{all.length === 0 ? text.noneYet : text.noneForCharacter}</p>
                    : shown.map(character => <CharacterShortfall key={character.characterId.toString()} workspaceId={workspaceId} character={character}
                        sectionChoices={sectionChoices} onChooseSection={onChooseSection}
                        linkedItemId={params.get('character') === character.characterId.toString() ? params.get('itemId') : null}
                        names={names} selection={selection} choices={choices[character.characterId.toString()] ?? {}}
                        onChoice={(key, item) => choose(character.characterId, key, item)} />)}
                {shown.length > 0 && (
                    <Panel title={text.shoppingTitle} aside={<Button size='small' variant='outline' disabled={lines.length === 0} onClick={() => setShowShopping(value => !value)}>{showShopping ? text.hideShopping : text.addShopping}</Button>}>
                        <p className='inventory-body inventory-secondary'>
                            {lines.length === 0 ? (pending ? null : text.noShortfall) : format.fill(lines.length === 1 ? text.shortfallItemsOne : text.shortfallItemsOther, { count: lines.length })}
                            {pending && ` ${substitutions.notIncluded}`}
                            {unknown > 0 ? format.fill(unknown === 1 ? text.leftOutOne : text.leftOutOther, { count: unknown }) : ''}
                            {' '}{format.parts(text.sendHint, { workshop: <AtlasLink to={`/workshop?workspace=${workspaceId}`}>{text.workshop}</AtlasLink> })}
                        </p>
                        {showShopping && lines.length > 0 && (
                            <ShoppingListExport lines={lines} workspaceId={workspaceId} fileTag='restock'
                                caption={text.caption} />
                        )}
                    </Panel>
                )}
            </QueryState>
            <RestockProfileEditor workspaceId={workspaceId} characters={characters} options={options} names={names} initialCharacterId={characterId}
                choice={sectionChoices.profile} onChoose={open => onChooseSection('profile', open)} />
            <RestockTemplatesPanel workspaceId={workspaceId} characters={characters} choice={sectionChoices.templates} onChoose={open => onChooseSection('templates', open)} />
            <ConsumableGroupsPanel workspaceId={workspaceId} names={names} choice={sectionChoices.groups} onChoose={open => onChooseSection('groups', open)} />
            <TargetsDownload workspaceId={workspaceId} initialCharacterId={characterId} fold={{ choice: sectionChoices.export, onChoose: open => onChooseSection('export', open) }} />
        </div>
    );
};
