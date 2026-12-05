// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { KeyboardEvent, useEffect, useId, useRef, useState } from 'react';
import { Box, Chip, DialogContent, List, ListItemButton, ListItemText, TextField, Typography } from '@mui/material';
import { useNavigate, useSearchParams } from 'react-router-dom';
import { useTranslation } from '@cratis/arc.react';
import { CharactersInWorkspace } from '../../Characters/Roster/Directory/Directory';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { digestText } from '../../Today/SinceLastVisit/digestText';
import { useVisitDigest } from '../../Today/SinceLastVisit/visitContext';
import { SearchWorkspace } from '../../Workspaces/Search/Finding/Finding';
import { useSelectedWorkspace } from '../../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { layoutText } from '../layoutText';
import { useNavigation } from '../navigation';
import { ItemAnswerCard } from './ItemAnswerCard';

type SearchText = ReturnType<typeof layoutText.forLocale>['search'];
type Category = keyof SearchText['category'];

interface PaletteResult {
    key: string;
    category: Category;
    path: string;
    params?: Record<string, string>;
    label: string;
    detail: string;
    isSample?: boolean;
    itemId?: number;
}

interface PaletteGroup {
    category: Category;
    results: PaletteResult[];
    total: number;
}

/** Mirrors the bounds of the `SearchWorkspace` query; the server enforces them. */
const minimumTermLength = 2;
const maximumTermLength = 64;
const debounceMilliseconds = 250;

interface Hit {
    context?: string | null;
    itemId?: number | null;
    quantity?: number | null;
}

type Fill = (template: string, values: Record<string, string | number>) => string;
type Described = Pick<PaletteResult, 'path' | 'params' | 'detail'>;
type Describe = (hit: Hit, who: string | undefined, text: SearchText['detail'], fill: Fill) => Described;

const join = (...parts: (string | undefined | null | false)[]) => parts.filter(Boolean).join(' · ');

const marketItemPath = (hit: Hit) => `/market/items/${hit.itemId}`;

const describeItem: Describe = (hit, who, text, fill) => who
    ? {
        path: '/inventory',
        detail: join(fill(text.heldBy, { characters: who }), typeof hit.quantity === 'number' && fill(text.observedQuantity, { count: hit.quantity })),
    }
    : { path: marketItemPath(hit), detail: text.notHeld };

/** Where each server category opens and what its second line says. Pages and characters are matched in the browser. */
const describeHit: Partial<Record<Category, Describe>> = {
    item: describeItem,
    recipe: (hit, who, text, fill) => ({ path: '/professions', detail: join(hit.context, who && fill(text.knownBy, { characters: who })) }),
    goal: (_, who, text, fill) => ({ path: '/ledger', detail: join(text.goldGoal, who && fill(text.forCharacters, { characters: who })) }),
    quest: (hit, who, text, fill) => ({
        path: '/progression', params: { tab: 'quests' }, detail: join(hit.context, who && fill(text.inJournalOf, { characters: who })),
    }),
    reputation: (_, who, text, fill) => ({
        path: '/progression', params: { tab: 'reputation' }, detail: who ? fill(text.observedFor, { characters: who }) : '',
    }),
    timeline: () => ({ path: '/content', detail: '' }),
    watchlist: (hit, _, text, fill) => ({
        path: marketItemPath(hit),
        params: hit.context ? { market: hit.context } : undefined,
        detail: hit.context ? fill(text.watchedIn, { market: hit.context }) : '',
    }),
};

const useDebounced = (value: string) => {
    const [debounced, setDebounced] = useState(value);
    useEffect(() => {
        const timer = window.setTimeout(() => setDebounced(value), debounceMilliseconds);
        return () => window.clearTimeout(timer);
    }, [value]);
    return debounced;
};

