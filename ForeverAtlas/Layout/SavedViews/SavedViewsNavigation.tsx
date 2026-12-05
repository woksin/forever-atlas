// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useRef, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Box, Button, Checkbox, IconButton, List, ListItemButton, Typography } from '@mui/material';
import { MdDeleteOutline, MdEdit } from 'react-icons/md';
import { Link as RouterLink } from 'react-router-dom';
import { BulkEditBar } from '../../Design/BulkEdit/BulkEditBar';
import { BulkEditDialog } from '../../Design/BulkEdit/BulkEditDialog';
import { BulkSelection, useBulkSelection } from '../../Design/BulkEdit/bulkEdit';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { DeleteSavedViewDialog } from './DeleteSavedViewDialog';
import { SavedViewLink } from './SavedViewLink';
import { SavedViewNameForm } from './SavedViewNameForm';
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
    const { workspaceId, links, removeMany } = useSavedViews();
    const selection = useBulkSelection();
    const [deleting, setDeleting] = useState(false);
    if (links.length === 0) return null;
    // A view deleted in another tab is no longer listed, so it is no longer counted or previewed.
    const selected = links.filter(view => selection.has(view.id));
    // Saved views are kept in this browser only: one write removes them all, and there is no event to undo.
    const apply = async () => removeMany(selected.map(view => view.id))
        ? { applied: selected.length, total: selected.length, correlationIds: [] }
        : { applied: 0, total: selected.length, correlationIds: [], failedLabel: selected[0]?.name, error: text.deleteFailed };
    return (
        <List disablePadding aria-label={text.title}>
            <Typography component='li' variant='overline' color='text.secondary' sx={{ px: 1, listStyleType: 'none' }}>{text.title}</Typography>
            {links.map(view => <SavedViewRow key={`${workspaceId}:${view.id}`} view={view} onNavigate={onNavigate} selection={selection} />)}
            {selected.length > 0 && (
                <Box component='li' sx={{ px: 0.5, py: 0.5, listStyleType: 'none' }}>
                    <BulkEditBar count={selected.length} onClear={selection.clear}>
                        <Button size='small' variant='outlined' aria-haspopup='dialog' onClick={() => setDeleting(true)}>{text.bulkDelete}</Button>
                    </BulkEditBar>
                </Box>
            )}
            {deleting && (
                <BulkEditDialog title={text.bulkDeleteTitle} undoable={false} onApply={apply}
                    rows={selected.map(view => ({ key: view.id, label: view.name, before: text.bulkSaved, after: text.bulkDeleted }))}
                    onClose={applied => {
                        setDeleting(false);
                        if (applied) selection.clear();
                    }} />
            )}
        </List>
    );
};
