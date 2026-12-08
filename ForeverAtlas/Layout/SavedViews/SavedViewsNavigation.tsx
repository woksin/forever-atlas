// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useRef, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Button, Checkbox, IconButton } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { MdDeleteOutline, MdEdit } from 'react-icons/md';
import { AtlasLink } from '../../Design/AtlasLink';
import { BulkCharacterSelect } from '../../Design/BulkEdit/BulkCharacterSelect';
import { BulkEditBar } from '../../Design/BulkEdit/BulkEditBar';
import { BulkEditDialog } from '../../Design/BulkEdit/BulkEditDialog';
import { BulkSelection, useBulkSelection } from '../../Design/BulkEdit/bulkEdit';
import { LabeledDropdown } from '../../Design/LabeledDropdown';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { DeleteSavedViewDialog } from './DeleteSavedViewDialog';
import { SavedViewLink } from './SavedViewLink';
import { SavedViewNameForm } from './SavedViewNameForm';
import { SavedViewPath } from './SavedViewPath';
import { savedViewsText } from './savedViewsText';
import { useSavedViews } from './SavedViewsProvider';
import './SavedViews.css';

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
        <li className='saved-views__row'>
            <div className='saved-views__line'>
                <Checkbox aria-label={fill(text.bulkSelect, { name: view.name })} checked={selection.has(view.id)} onChange={() => selection.toggle(view.id)} />
                {view.params ? (
                    <AtlasLink to={{ pathname: view.path, search: `?${new URLSearchParams(view.params)}` }}
                        onClick={onNavigate} className='saved-views__name saved-views__link'>
                        {view.name}
                    </AtlasLink>
                ) : (
                    <div className='saved-views__unavailable'>
                        <p className='saved-views__name'>{view.name}</p>
                        <div className='saved-views__reason'>{view.unavailable}</div>
                    </div>
                )}
                <IconButton ref={renameButton} size='small' variant='ghost' aria-label={fill(text.rename, { name: view.name })} aria-expanded={renaming}
                    onClick={() => setRenaming(open => !open)} icon={<MdEdit size={16} aria-hidden='true' />} />
                <IconButton size='small' variant='ghost' aria-label={fill(text.delete, { name: view.name })} aria-haspopup='dialog'
                    onClick={() => setDeleting(true)} icon={<MdDeleteOutline size={16} aria-hidden='true' />} />
            </div>
            {renaming && <SavedViewNameForm initialName={view.name} onSave={name => rename(view.id, name)} onClose={closeRename} />}
            {deleting && <DeleteSavedViewDialog name={view.name} onDelete={() => remove(view.id)} onClose={() => setDeleting(false)} />}
        </li>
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
        <ul className='saved-views__list' aria-label={text.title}>
            <li className='saved-views__heading'>{text.title}</li>
            {links.map(view => <SavedViewRow key={`${workspaceId}:${view.id}`} view={view} onNavigate={onNavigate} selection={selection} />)}
            <li className='saved-views__footer'>
                {canUndo && <Button size='small' variant='ghost' onClick={() => setUndoError(!undo())} label={text.undo} />}
                {undoError && <div role='alert' className='saved-views__error'>
                    <Message severity='error' text={text.undoFailed} live={false} />
                    <Button size='small' variant='ghost' onClick={() => setUndoError(false)} label={text.dismiss} />
                </div>}
                <BulkEditBar count={selected.length} selection={selection} shown={links.map(view => view.id)}>
                    <Button size='small' variant='outline' aria-haspopup='dialog' onClick={() => setAction('delete')} label={text.bulkDelete} />
                    <Button size='small' variant='outline' aria-haspopup='dialog' disabled={selected.every(view => view.path === SavedViewPath.Market)} onClick={() => setAction('scope')} label={text.scope} />
                </BulkEditBar>
            </li>
            {action && (
                <BulkEditDialog title={action === 'delete' ? text.bulkDeleteTitle : text.scope} undoable undoHint={text.undoHint}
                    ready={action === 'delete' || wholeWorkspace || target.length > 0} onApply={apply} rows={preview} onClose={applied => {
                        setAction(undefined);
                        if (applied) selection.clear();
                    }}>
                    {action === 'scope' && <>
                        <LabeledDropdown label={text.scope} value={wholeWorkspace ? 'workspace' : 'character'}
                            onChange={next => setWholeWorkspace(next === 'workspace')}
                            options={[{ value: 'workspace', label: text.scopeWorkspace }, { value: 'character', label: text.scopeCharacter }]} />
                        {!wholeWorkspace && <BulkCharacterSelect characters={characters} value={target} onChange={setTarget} />}
                    </>}
                </BulkEditDialog>
            )}
        </ul>
    );
};
