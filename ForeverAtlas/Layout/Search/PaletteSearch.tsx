// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Fragment, KeyboardEvent, useLayoutEffect, useId, useRef, useState } from 'react';
import { Button, TextInput } from '@cratis/components/Common';
import { Chip } from '@cratis/components/Display';
import { useNavigate, useSearchParams } from 'react-router-dom';
import { useTranslation } from '@cratis/arc.react';
import { CharacterDirectoryEntry } from '../../Characters/Roster/Directory/Directory';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { hasDirectLoopbackSession } from '../../Security/localSession';
import { useVisitDigest } from '../../Today/SinceLastVisit/visitContext';
import { RowPageControls, usePageOffset, useViewportRows } from '../../Design/RowWindow';
import { useDebounced } from '../../Design/useDebounced';
import { SearchHit, SearchWorkspace } from '../../Workspaces/Search/Finding/Finding';
import { Workspace } from '../../Workspaces/Workspace/Listing/Listing';
import { ShortcutDisclosure } from '../Shortcuts/ShortcutList';
import { layoutText } from '../layoutText';
import { useNavigation } from '../navigation';
import { useSavedViews } from '../SavedViews/SavedViewsProvider';
import { describeQuickEntry } from './describeQuickEntry';
import { ItemAnswerCard } from './ItemAnswerCard';
import { matchNames } from './matchNames';
import { PaletteAction } from './PaletteAction';
import { SearchEntity } from './SearchEntity';
import { searchEntityDestination } from './searchEntityDestination';
import { viewKey } from './searchableViews';
import { parseQuickEntry, QuickEntry } from './quickEntry';
import { minimumTermLength, searchInput } from './searchInput';
import { SearchScope } from './SearchScope';
import { searchEntity } from './searchShortcuts';
import { useSearchableViews } from './useSearchableViews';
import { useSearchShortcuts } from './useSearchShortcuts';
import './Search.css';

type SearchText = ReturnType<typeof layoutText.forLocale>['search'];
type Category = keyof SearchText['category'];

interface NavigationResult {
    key: string;
    action?: never;
    repeat?: never;
    entity?: SearchEntity;
    path: string;
    params?: Record<string, string>;
    hash?: string;
    label: string;
    detail: string;
    disabledReason?: string;
    isSample?: boolean;
    itemId?: number;
}

type PaletteResult = NavigationResult | {
    key: string;
    action: PaletteAction;
    quick?: QuickEntry;
    repeat?: never;
    entity?: never;
    label: string;
    detail: string;
    isSample?: never;
    itemId?: never;
} | {
    key: string;
    repeat: string;
    label: string;
    detail?: never;
    action?: never;
    entity?: never;
    isSample?: never;
    itemId?: never;
};

const disabledReason = (result: PaletteResult) => result.action?.disabledReason ?? ('path' in result ? result.disabledReason : undefined);

interface PaletteGroup {
    category: Category;
    results: PaletteResult[];
    total: number;
}

const debounceMilliseconds = 250;

interface Hit {
    key: string;
    context?: string | null;
    itemId?: number | null;
    quantity?: number | null;
}

type Fill = (template: string, values: Record<string, string | number>) => string;
type Described = Pick<NavigationResult, 'path' | 'params' | 'detail'>;
type Describe = (hit: Hit, who: string | undefined, text: SearchText['detail'], fill: Fill) => Described;

const join = (...parts: (string | undefined | null | false)[]) => parts.filter(Boolean).join(' · ');

const noteKinds = ['noteJournal', 'noteGoal', 'noteReminder', 'noteEncounter', 'notePlace', 'noteWanted', 'noteVault'] as const;

