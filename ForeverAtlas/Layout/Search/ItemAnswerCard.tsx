// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useEffect, useId, useRef } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Box, Button, Chip, Paper, Stack, Typography } from '@mui/material';
import { SectionCompleteness } from '../../Accounts/Import/SectionCompleteness';
import { formatRelative } from '../../Design/format';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { formatPrice } from '../../Market/marketFormat';
import { useSelectedMarket } from '../../Market/useSelectedMarket';
import { type ItemAnswer, type ItemAnswerCharacter, WhereIsItem } from '../../Workspaces/Search/Answer/Answer';
import { ItemCostBasisPanel } from '../../Inventory/Valuation/CostBasis/ItemCostBasisPanel';
import { layoutText } from '../layoutText';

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
        <Box>
            <Typography variant='body2' component='h5' sx={{ fontWeight: 600 }}>
                {address(character.name, character.realm)}{character.isSample && ` · ${sampleData}`}
            </Typography>
            {character.locations.map(row => (
                <Typography key={row.location} variant='body2'>
                    {format.fill(text.holding, {
                        location: text.location[row.location as keyof typeof text.location] ?? text.locationUnknown,
                        quantity: row.quantity,
                        age: age(row.observedAt),
                    })}
                    {row.completeness === SectionCompleteness.partial && ` · ${text.partial}`}
                    {row.isStale && ` · ${text.stale}`}
                </Typography>
            ))}
            {character.gearSets.length > 0 && (
                <Typography variant='body2'>
                    {format.fill(text.gearSets, { sets: character.gearSets.map(set => `${set.name} (${set.source})`).join(', ') })}
                </Typography>
            )}
        </Box>
    );
};

const CharacterSection = ({ characters }: { characters: ItemAnswerCharacter[] }) => {
    const { text } = useAnswerText();
    return (
        <Stack spacing={0.5}>
            <Typography variant='subtitle2' component='h4'>{text.characters}</Typography>
            <Typography variant='body2' color='text.secondary'>{text.holdingsNote}</Typography>
            {!characters.some(character => character.locations.length > 0) && <Typography variant='body2'>{text.noHoldings}</Typography>}
            {!characters.some(character => character.gearSets.length > 0) && <Typography variant='body2'>{text.noGearSets}</Typography>}
            {characters.map(character => <CharacterEvidence key={character.characterId.toString()} character={character} />)}
        </Stack>
    );
};

const TransitSection = ({ transit }: { transit: ItemAnswer['transit'] }) => {
    const { text, format, age, sampleData } = useAnswerText();
    return (
        <Box>
            <Typography variant='subtitle2' component='h4'>{text.transit}</Typography>
            {transit.length === 0
                ? <Typography variant='body2'>{text.noTransit}</Typography>
                : <Typography variant='body2' color='text.secondary'>{text.transitNote}</Typography>}
            {transit.map(row => (
                <Typography key={`${row.senderId}:${row.recordId}`} variant='body2'>
                    {format.fill(text.sent, {
                        sender: address(row.sender, row.senderRealm),
                        recipient: address(row.recipient, row.recipientRealm),
                        quantity: row.quantity,
                        age: age(row.sentAt),
                    })}
                    {row.isSample && ` · ${sampleData}`}
                </Typography>
            ))}
        </Box>
    );
};

const MarketSection = ({ answer }: { answer: ItemAnswer }) => {
    const { text, format, age } = useAnswerText();
    const { ask, marketKey, watchedMarkets } = answer;
    return (
        <Box>
            <Typography variant='subtitle2' component='h4'>{text.market}</Typography>
            <Typography variant='body2'>
                {watchedMarkets.length > 0 ? format.fill(text.watched, { markets: watchedMarkets.join(', ') }) : text.notWatched}
            </Typography>
            <Typography variant='body2'>
                {ask ? format.fill(ask.isFixture ? text.demoAsk : text.ask, {
                    price: formatPrice(ask.unitCopper, format.locale),
                    market: marketKey,
                    source: ask.source || text.sourceUnknown,
                    age: age(ask.observedAt),
                }) : marketKey ? format.fill(text.noAsk, { market: marketKey }) : text.noMarket}
            </Typography>
        </Box>
    );
};

const AnswerEvidence = ({ answer }: { answer: ItemAnswer }) => {
    const { text, format } = useAnswerText();
    return (
        <Stack spacing={1}>
            <CharacterSection characters={answer.characters} />
            <TransitSection transit={answer.transit} />
            <Box>
                <Typography variant='subtitle2' component='h4'>{text.protection}</Typography>
                <Typography variant='body2'>
                    {answer.reserve ? format.fill(text.reserved, { quantity: answer.reserve.quantity }) : text.noReserve}
                    {answer.reserve?.earmark && ` · ${answer.reserve.earmark}`}
                </Typography>
                <Typography variant='body2'>{answer.hasSellKeepRule ? text.kept : text.noKeepRule}</Typography>
            </Box>
            <MarketSection answer={answer} />
            <ItemCostBasisPanel workspaceId={answer.workspaceId} itemId={answer.itemId} marketKey={answer.marketKey} />
        </Stack>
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
    return <Typography variant='body2' role='status'>{status}</Typography>;
};

export const ItemAnswerCard = ({ id, workspaceId, itemId, itemName, isSample, opensInventory, onOpen, onCollapse }: ItemAnswerCardProps) => {
    const { text, format, sampleData } = useAnswerText();
    const headingId = useId();
    const heading = useRef<HTMLHeadingElement>(null);
    useEffect(() => { heading.current?.focus(); }, []);

    return (
        <Paper component='section' id={id} aria-labelledby={headingId} variant='outlined' sx={{ mt: 1, p: 1.5, overflowWrap: 'anywhere' }}>
            <Stack spacing={1}>
                <Stack direction='row' alignItems='center' flexWrap='wrap' gap={1}>
                    <Typography variant='subtitle1' component='h3' id={headingId} ref={heading} tabIndex={-1}>
                        {format.fill(text.title, { item: itemName })}
                    </Typography>
                    {isSample && <Chip size='small' label={sampleData} variant='outlined' />}
                </Stack>
                <AnswerResult workspaceId={workspaceId} itemId={itemId} />
                <Stack direction='row' flexWrap='wrap' gap={1}>
                    <Button size='small' onClick={onOpen}>{opensInventory ? text.openInventory : text.openMarket}</Button>
                    <Button size='small' onClick={onCollapse}>{text.collapse}</Button>
                </Stack>
            </Stack>
        </Paper>
    );
};
