// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { KeyboardEvent, useEffect, useId, useRef, useState } from 'react';
import { Box, Chip, DialogContent, List, ListItemButton, ListItemText, TextField, Typography } from '@mui/material';
import { useNavigate, useSearchParams } from 'react-router-dom';
import { useTranslation } from '@cratis/arc.react';
import { CharacterDirectoryEntry } from '../../Characters/Roster/Directory/Directory';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { useVisitDigest } from '../../Today/SinceLastVisit/visitContext';
import { SearchWorkspace } from '../../Workspaces/Search/Finding/Finding';
import { Workspace } from '../../Workspaces/Workspace/Listing/Listing';
import { ShortcutDisclosure } from '../Shortcuts/ShortcutList';
import { layoutText } from '../layoutText';
import { useNavigation } from '../navigation';
import { useSavedViews } from '../SavedViews/SavedViewsProvider';
import { ItemAnswerCard } from './ItemAnswerCard';
import { PaletteAction } from './PaletteAction';

type SearchText = ReturnType<typeof layoutText.forLocale>['search'];
type Category = keyof SearchText['category'];

interface NavigationResult {
    key: string;
    action?: never;
    path: string;
    params?: Record<string, string>;
    label: string;
    detail: string;
    disabledReason?: string;
    isSample?: boolean;
    itemId?: number;
}

type PaletteResult = NavigationResult | {
    key: string;
    action: PaletteAction;
    label: string;
    detail: string;
    isSample?: never;
    itemId?: never;
};

const disabledReason = (result: PaletteResult) => result.action ? result.action.disabledReason : result.disabledReason;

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
type Described = Pick<NavigationResult, 'path' | 'params' | 'detail'>;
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

interface PaletteSearchProps {
    selected?: Workspace;
    characters: CharacterDirectoryEntry[];
    characterStatus: string;
    actions: PaletteAction[];
    onAction: (id: PaletteAction['id']) => void;
    onNavigate: () => void;
}

export const PaletteSearch = ({ selected, characters, characterStatus, actions, onAction, onNavigate }: PaletteSearchProps) => {
    const { search } = useTranslation(layoutText);
    const visit = useVisitDigest();
    const format = useMessageFormat();
    const { shippedNavigationItems } = useNavigation();
    const savedViews = useSavedViews();
    const pages = [...shippedNavigationItems, { path: '/welcome', label: search.welcome }];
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
                key: hit.key, label: hit.name, isSample: hit.isSample,
                itemId: category === 'item' && hit.itemId != null ? hit.itemId : undefined,
                ...describe(hit, who, search.detail, format.fill),
            };
        });
        return [{ category, results, total: group.total }];
    });

    const savedViewResults = (savedViews.workspaceId === workspaceId ? savedViews.links : [])
        .filter(view => view.name.toLowerCase().includes(term))
        .map((view): NavigationResult => ({
            key: `saved-view:${view.id}`, path: view.path, params: view.params, label: view.name,
            detail: view.unavailable ?? pages.find(page => page.path === view.path)?.label ?? '', disabledReason: view.unavailable,
        }));

    const hasDigest = !!visit && visit.workspaceId === workspaceId;
    const actionResults = actions.filter(action => (action.id !== 'visitDigest' || hasDigest) && action.label.toLowerCase().includes(term))
        .map((action): PaletteResult => ({ key: `action:${action.id}`, action, label: action.label, detail: action.disabledReason ?? '' }));
    const pageResults = pages.filter(page => page.label.toLowerCase().includes(term) || page.path.includes(term))
        .map((page): PaletteResult => ({ key: `page:${page.path}`, path: page.path, label: page.label, detail: '' }));
    const characterResults = characters.filter(character => character.name.toLowerCase().includes(term))
        .map((character): PaletteResult => ({
            key: `character:${character.id}`,
            path: `/characters/${character.id}`,
            label: character.name,
            detail: join(character.class, character.region, character.ruleset),
            isSample: character.isDemo,
        }));
    const groups: PaletteGroup[] = [
        { category: 'action' as const, results: actionResults, total: actionResults.length },
        { category: 'savedView' as const, results: savedViewResults, total: savedViewResults.length },
        { category: 'page' as const, results: pageResults, total: pageResults.length },
        { category: 'character' as const, results: characterResults, total: characterResults.length },
        ...serverGroups,
    ].filter(group => group.results.length > 0);
    const results = groups.flatMap(group => group.results);
    const expandedResult = expanded?.workspaceId === workspaceId
        ? results.find((result): result is NavigationResult => !result.action && result.key === expanded?.key)
        : undefined;

    const highlightedIndex = results.findIndex(result => result.key === highlightedKey);
    const activeIndex = highlightedIndex >= 0 ? highlightedIndex : Math.max(0, results.findIndex(result => !disabledReason(result)));
    const activeResult = results[activeIndex];
    const optionId = (result: PaletteResult) => `${listId}-${results.indexOf(result)}`;
    const activeId = activeResult ? optionId(activeResult) : undefined;

    useEffect(() => {
        activeOption.current?.scrollIntoView({ block: 'nearest' });
    }, [activeId, activeResult?.key]);

    const openResult = (result: NavigationResult) => {
        if (result.disabledReason) return;
        const workspace = workspaceId ?? searchParams.get('workspace');
        const params = new URLSearchParams({ ...(workspace && { workspace }), ...result.params });
        const query = params.toString();
        navigate({ pathname: result.path, search: query ? `?${query}` : '' });
        onNavigate();
    };

    const chooseResult = (result: PaletteResult) => {
        if (result.action) {
            if (result.action.disabledReason) return;
            if (result.action.id === 'visitDigest') {
                visit?.reopen();
                navigate({ pathname: '/today', search: workspaceId ? `?${new URLSearchParams({ workspace: workspaceId })}` : '' });
                onNavigate();
            } else {
                onAction(result.action.id);
            }
        } else if (workspaceId && result.itemId !== undefined) {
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
                                        const isDisabled = !!disabledReason(result);
                                        return (
                                            <ListItemButton
                                                component='li'
                                                role='option'
                                                key={result.key}
                                                id={optionId(result)}
                                                tabIndex={-1}
                                                aria-selected={isActive && !isDisabled}
                                                aria-disabled={isDisabled || undefined}
                                                aria-details={expandedResult === result ? answerId : undefined}
                                                selected={isActive}
                                                ref={isActive ? activeOption : undefined}
                                                onMouseDown={event => event.preventDefault()}
                                                onClick={() => chooseResult(result)}
                                                sx={{ gap: 1, ...(isDisabled && { cursor: 'not-allowed', color: 'text.secondary' }) }}
                                            >
                                                <ListItemText
                                                    primary={result.label}
                                                    secondary={join(result.detail, result.itemId !== undefined && search.itemAnswer.preview) || undefined}
                                                    slotProps={{ primary: { noWrap: true }, secondary: { noWrap: !isDisabled } }}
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
            <ShortcutDisclosure />
        </DialogContent>
    );
};