const noteResults = (hits: SearchHit[], untitled: string, date: (at: Date) => string): NavigationResult[] =>
    hits.flatMap((hit): NavigationResult[] => {
        const destination = searchEntityDestination(hit.key);
        return destination ? [{ ...destination, key: hit.key, label: hit.name || untitled, isSample: hit.isSample,
            detail: join(hit.context, hit.noteOwner, hit.noteAt && date(hit.noteAt)) }] : [];
    });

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
    goal: (hit, who, text, fill) => ({
        ...(searchEntityDestination(hit.key) ?? { path: '/ledger' }),
        detail: join(hit.key.startsWith('goal:gold:') && text.goldGoal, who && fill(text.forCharacters, { characters: who })),
    }),
    encounter: hit => ({ ...(searchEntityDestination(hit.key) ?? { path: '/raid-prep' }), detail: hit.context ?? '' }),
    place: hit => ({ ...(searchEntityDestination(hit.key) ?? { path: '/farming/places' }), detail: hit.context ?? '' }),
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

interface PaletteSearchProps {
    initialQuery: string;
    onQuery?: (query: string) => void;
    selected?: Workspace;
    characters: CharacterDirectoryEntry[];
    characterStatus: string;
    actions: PaletteAction[];
    onAction: (id: PaletteAction['id'], prefill?: QuickEntry) => void;
    onNavigate: () => void;
}

