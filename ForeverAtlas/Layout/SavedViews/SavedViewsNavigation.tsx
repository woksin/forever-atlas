// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useRef, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Alert, Box, Button, Checkbox, IconButton, List, ListItemButton, MenuItem, TextField, Typography } from '@mui/material';
import { MdDeleteOutline, MdEdit } from 'react-icons/md';
import { Link as RouterLink } from 'react-router-dom';
import { BulkCharacterSelect } from '../../Design/BulkEdit/BulkCharacterSelect';
import { BulkEditBar } from '../../Design/BulkEdit/BulkEditBar';
import { BulkEditDialog } from '../../Design/BulkEdit/BulkEditDialog';
import { BulkSelection, useBulkSelection } from '../../Design/BulkEdit/bulkEdit';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { DeleteSavedViewDialog } from './DeleteSavedViewDialog';
import { SavedViewLink } from './SavedViewLink';
import { SavedViewNameForm } from './SavedViewNameForm';
import { SavedViewPath } from './SavedViewPath';
import { savedViewsText } from './savedViewsText';
import { useSavedViews } from './SavedViewsProvider';

const nameSx = { minWidth: 0, overflowWrap: 'anywhere', fontSize: 13 } as const;

const SavedViewRow = ({ view, onNavigate, selection }: { view: SavedViewLink; onNavigate?: () => void; selection: BulkSelection }) => {
    const text = useTranslation(savedViewsText);
    const { fill } = useMessageFormat();
    const { rename, remove } = useSavedViews();
    const [renaming, setRenaming] = useState(false);
    const [deleting, setDeleting] = useState(false);
    const renameButton = useRef<HTMLButtonElement>(null);
    const closeRename = () => {
        setRenaming(false);
        renameButton.current?.focus();
    };

    return (
        <Box component='li' sx={{ px: 0.5, py: 0.25 }}>
            <Box sx={{ display: 'flex', alignItems: 'center' }}>
                <Checkbox size='small' sx={{ p: 0.25 }} checked={selection.has(view.id)} onChange={() => selection.toggle(view.id)}
                    slotProps={{ input: { 'aria-label': fill(text.bulkSelect, { name: view.name }) } }} />
                {view.params ? (
                    <ListItemButton component={RouterLink} to={{ pathname: view.path, search: `?${new URLSearchParams(view.params)}` }}
                        onClick={onNavigate} sx={{ borderRadius: '7px', px: 1, ...nameSx }}>
                        {view.name}
                    </ListItemButton>
                ) : (
                    <Box sx={{ flex: 1, minWidth: 0, px: 1 }}>
                        <Typography sx={nameSx}>{view.name}</Typography>
                        <Typography component='div' color='text.secondary' variant='caption'>{view.unavailable}</Typography>
                    </Box>
                )}
                <IconButton ref={renameButton} size='small' aria-label={fill(text.rename, { name: view.name })} aria-expanded={renaming} onClick={() => setRenaming(open => !open)}>
                    <MdEdit size={16} aria-hidden='true' />
                </IconButton>
                <IconButton size='small' aria-label={fill(text.delete, { name: view.name })} aria-haspopup='dialog' onClick={() => setDeleting(true)}>
                    <MdDeleteOutline size={16} aria-hidden='true' />
                </IconButton>
            </Box>
            {renaming && <SavedViewNameForm initialName={view.name} onSave={name => rename(view.id, name)} onClose={closeRename} />}
            {deleting && <DeleteSavedViewDialog name={view.name} onDelete={() => remove(view.id)} onClose={() => setDeleting(false)} />}
        </Box>
    );
};

export const SavedViewsNavigation = ({ onNavigate }: { onNavigate?: () => void }) => {
    const text = useTranslation(savedViewsText);
    const { workspaceId, links, characters, removeMany, changeScope, canUndo, undo } = useSavedViews();
    const selection = useBulkSelection();
    const [action, setAction] = useState<'delete' | 'scope'>();
    const [target, setTarget] = useState<string[]>([]);
    const [wholeWorkspace, setWholeWorkspace] = useState(true);
    const [undoError, setUndoError] = useState(false);
    if (links.length === 0 && !canUndo && !undoError) return null;
    const selected = links.filter(view => selection.has(view.id));
    const characterLabel = (id?: string) => id ? characters.nameOf(id) : text.scopeWorkspace;
    const scope = wholeWorkspace ? undefined : target[0];
    const preview = selected.map(view => {
        if (action === 'delete') return { key: view.id, label: view.name, before: text.bulkSaved, after: text.bulkDeleted };
        if (view.path === SavedViewPath.Market) return { key: view.id, label: view.name, before: text.scopeWorkspace, after: text.scopeWorkspace,
            skip: text.scopeUnsupported };
        const character = new URLSearchParams(view.query).get('character') ?? undefined;
        return { key: view.id, label: view.name, before: characterLabel(character), after: characterLabel(scope),
            skip: character === scope ? text.scopeSame : undefined };
    });
    const apply = async () => {
        const ids = preview.filter(row => !row.skip).map(row => row.key);
        const saved = action === 'delete' ? removeMany(ids) : changeScope(ids, scope);
        return saved ? {} : { error: text.saveFailed };
    };
    return (
        <List disablePadding aria-label={text.title}>
            <Typography component='li' variant='overline' color='text.secondary' sx={{ px: 1, listStyleType: 'none' }}>{text.title}</Typography>
            {links.map(view => <SavedViewRow key={`${workspaceId}:${view.id}`} view={view} onNavigate={onNavigate} selection={selection} />)}
            <Box component='li' sx={{ px: 0.5, py: 0.5, listStyleType: 'none' }}>
                {canUndo && <Button size='small' onClick={() => setUndoError(!undo())}>{text.undo}</Button>}
                {undoError && <Alert severity='error' onClose={() => setUndoError(false)}>{text.undoFailed}</Alert>}
                <BulkEditBar count={selected.length} selection={selection} shown={links.map(view => view.id)}>
                    <Button size='small' variant='outlined' aria-haspopup='dialog' onClick={() => setAction('delete')}>{text.bulkDelete}</Button>
                    <Button size='small' variant='outlined' aria-haspopup='dialog' disabled={selected.every(view => view.path === SavedViewPath.Market)} onClick={() => setAction('scope')}>{text.scope}</Button>
                </BulkEditBar>
            </Box>
            {action && (
                <BulkEditDialog title={action === 'delete' ? text.bulkDeleteTitle : text.scope} undoable undoHint={text.undoHint}
                    ready={action === 'delete' || wholeWorkspace || target.length > 0} onApply={apply} rows={preview} onClose={applied => {
                        setAction(undefined);
                        if (applied) selection.clear();
                    }}>
                    {action === 'scope' && <>
                        <TextField select size='small' label={text.scope} value={wholeWorkspace ? 'workspace' : 'character'}
                            onChange={event => setWholeWorkspace(event.target.value === 'workspace')}>
                            <MenuItem value='workspace'>{text.scopeWorkspace}</MenuItem>
                            <MenuItem value='character'>{text.scopeCharacter}</MenuItem>
                        </TextField>
                        {!wholeWorkspace && <BulkCharacterSelect characters={characters} value={target} onChange={setTarget} />}
                    </>}
                </BulkEditDialog>
            )}
        </List>
    );
};
