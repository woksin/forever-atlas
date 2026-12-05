// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { KeyboardEvent, useEffect, useId, useRef, useState } from 'react';
import { DialogContent, List, ListItemButton, ListItemText, TextField, Typography } from '@mui/material';
import { useNavigate, useSearchParams } from 'react-router-dom';
import { useLocale, useTranslation } from '@cratis/arc.react';
import { CharactersInWorkspace } from '../../Characters/Roster/Directory/Directory';
import { useSelectedWorkspace } from '../../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { layoutText } from '../layoutText';
import { useNavigation } from '../navigation';

export const PaletteSearch = ({ onNavigate }: { onNavigate: () => void }) => {
    const { search } = useTranslation(layoutText);
    const locale = useLocale()?.formatLocale ?? 'en';
    const { shippedNavigationItems } = useNavigation();
    const pages = [...shippedNavigationItems, { path: '/welcome', label: search.welcome }];
    const { selected, isLoading, isFailed } = useSelectedWorkspace();
    const [directory] = CharactersInWorkspace.when(!!selected).use(selected ? { workspaceId: selected.id } : undefined);
    const [searchParams] = useSearchParams();
    const navigate = useNavigate();
    const [query, setQuery] = useState('');
    const [highlightedPath, setHighlightedPath] = useState<string>();
    const activeOption = useRef<HTMLLIElement>(null);
    const listId = useId();

    const workspaceId = selected?.id.toString();
    const characters = workspaceId && directory.isAuthorized && directory.isSuccess
        ? directory.data.filter(character => character.workspaceId.toString() === workspaceId)
        : [];
    const term = query.trim().toLowerCase();
    const results = [
        ...pages.filter(page => page.label.toLowerCase().includes(term) || page.path.includes(term))
            .map(page => ({ path: page.path, label: page.label, detail: search.page })),
        ...characters.filter(character => character.name.toLowerCase().includes(term))
            .map(character => ({
                path: `/characters/${character.id}`,
                label: character.name,
                detail: [search.character, character.class, character.region, character.ruleset].filter(Boolean).join(' · '),
            })),
    ];
    const activeIndex = Math.max(0, results.findIndex(result => result.path === highlightedPath));
    const activeResult = results[activeIndex];
    const activeId = activeResult ? `${listId}-${activeIndex}` : undefined;

    useEffect(() => {
        activeOption.current?.scrollIntoView({ block: 'nearest' });
    }, [activeId, activeResult?.path]);

    const openResult = (path: string) => {
        const workspace = workspaceId ?? searchParams.get('workspace');
        const search = workspace ? `?${new URLSearchParams({ workspace })}` : '';
        navigate({ pathname: path, search });
        onNavigate();
    };

    const handleKeys = (event: KeyboardEvent<HTMLInputElement>) => {
        if (event.nativeEvent.isComposing || !activeResult) return;
        if (event.key === 'ArrowDown' || event.key === 'ArrowUp') {
            event.preventDefault();
            const step = event.key === 'ArrowDown' ? 1 : -1;
            setHighlightedPath(results[(activeIndex + step + results.length) % results.length].path);
        } else if (event.key === 'Enter') {
            event.preventDefault();
            openResult(activeResult.path);
        }
    };

    let characterStatus = '';
    if (isLoading || (selected && directory.isPerforming && !directory.hasData)) characterStatus = search.loading;
    else if (selected && !directory.isAuthorized) characterStatus = search.unauthorized;
    else if (isFailed || (selected && !directory.isSuccess)) characterStatus = search.failed;
    else if (!selected) characterStatus = search.selectWorkspace;

    const count = new Intl.NumberFormat(locale, { useGrouping: false }).format(results.length);
    const resultStatus = results.length > 0
        ? (results.length === 1 ? search.oneResult : search.manyResults).replace('{count}', count)
        : !characterStatus && search.noMatches;

    return (
        <DialogContent>
            <TextField
                fullWidth
                autoFocus
                size='small'
                label={search.inputLabel}
                value={query}
                onChange={event => { setQuery(event.target.value); setHighlightedPath(undefined); }}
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
                {resultStatus}{' '}{characterStatus}
            </Typography>
            {results.length > 0 && (
                <List id={listId} role='listbox' aria-label={search.resultsLabel} disablePadding sx={{ maxHeight: 'min(45dvh, 24rem)', overflowY: 'auto' }}>
                    {results.map(({ path, label, detail }, index) => (
                        <ListItemButton
                            component='li'
                            role='option'
                            key={path}
                            id={`${listId}-${index}`}
                            tabIndex={-1}
                            aria-selected={index === activeIndex}
                            selected={index === activeIndex}
                            ref={index === activeIndex ? activeOption : undefined}
                            onMouseDown={event => event.preventDefault()}
                            onClick={() => openResult(path)}
                        >
                            <ListItemText primary={label} secondary={detail} />
                        </ListItemButton>
                    ))}
                </List>
            )}
        </DialogContent>
    );
};
