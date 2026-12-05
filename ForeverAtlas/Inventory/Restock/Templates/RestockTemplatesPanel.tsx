// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Button, MenuItem, Stack, TextField, Typography } from '@mui/material';
import { Panel } from '../../../Design/Planning';
import { QueryState } from '../../../Design/QueryState';
import type { CharacterNames } from '../../../Farming/useCharacterNames';
import { useItemNames } from '../../ItemCatalog/Listing/ItemLabel';
import { RestockTemplatesInWorkspace } from './Listing/Listing';
import { RestockTemplateEditor } from './RestockTemplateEditor';
import { restockTemplatesText } from './restockTemplatesText';

export const RestockTemplatesPanel = ({ workspaceId, characters }: { workspaceId: Guid; characters: CharacterNames }) => {
    const text = useTranslation(restockTemplatesText);
    const [result] = RestockTemplatesInWorkspace.use({ workspaceId });
    const catalog = useItemNames(workspaceId);
    const [editing, setEditing] = useState('');
    const templates = result.data.find(book => book.id.toString() === workspaceId.toString())?.templates ?? [];
    const template = templates.find(candidate => candidate.id.toString() === editing);
    const classes = [...new Set(characters.options.flatMap(character => character.class ? [character.class] : []))].sort();

    return (
        <Panel title={text.title}>
            <QueryState isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess}>
                <Typography variant='body2' color='text.secondary'>{text.explanation}</Typography>
                <Stack direction={{ xs: 'column', sm: 'row' }} spacing={1}>
                    <TextField select size='small' label={text.templates} value={template?.id.toString() ?? ''}
                        onChange={event => setEditing(event.target.value)} sx={{ minWidth: 200 }}>
                        <MenuItem value='' disabled>{templates.length === 0 ? text.none : text.templates}</MenuItem>
                        {templates.map(row => <MenuItem key={row.id.toString()} value={row.id.toString()}>{row.name}</MenuItem>)}
                    </TextField>
                    <Button size='small' onClick={() => setEditing('new')} disabled={templates.length >= 30 || editing === 'new'}>{text.newTemplate}</Button>
                </Stack>
                <Typography variant='body2' color='text.secondary'>{text.limits}</Typography>
                {(editing === 'new' || template) && <RestockTemplateEditor key={editing} workspaceId={workspaceId} template={template}
                    classes={classes} catalog={catalog} onClose={() => setEditing('')} />}
            </QueryState>
        </Panel>
    );
};
