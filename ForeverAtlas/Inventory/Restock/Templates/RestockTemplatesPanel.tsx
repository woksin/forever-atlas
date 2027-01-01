// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Button } from '@cratis/components/Common';
import { Dropdown } from '@cratis/components/Dropdown';
import { FoldedSection } from '../../../Design/FoldedSection';
import type { SectionSign } from '../../../Design/fold';
import { QueryState } from '../../../Design/QueryState';
import type { CharacterNames } from '../../../Farming/useCharacterNames';
import { useItemNames } from '../../ItemCatalog/Listing/ItemLabel';
import { RestockTemplatesInWorkspace } from './Listing/Listing';
import { RestockTemplateEditor } from './RestockTemplateEditor';
import { restockTemplatesText } from './restockTemplatesText';
import '../../inventory.css';

export const RestockTemplatesPanel = ({ workspaceId, characters, choice, onChoose }: {
    workspaceId: Guid; characters: CharacterNames; choice: boolean | undefined; onChoose: (open: boolean) => void;
}) => {
    const text = useTranslation(restockTemplatesText);
    const [result] = RestockTemplatesInWorkspace.use({ workspaceId });
    const catalog = useItemNames(workspaceId);
    const [editorSign, setEditorSign] = useState<SectionSign>();
    const sign = !result.isAuthorized || (result.isReady && !result.isPerforming && !result.isSuccess) ? 'problem' : editorSign;
    const selectId = useId();
    const [editing, setEditing] = useState('');
    const templates = result.data.find(book => book.id.toString() === workspaceId.toString())?.templates ?? [];
    const template = templates.find(candidate => candidate.id.toString() === editing);
    const classes = [...new Set(characters.options.flatMap(character => character.class ? [character.class] : []))].sort();

    return (
        <FoldedSection title={text.title} level='h2' choice={choice} onChoose={onChoose} sign={sign}>
            <QueryState isReady={result.isReady} isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess}>
                <p className='inventory-body inventory-secondary'>{text.explanation}</p>
                <div className='inventory-form-row'>
                    <div className='inventory-field inventory-field--select'>
                        <label className='inventory-field__label' id={`${selectId}-label`} htmlFor={selectId}>{text.templates}</label>
                        <Dropdown<string | null> id={selectId} aria-labelledby={`${selectId}-label`}
                            placeholder={templates.length === 0 ? text.none : text.templates}
                            value={template?.id.toString() ?? null} onChange={value => { if (value != null) setEditing(value); }}
                            options={templates.map(row => ({ value: row.id.toString(), label: row.name }))} />
                    </div>
                    <Button size='small' variant='ghost' onClick={() => setEditing('new')} disabled={templates.length >= 30 || editing === 'new'}>{text.newTemplate}</Button>
                </div>
                <p className='inventory-body inventory-secondary'>{text.limits}</p>
                {(editing === 'new' || template) && <RestockTemplateEditor key={editing} workspaceId={workspaceId} template={template}
                    classes={classes} catalog={catalog} onSign={setEditorSign} onClose={() => setEditing('')} />}
            </QueryState>
        </FoldedSection>
    );
};