export const PaletteSearch = ({ onNavigate }: { onNavigate: () => void }) => {
    const { search } = useTranslation(layoutText);
    const { title: digestTitle } = useTranslation(digestText);
    const visit = useVisitDigest();
    const format = useMessageFormat();
    const { shippedNavigationItems } = useNavigation();
    const pages = [...shippedNavigationItems, { path: '/welcome', label: search.welcome }];
    const { selected, isLoading, isFailed } = useSelectedWorkspace();
    const [directory] = CharactersInWorkspace.when(!!selected).use(selected ? { workspaceId: selected.id } : undefined);
    const [searchParams] = useSearchParams();
    const navigate = useNavigate();
    const [query, setQuery] = useState('');
    const [highlightedKey, setHighlightedKey] = useState<string>();
    const [expanded, setExpanded] = useState<{ workspaceId: string; key: string }>();
    const activeOption = useRef<HTMLLIElement>(null);
    const input = useRef<HTMLInputElement>(null);
    const listId = useId();
    const answerId = useId();

    const workspaceId = selected?.id.toString();
    const serverTerm = useDebounced(query).trim().slice(0, maximumTermLength);
    const isSearchable = !!selected && serverTerm.length >= minimumTermLength;
    const [found] = SearchWorkspace.when(isSearchable).use(selected && isSearchable ? { workspaceId: selected.id, term: serverTerm } : undefined);

    const characters = workspaceId && directory.isAuthorized && directory.isSuccess
        ? directory.data.filter(character => character.workspaceId.toString() === workspaceId)
        : [];
    const term = query.trim().toLowerCase();

    const named = (names: string[], count: number) => {
        const list = names.join(', ');
        return count > names.length ? format.fill(search.detail.andMore, { names: list, count: count - names.length }) : list;
    };

    // Only an answer for the term on screen is shown: an answer to an earlier term is not this term's result.
    const isCurrentAnswer = isSearchable && found.isSuccess && !!found.data?.isSearched &&
        found.data.term === serverTerm && serverTerm.toLowerCase() === term.slice(0, maximumTermLength);
    const serverGroups: PaletteGroup[] = (isCurrentAnswer ? found.data.groups ?? [] : []).flatMap(group => {
        const category = group.category as Category;
        const describe = describeHit[category];
        if (!describe) return [];
        const results = group.hits.map((hit): PaletteResult => {
            const who = hit.characterCount > 0 ? named(hit.characters, hit.characterCount) : undefined;
            return {
                key: hit.key, category, label: hit.name, isSample: hit.isSample,
                itemId: category === 'item' && hit.itemId != null ? hit.itemId : undefined,
                ...describe(hit, who, search.detail, format.fill),
            };
        });
        return [{ category, results, total: group.total }];
    });

    const pageResults = pages.filter(page => page.label.toLowerCase().includes(term) || page.path.includes(term))
        .map((page): PaletteResult => ({ key: `page:${page.path}`, category: 'page', path: page.path, label: page.label, detail: '' }));
    if (visit && visit.workspaceId === workspaceId && digestTitle.toLowerCase().includes(term)) {
        pageResults.push({ key: 'page:visit-digest', category: 'page', path: '/today', label: digestTitle, detail: '' });
    }
    const characterResults = characters.filter(character => character.name.toLowerCase().includes(term))
        .map((character): PaletteResult => ({
            key: `character:${character.id}`,
            category: 'character',
            path: `/characters/${character.id}`,
            label: character.name,
            detail: join(character.class, character.region, character.ruleset),
            isSample: character.isDemo,
        }));
    const groups: PaletteGroup[] = [
        { category: 'page' as const, results: pageResults, total: pageResults.length },
        { category: 'character' as const, results: characterResults, total: characterResults.length },
        ...serverGroups,
    ].filter(group => group.results.length > 0);
    const results = groups.flatMap(group => group.results);
    const expandedResult = expanded?.workspaceId === workspaceId ? results.find(result => result.key === expanded?.key) : undefined;

    const activeIndex = Math.max(0, results.findIndex(result => result.key === highlightedKey));
    const activeResult = results[activeIndex];
    const optionId = (result: PaletteResult) => `${listId}-${results.indexOf(result)}`;
    const activeId = activeResult ? optionId(activeResult) : undefined;

    useEffect(() => {
        activeOption.current?.scrollIntoView({ block: 'nearest' });
    }, [activeId, activeResult?.key]);

    const openResult = (result: PaletteResult) => {
        if (result.key === 'page:visit-digest') visit?.reopen();
        const workspace = workspaceId ?? searchParams.get('workspace');
        const params = new URLSearchParams({ ...(workspace && { workspace }), ...result.params });
        const query = params.toString();
        navigate({ pathname: result.path, search: query ? `?${query}` : '' });
        onNavigate();
    };

    const chooseResult = (result: PaletteResult) => {
        if (workspaceId && result.itemId !== undefined) {
            setHighlightedKey(result.key);
            setExpanded({ workspaceId, key: result.key });
        } else {
            openResult(result);
        }
    };

    const collapseAnswer = () => {
        setExpanded(undefined);
        input.current?.focus();
    };

    const handleKeys = (event: KeyboardEvent<HTMLInputElement>) => {
        if (event.nativeEvent.isComposing || !activeResult) return;
        if (event.key === 'ArrowDown' || event.key === 'ArrowUp') {
            event.preventDefault();
            const step = event.key === 'ArrowDown' ? 1 : -1;
            setHighlightedKey(results[(activeIndex + step + results.length) % results.length].key);
        } else if (event.key === 'Home' || event.key === 'End') {
            event.preventDefault();
            setHighlightedKey(results[event.key === 'Home' ? 0 : results.length - 1].key);
        } else if (event.key === 'Enter') {
            event.preventDefault();
            chooseResult(activeResult);
        }
    };

    let characterStatus = '';
    if (isLoading || (selected && directory.isPerforming && !directory.hasData)) characterStatus = search.loading;
    else if (selected && !directory.isAuthorized) characterStatus = search.unauthorized;
    else if (isFailed || (selected && !directory.isSuccess)) characterStatus = search.failed;
    else if (!selected) characterStatus = search.selectWorkspace;

    let workspaceStatus = '';
    if (selected && term.length < minimumTermLength) workspaceStatus = format.fill(search.hint, { count: minimumTermLength });
    else if (selected && !isCurrentAnswer) workspaceStatus = isSearchable && !found.isPerforming && !found.isSuccess ? search.searchFailed : search.searching;

    const resultStatus = results.length > 0
        ? format.fill(results.length === 1 ? search.oneResult : search.manyResults, { count: results.length })
        : !characterStatus && (!workspaceStatus || term.length < minimumTermLength) && search.noMatches;

    return (
        <DialogContent>
            <TextField
                fullWidth
                autoFocus
                size='small'
                label={search.inputLabel}
                value={query}
                inputRef={input}
                onChange={event => { setQuery(event.target.value); setHighlightedKey(undefined); setExpanded(undefined); }}
                slotProps={{ htmlInput: {
                    role: 'combobox',
                    autoComplete: 'off',
                    'aria-autocomplete': 'list',
                    'aria-expanded': results.length > 0,
                    'aria-controls': results.length > 0 ? listId : undefined,
                    'aria-activedescendant': activeId,
                    onKeyDown: handleKeys,
                } }}
                sx={{ mt: 1 }}
            />
            <Typography role='status' variant='body2' color='text.secondary' sx={{ my: 1 }}>
                {[resultStatus, characterStatus, workspaceStatus].filter(Boolean).join(' ')}
            </Typography>
            {results.length > 0 && (
                <Box id={listId} role='listbox' aria-label={search.resultsLabel} sx={{ maxHeight: 'min(45dvh, 24rem)', overflowY: 'auto' }}>
                    {groups.map(group => {
                        const headingId = `${listId}-${group.category}`;
                        return (
                            <Box key={group.category} role='group' aria-labelledby={headingId}>
                                <Typography id={headingId} role='presentation' variant='overline' color='text.secondary' sx={{ display: 'block', px: 2, pt: 1 }}>
                                    {search.category[group.category]}
                                </Typography>
                                <List role='presentation' disablePadding>
                                    {group.results.map(result => {
                                        const isActive = result === activeResult;
                                        return (
                                            <ListItemButton
                                                component='li'
                                                role='option'
                                                key={result.key}
                                                id={optionId(result)}
                                                tabIndex={-1}
                                                aria-selected={isActive}
                                                aria-details={expandedResult === result ? answerId : undefined}
                                                selected={isActive}
                                                ref={isActive ? activeOption : undefined}
                                                onMouseDown={event => event.preventDefault()}
                                                onClick={() => chooseResult(result)}
                                                sx={{ gap: 1 }}
                                            >
                                                <ListItemText
                                                    primary={result.label}
                                                    secondary={join(result.detail, result.itemId !== undefined && search.itemAnswer.preview) || undefined}
                                                    slotProps={{ primary: { noWrap: true }, secondary: { noWrap: true } }}
                                                />
                                                {result.isSample && <Chip size='small' variant='outlined' label={search.sampleData} sx={{ flexShrink: 0 }} />}
                                            </ListItemButton>
                                        );
                                    })}
                                </List>
                                {group.total > group.results.length && (
                                    <Typography role='presentation' variant='caption' color='text.secondary' sx={{ display: 'block', px: 2, pb: 0.5 }}>
                                        {format.fill(search.moreInCategory, { shown: group.results.length, total: group.total })}
                                    </Typography>
                                )}
                            </Box>
                        );
                    })}
                </Box>
            )}
            {selected && expandedResult && expandedResult.itemId !== undefined && (
                <ItemAnswerCard
                    key={`${workspaceId}:${expandedResult.itemId}`}
                    id={answerId}
                    workspaceId={selected.id}
                    itemId={expandedResult.itemId}
                    itemName={expandedResult.label}
                    isSample={expandedResult.isSample}
                    opensInventory={expandedResult.path === '/inventory'}
                    onOpen={() => openResult(expandedResult)}
                    onCollapse={collapseAnswer}
                />
            )}
        </DialogContent>
    );
};
