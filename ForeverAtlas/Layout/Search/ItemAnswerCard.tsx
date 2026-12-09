// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useEffect, useId, useRef } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Button, Surface } from '@cratis/components/Common';
import { Chip } from '@cratis/components/Display';
import { SectionCompleteness } from '../../Accounts/Import/SectionCompleteness';
import { formatRelative } from '../../Design/format';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { formatPrice } from '../../Market/marketFormat';
import { useSelectedMarket } from '../../Market/useSelectedMarket';
import { type ItemAnswer, type ItemAnswerCharacter, WhereIsItem } from '../../Workspaces/Search/Answer/Answer';
import { ItemCostBasisPanel } from '../../Inventory/Valuation/CostBasis/ItemCostBasisPanel';
import { layoutText } from '../layoutText';
import './Search.css';

interface ItemAnswerCardProps {
    id: string;
    workspaceId: Guid;
    itemId: number;
    itemName: string;
    isSample?: boolean;
    opensInventory: boolean;
    onOpen: () => void;
    onCollapse: () => void;
}

const address = (name: string, realm?: string | null) => realm ? `${name}-${realm}` : name;

const useAnswerText = () => {
    const { search } = useTranslation(layoutText);
    const format = useMessageFormat();
    const text = search.itemAnswer;
    const age = (observedAt?: Date | string | null) => {
        const now = new Date();
        return observedAt && new Date(observedAt).getTime() <= now.getTime()
            ? formatRelative(observedAt, now, format.locale) : text.ageUnknown;
    };
    return { text, format, age, sampleData: search.sampleData };
};

const CharacterEvidence = ({ character }: { character: ItemAnswerCharacter }) => {
    const { text, format, age, sampleData } = useAnswerText();
    return (
        <div>
            <h5 className='palette-text palette-text--strong'>
                {address(character.name, character.realm)}{character.isSample && ` · ${sampleData}`}
            </h5>
            {character.locations.map(row => (
                <p key={row.location} className='palette-text'>
                    {format.fill(text.holding, {
                        location: text.location[row.location as keyof typeof text.location] ?? text.locationUnknown,
                        quantity: row.quantity,
                        age: age(row.observedAt),
                    })}
                    {row.completeness === SectionCompleteness.partial && ` · ${text.partial}`}
                    {row.isStale && ` · ${text.stale}`}
                </p>
            ))}
            {character.gearSets.length > 0 && (
                <p className='palette-text'>
                    {format.fill(text.gearSets, { sets: character.gearSets.map(set => `${set.name} (${set.source})`).join(', ') })}
                </p>
            )}
        </div>
    );
};

const CharacterSection = ({ characters }: { characters: ItemAnswerCharacter[] }) => {
    const { text } = useAnswerText();
    return (
        <div className='palette-stack palette-stack--tight'>
            <h4 className='palette-text palette-text--strong'>{text.characters}</h4>
            <p className='palette-text palette-text--secondary'>{text.holdingsNote}</p>
            {!characters.some(character => character.locations.length > 0) && <p className='palette-text'>{text.noHoldings}</p>}
            {!characters.some(character => character.gearSets.length > 0) && <p className='palette-text'>{text.noGearSets}</p>}
            {characters.map(character => <CharacterEvidence key={character.characterId.toString()} character={character} />)}
        </div>
    );
};

const TransitSection = ({ transit }: { transit: ItemAnswer['transit'] }) => {
    const { text, format, age, sampleData } = useAnswerText();
    return (
        <div>
            <h4 className='palette-text palette-text--strong'>{text.transit}</h4>
            {transit.length === 0
                ? <p className='palette-text'>{text.noTransit}</p>
                : <p className='palette-text palette-text--secondary'>{text.transitNote}</p>}
            {transit.map(row => (
                <p key={`${row.senderId}:${row.recordId}`} className='palette-text'>
                    {format.fill(text.sent, {
                        sender: address(row.sender, row.senderRealm),
                        recipient: address(row.recipient, row.recipientRealm),
                        quantity: row.quantity,
                        age: age(row.sentAt),
                    })}
                    {row.isSample && ` · ${sampleData}`}
                </p>
            ))}
        </div>
    );
};