export const PaletteSearch = ({ initialQuery, onQuery, selected, characters, characterStatus, actions, onAction, onNavigate }: PaletteSearchProps) => {
    const { search } = useTranslation(layoutText);
    const visit = useVisitDigest();
    const format = useMessageFormat();
    const { shippedNavigationItems } = useNavigation();
    const savedViews = useSavedViews();
    const pages = [...shippedNavigationItems, { path: '/welcome', label: search.welcome }];
    const views = useSearchableViews();
    const [searchParams] = useSearchParams();
    const navigate = useNavigate();
    const [query, setQuery] = useState(initialQuery);
    const [managingPins, setManagingPins] = useState(false);
    const [highlightedKey, setHighlightedKey] = useState<string>();
    const [expanded, setExpanded] = useState<{ workspaceId: string; key: string }>();
    const activeOption = useRef<HTMLDivElement>(null);
    const viewport = useRef<HTMLDivElement>(null);
    const input = useRef<HTMLInputElement>(null);
    const listId = useId();
    const answerId = useId();
    const inputId = useId();

    const workspaceId = selected?.id.toString();
    const shortcuts = useSearchShortcuts(workspaceId);
    const parsed = searchInput(query);
    const debounced = searchInput(useDebounced(query, debounceMilliseconds));
    const { scope } = parsed;
    // Only a leading +/- or a known verb and a space start a quick entry; the clock is read per keystroke, not per render pass.
    const quickEntry = parseQuickEntry(query, new Date(), [search.quickEntry.keywords, layoutText.forLocale('en').search.quickEntry.keywords]);
    const term = parsed.term.toLowerCase();
    const serverTerm = debounced.boundedTerm;
    const matchesRequest = scope === debounced.scope && parsed.boundedTerm === serverTerm;
    const notesUnavailable = scope === SearchScope.Note && !hasDirectLoopbackSession();
    const searchServer = !!selected && !quickEntry && scope !== SearchScope.Character && !notesUnavailable;
    const isSearchable = searchServer && matchesRequest && serverTerm.length >= minimumTermLength;
    const pageScope = JSON.stringify([workspaceId, scope, serverTerm, managingPins]);
    const limit = 50;
    const [offset, setOffset] = usePageOffset(pageScope);
    const [found] = SearchWorkspace.when(isSearchable).use(selected && isSearchable
        ? { workspaceId: selected.id, term: serverTerm, scope, offset, limit } : undefined);

    const named = (names: string[], count: number) => {
        const list = names.join(', ');
        return count > names.length ? format.fill(search.detail.andMore, { names: list, count: count - names.length }) : list;
    };

    // Proxies may retain the last answer while parameters change; never show or remember it under a different workspace or scope.
    const isCurrentAnswer = isSearchable && found.isAuthorized && found.isSuccess && !!found.data?.isSearched &&
        found.data.workspaceId?.toString() === workspaceId && (found.data.scope ?? undefined) === scope && found.data.term === serverTerm && found.data.offset === offset;
    const serverGroups: PaletteGroup[] = (isCurrentAnswer ? found.data.groups ?? [] : []).flatMap(group => {
        if (scope === SearchScope.Note) {
            const category = noteKinds.find(kind => kind === group.category);
            return category ? [{ category, total: group.total,
                results: noteResults(group.hits, search.untitledJournalNote, at => new Date(at).toLocaleDateString(format.locale)) }] : [];
        }
        const category = group.category as Category;
        const describe = describeHit[category];
        if (!describe || (scope && category !== scope)) return [];
        const results = group.hits.map((hit): PaletteResult => {
            const who = hit.characterCount > 0 ? named(hit.characters, hit.characterCount) : undefined;
            const entityKey = category === 'watchlist' && hit.itemId != null ? `item:${hit.itemId}` : hit.key;
            return {
                key: hit.key, label: hit.name, isSample: hit.isSample,
                entity: searchEntity(entityKey, hit.name, hit.isSample),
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
            detail: scope === SearchScope.Note ? '' : view.unavailable ?? pages.find(page => page.path === view.path)?.label ?? '',
            disabledReason: view.unavailable,
        }));

    const hasDigest = !!visit && visit.workspaceId === workspaceId;
    const actionResults = actions.filter(action => (action.id !== 'visitDigest' || hasDigest) && action.label.toLowerCase().includes(term))
        .map((action): PaletteResult => ({ key: `action:${action.id}`, action, label: action.label, detail: action.disabledReason ?? '' }));
    const quickAction = quickEntry && actions.find(action => action.id === quickEntry.kind);
    const quickSummary = quickEntry ? describeQuickEntry(quickEntry, search.quickEntry, format.fill, format.locale) : '';
    const quickResults: PaletteResult[] = quickEntry && quickAction
        ? [{ key: `quick:${quickEntry.kind}`, action: quickAction, quick: quickEntry, label: quickAction.label, detail: quickAction.disabledReason ?? quickSummary }]
        : [];
    const pagesFound = new Set([
        ...pages.filter(page => page.label.toLowerCase().includes(term) || page.path.includes(term)),
        ...matchNames(term, pages, page => page.path),
    ]);
    const viewResults = (term ? matchNames(term, views, viewKey) : []).map((view): PaletteResult => ({
        key: `view:${viewKey(view)}`, path: view.path, params: view.params, label: view.label,
        detail: pages.find(page => page.path === view.page)?.label ?? '',
    }));
    const pageResults = [
        ...[...pagesFound].map((page): PaletteResult => ({ key: `page:${page.path}`, path: page.path, label: page.label, detail: '' })),
        ...viewResults,
    ];
    const characterResults = characters.filter(character => character.name.toLowerCase().includes(term))
        .map((character): PaletteResult => ({
            key: `character:${character.id}`,
            path: `/characters/${character.id}`,
            label: character.name,
            entity: searchEntity(`character:${character.id}`, character.name, character.isDemo),
            detail: join(character.class, character.region, character.ruleset),
            isSample: character.isDemo,
        }));
    const pinnedKeys = new Set(shortcuts.pins.map(entity => entity.key));
    const shortcutResults = (bucket: 'pinned' | 'recentlyOpened', entries: SearchEntity[]): NavigationResult[] =>
        entries.flatMap(entity => {
            const destination = searchEntityDestination(entity.key);
            return destination ? [{ ...destination, key: `${bucket}:${entity.key}`, entity,
                label: entity.label, isSample: entity.isSample, detail: '' }] : [];
        });
    const pinned = shortcutResults('pinned', shortcuts.pins);
    const recentlyOpened = shortcutResults('recentlyOpened', shortcuts.opened.filter(entity => !pinnedKeys.has(entity.key)));
    const recentSearches = shortcuts.searches.map((repeat): PaletteResult => ({ key: `history:${repeat}`, label: repeat, repeat }));
    const unscoped = !scope;
    const showCharacters = unscoped || scope === SearchScope.Character;
    const browseGroups: PaletteGroup[] = [
        ...(scope === SearchScope.Note && !notesUnavailable && term.length >= minimumTermLength ? [
            { category: 'savedView' as const, results: savedViewResults, total: savedViewResults.length },
        ] : []),
        ...(unscoped && !query.trim() ? [
            { category: 'pinned' as const, results: pinned, total: pinned.length },
            { category: 'recentSearch' as const, results: recentSearches, total: recentSearches.length },
            { category: 'recentlyOpened' as const, results: recentlyOpened, total: recentlyOpened.length },
        ] : []),
        ...(unscoped ? [
            { category: 'action' as const, results: actionResults, total: actionResults.length },
            { category: 'savedView' as const, results: savedViewResults, total: savedViewResults.length },
            { category: 'page' as const, results: pageResults, total: pageResults.length },
        ] : []),
        ...(showCharacters ? [{ category: 'character' as const, results: characterResults, total: characterResults.length }] : []),
    ];
    const localGroups: PaletteGroup[] = quickResults.length
        ? [{ category: 'action', results: quickResults, total: quickResults.length }] : browseGroups;
    const groups = [...localGroups, ...serverGroups].flatMap(group => {
        const visible = managingPins ? group.results.filter(result => result.entity) : group.results;
        return visible.length ? [{ ...group, results: visible }] : [];
    });
    const options = groups.flatMap(group => group.results.map((result, index) => ({ category: group.category, result, first: index === 0 })));
    const results = options.map(option => option.result);
    const expandedResult = expanded?.workspaceId === workspaceId
        ? results.find((result): result is NavigationResult => 'path' in result && result.key === expanded?.key)
        : undefined;

    const isPinned = (result: PaletteResult) => !!result.entity && pinnedKeys.has(result.entity.key);
    const isDisabled = (result: PaletteResult) => !!disabledReason(result) ||
        (managingPins && !isPinned(result) && shortcuts.pinLimitReached);
    const highlightedIndex = results.findIndex(result => result.key === highlightedKey);
    const activeIndex = highlightedIndex >= 0 ? highlightedIndex : Math.max(0, results.findIndex(result => !isDisabled(result)));
    const activeResult = results[activeIndex];
    const optionId = (result: PaletteResult) => `${listId}-${results.indexOf(result)}`;
    const activeId = activeResult ? optionId(activeResult) : undefined;

    const window = useViewportRows(viewport, results.map(result => result.key), `${pageScope}:${offset}`, activeResult?.key);
    useLayoutEffect(() => {
        const option = activeOption.current;
        const list = viewport.current;
        if (!option || !list) return;
        const bounds = list.getBoundingClientRect();
        const row = option.getBoundingClientRect();
        if (row.top < bounds.top) list.scrollTop -= bounds.top - row.top;
        else if (row.bottom > bounds.bottom) list.scrollTop += row.bottom - bounds.bottom;
    }, [activeId, activeResult?.key]);

    const remember = (entity?: SearchEntity) => {
        if (scope !== SearchScope.Note) shortcuts.record(parsed.term ? parsed.recent : undefined, entity);
    };

    const changeQuery = (value: string) => {
        setQuery(value);
        onQuery?.(value);
        setHighlightedKey(undefined);
        setExpanded(undefined);
    };

    const openResult = (result: NavigationResult) => {
        if (result.disabledReason) return;
        remember(result.entity);
        const workspace = workspaceId ?? searchParams.get('workspace');
        const params = new URLSearchParams({ ...(workspace && { workspace }), ...result.params });
        const query = params.toString();
        navigate({ pathname: result.path, search: query ? `?${query}` : '', hash: result.hash });
        onNavigate();
    };

    const chooseResult = (result: PaletteResult) => {
        if (isDisabled(result)) return;
        if (managingPins) {
            if (result.entity) shortcuts.togglePin(result.entity);
            return;
        }
        if (result.repeat !== undefined) {
            changeQuery(result.repeat);
            input.current?.focus();
        } else if (result.action) {
            remember();
            if (result.action.id === 'visitDigest') {
                visit?.reopen();
                navigate({ pathname: '/today', search: workspaceId ? `?${new URLSearchParams({ workspace: workspaceId })}` : '' });
                onNavigate();
            } else {
                onAction(result.action.id, result.quick);
            }
        } else if ('path' in result) {
            if (workspaceId && result.itemId !== undefined) {
                remember(result.entity);
                setHighlightedKey(result.key);
                setExpanded({ workspaceId, key: result.key });
            } else {
                openResult(result);
            }
        }
    };

    const collapseAnswer = () => {
        setExpanded(undefined);
        input.current?.focus();
    };

    const handleKeys = (event: KeyboardEvent<HTMLInputElement>) => {
        if (event.nativeEvent.isComposing) return;
        if (event.key === 'Enter') {
            event.preventDefault();
            if (activeResult) chooseResult(activeResult);
            else if (!managingPins) remember();
        } else if (!activeResult) return;
        else if (event.key === 'ArrowDown' || event.key === 'ArrowUp') {
            event.preventDefault();
            const step = event.key === 'ArrowDown' ? 1 : -1;
            setHighlightedKey(results[(activeIndex + step + results.length) % results.length].key);
        } else if (event.key === 'Home' || event.key === 'End') {
            event.preventDefault();
            setHighlightedKey(results[event.key === 'Home' ? 0 : results.length - 1].key);
        }
    };

    const rosterStatus = showCharacters ? characterStatus : '';
    let workspaceStatus = '';
    if (notesUnavailable) workspaceStatus = search.scopes.notesLocalOnly;
    else if (scope && !selected && !showCharacters) workspaceStatus = search.selectWorkspace;
    else if (searchServer && term.length < minimumTermLength) {
        workspaceStatus = format.fill(scope ? search.scopes.minimum : search.hint, { count: minimumTermLength });
    } else if (searchServer && !isCurrentAnswer) {
        workspaceStatus = !isSearchable || found.isPerforming ? search.searching
            : !found.isAuthorized ? search.scopes.unauthorized
                : scope ? search.scopes.failed : search.searchFailed;
    }

    const resultStatus = results.length > 0
        ? format.fill(results.length === 1 ? search.oneResult : search.manyResults, { count: results.length })
        : !rosterStatus && (!workspaceStatus || (!scope && term.length < minimumTermLength)) && search.noMatches;
    const pinStatus = managingPins && shortcuts.pinLimitReached ? search.shortcuts.pinLimit : '';
    const togglePinMode = () => {
        setManagingPins(!managingPins);
        setExpanded(undefined);
        setHighlightedKey(undefined);
        input.current?.focus();
    };

    return (
        <div className='palette-search'>
            <div className='palette-field'>
                <label htmlFor={inputId}>{search.inputLabel}</label>
                <TextInput
                    id={inputId}
                    className='palette-input'
                    autoFocus
                    value={query}
                    ref={input}
                    onChange={changeQuery}
                    role='combobox'
                    autoComplete='off'
                    aria-autocomplete='list'
                    aria-expanded={results.length > 0}
                    aria-controls={results.length > 0 ? listId : undefined}
                    aria-activedescendant={activeId}
                    aria-describedby={`${inputId}-help`}
                    onKeyDown={handleKeys}
                />
                <small id={`${inputId}-help`} className='palette-field__help'>{search.scopes.hint}</small>
            </div>
            {workspaceId && (
                <div className='palette-shortcuts'>
                    <Button size='small' variant='ghost' aria-pressed={managingPins} onClick={togglePinMode} label={search.shortcuts.managePins} />
                    {(shortcuts.searches.length > 0 || shortcuts.opened.length > 0) && (
                        <Button size='small' variant='ghost' onClick={() => { shortcuts.clearHistory(); input.current?.focus(); }} label={search.shortcuts.clearHistory} />
                    )}
                    <span className='palette-text palette-text--secondary palette-text--caption'>{search.shortcuts.localOnly}</span>
                </div>
            )}
            <p role='status' className='palette-text palette-text--secondary palette-status'>
                {[quickResults.length > 0 && format.fill(search.quickEntry.preview, { action: quickResults[0].label, summary: quickSummary }),
                    managingPins && search.shortcuts.pinMode, pinStatus, shortcuts.failed && search.shortcuts.storageFailed,
                    resultStatus, rosterStatus, workspaceStatus].filter(Boolean).join(' ')}
            </p>
            {results.length > 0 && (
                <div id={listId} ref={viewport} onScroll={window.onScroll} role='listbox' aria-label={search.resultsLabel}
                    className='palette-results'>
                    {groups.map(group => <span key={group.category} id={`${listId}-${group.category}`} hidden>{search.category[group.category]}</span>)}
                    {window.slots.map(({ index, before }) => {
                        const { result, category, first } = options[index];
                        const isActive = result === activeResult;
                        const pinned = isPinned(result);
                        const disabled = isDisabled(result);
                        return (
                            <Fragment key={result.key}>
                                {before > 0 && <div role='presentation' aria-hidden='true' className='palette-spacer' style={{ height: before }} />}
                                <div role='presentation' data-window-row={result.key}>
                                    {first && <span role='presentation' className='palette-category'>
                                        {search.category[category]}
                                    </span>}
                                    <div
                                        className='palette-option'
                                        aria-describedby={`${listId}-${category}`}
                                        role='option'
                                        aria-posinset={index + 1}
                                        aria-setsize={results.length}
                                        id={optionId(result)}
                                        tabIndex={-1}
                                        aria-selected={isActive && !disabled}
                                        aria-disabled={disabled || undefined}
                                        aria-details={expandedResult === result ? answerId : undefined}
                                        data-selected={isActive || undefined}
                                        data-disabled={disabled || undefined}
                                        ref={isActive ? activeOption : undefined}
                                        onMouseDown={event => event.preventDefault()}
                                        onClick={() => chooseResult(result)}
                                    >
                                        <div className='palette-option__text'>
                                            <span className='palette-option__primary'>{result.label}</span>
                                            <span className='palette-option__secondary' data-wrap={disabled || undefined}>
                                                {join(result.detail, !managingPins && result.itemId !== undefined && search.itemAnswer.preview,
                                                    managingPins && (pinned ? search.shortcuts.unpin : search.shortcuts.pin))}
                                            </span>
                                        </div>
                                        {pinned && <span className='palette-chip'><Chip label={search.shortcuts.pinned} /></span>}
                                        {result.isSample && <span className='palette-chip'><Chip label={search.sampleData} /></span>}
                                    </div>
                                </div>
                            </Fragment>
                        );
                    })}
                    {window.after > 0 && <div role='presentation' aria-hidden='true' className='palette-spacer' style={{ height: window.after }} />}
                </div>
            )}
            {isSearchable && !(isCurrentAnswer && found.data.totalHits === 0) && (
                <RowPageControls offset={offset} limit={limit} count={isCurrentAnswer ? found.data.groups.reduce((count, group) => count + group.hits.length, 0) : 0}
                    total={isCurrentAnswer ? found.data.totalHits : undefined} hasNext={isCurrentAnswer && offset + limit < found.data.totalHits}
                    ready={isCurrentAnswer} setOffset={next => { setExpanded(undefined); setHighlightedKey(undefined); setOffset(next); }} />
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
        </div>
    );
};