const MarketSection = ({ answer }: { answer: ItemAnswer }) => {
    const { text, format, age } = useAnswerText();
    const { ask, marketKey, watchedMarkets } = answer;
    return (
        <div>
            <h4 className='palette-text palette-text--strong'>{text.market}</h4>
            <p className='palette-text'>
                {watchedMarkets.length > 0 ? format.fill(text.watched, { markets: watchedMarkets.join(', ') }) : text.notWatched}
            </p>
            <p className='palette-text'>
                {ask ? format.fill(ask.isFixture ? text.demoAsk : text.ask, {
                    price: formatPrice(ask.unitCopper, format.locale),
                    market: marketKey,
                    source: ask.source || text.sourceUnknown,
                    age: age(ask.observedAt),
                }) : marketKey ? format.fill(text.noAsk, { market: marketKey }) : text.noMarket}
            </p>
        </div>
    );
};

const AnswerEvidence = ({ answer }: { answer: ItemAnswer }) => {
    const { text, format } = useAnswerText();
    return (
        <div className='palette-stack'>
            <CharacterSection characters={answer.characters} />
            <TransitSection transit={answer.transit} />
            <div>
                <h4 className='palette-text palette-text--strong'>{text.protection}</h4>
                <p className='palette-text'>
                    {answer.reserve ? format.fill(text.reserved, { quantity: answer.reserve.quantity }) : text.noReserve}
                    {answer.reserve?.earmark && ` · ${answer.reserve.earmark}`}
                </p>
                <p className='palette-text'>{answer.hasSellKeepRule ? text.kept : text.noKeepRule}</p>
            </div>
            <MarketSection answer={answer} />
            <ItemCostBasisPanel workspaceId={answer.workspaceId} itemId={answer.itemId} marketKey={answer.marketKey} />
        </div>
    );
};

type AnswerIdentity = Pick<ItemAnswer, 'workspaceId' | 'itemId' | 'marketKey'>;

const isMatchingAnswer = (answer: ItemAnswer | undefined, expected: AnswerIdentity): answer is ItemAnswer =>
    answer?.workspaceId?.toString() === expected.workspaceId.toString() &&
    answer.itemId === expected.itemId && answer.marketKey === expected.marketKey;

const AnswerResult = ({ workspaceId, itemId }: Pick<ItemAnswerCardProps, 'workspaceId' | 'itemId'>) => {
    const { text } = useAnswerText();
    const { selected: market, isLoading } = useSelectedMarket();
    const expected = { workspaceId, itemId, marketKey: market?.key ?? '' };
    const [result] = WhereIsItem.when(!isLoading).use(expected);

    let status: string;
    if (isLoading || result.isPerforming) status = text.loading;
    else if (!result.isAuthorized) status = text.unauthorized;
    else if (!result.isSuccess) status = text.failed;
    else if (isMatchingAnswer(result.data, expected)) return <AnswerEvidence answer={result.data} />;
    else status = text.unavailable;
    return <p className='palette-text' role='status'>{status}</p>;
};

export const ItemAnswerCard = ({ id, workspaceId, itemId, itemName, isSample, opensInventory, onOpen, onCollapse }: ItemAnswerCardProps) => {
    const { text, format, sampleData } = useAnswerText();
    const headingId = useId();
    const heading = useRef<HTMLHeadingElement>(null);
    useEffect(() => { heading.current?.focus(); }, []);

    return (
        <Surface as='section' id={id} aria-labelledby={headingId} className='palette-answer'>
            <div className='palette-stack'>
                <div className='palette-row'>
                    <h3 className='palette-answer__title' id={headingId} ref={heading} tabIndex={-1}>
                        {format.fill(text.title, { item: itemName })}
                    </h3>
                    {isSample && <span className='palette-chip'><Chip label={sampleData} /></span>}
                </div>
                <AnswerResult workspaceId={workspaceId} itemId={itemId} />
                <div className='palette-row'>
                    <Button size='small' variant='ghost' onClick={onOpen} label={opensInventory ? text.openInventory : text.openMarket} />
                    <Button size='small' variant='ghost' onClick={onCollapse} label={text.collapse} />
                </div>
            </div>
        </Surface>
    );
};
