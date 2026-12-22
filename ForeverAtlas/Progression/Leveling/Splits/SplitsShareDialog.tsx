// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { DialogButtons } from '@cratis/arc.react/dialogs';
import { Checkbox } from '@cratis/components/Common';
import { Dialog, DialogInitialFocus } from '@cratis/components/Dialogs';
import { Message } from '@cratis/components/Display';
import { LabeledDropdown } from '../../../Design/LabeledDropdown';
import { LabeledTextInput } from '../../../Design/LabeledTextInput';
import { ExportAudience, ShareableTextPreview } from '../../../Exporting/ExportNotice';
import type { CharacterPlayedTimeRow } from '../PlayedTime';
import { levelSplitsText } from './levelSplitsText';
import { buildSplitsDocument, classToken, defaultNickname, fitsSplitsText, maxNicknameLength } from './splitsFile';

const saveSplits = (text: string) => {
    const url = URL.createObjectURL(new Blob([text], { type: 'application/json;charset=utf-8' }));
    const link = document.createElement('a');
    link.href = url;
    link.download = 'forever-atlas-level-splits.json';
    document.body.append(link);
    try {
        link.click();
    } finally {
        link.remove();
        window.setTimeout(() => URL.revokeObjectURL(url), 1000);
    }
};

type ExportSource = Pick<CharacterPlayedTimeRow, 'id' | 'name' | 'timeline'> & { ruleset?: string; class?: string };
interface Props { sources: readonly ExportSource[]; onClose: () => void }

export const SplitsShareDialog = ({ sources, onClose }: Props) => {
    const { sharing: text } = useTranslation(levelSplitsText);
    const [selected, setSelected] = useState(() => sources[0]?.id.toString());
    const [nickname, setNickname] = useState(defaultNickname);
    const [includeClass, setIncludeClass] = useState(false);
    const [saveFailed, setSaveFailed] = useState(false);
    const source = sources.find(row => row.id.toString() === selected) ?? sources[0];
    const splits = source && buildSplitsDocument(source, nickname, includeClass);
    const json = splits && JSON.stringify(splits, null, 2);
    const preview = json && fitsSplitsText(json) ? json : splits && JSON.stringify(splits);
    const canSave = preview !== undefined && fitsSplitsText(preview);
    const error = !splits ? text.invalidExport : !canSave ? text.tooLarge : saveFailed ? text.saveFailed : undefined;

    const download = () => {
        if (!canSave) return false;
        try {
            saveSplits(preview);
            onClose();
            return true;
        } catch {
            setSaveFailed(true);
            return false;
        }
    };

    return <Dialog title={text.export} width='min(46rem, 96vw)' buttons={DialogButtons.OkCancel}
        initialFocus={DialogInitialFocus.Content} isValid={canSave}
        okLabel={text.download} cancelLabel={text.cancel} closeAriaLabel={text.cancel}
        onConfirm={download} onCancel={() => { onClose(); return true; }} onClose={onClose}>
        <div className='progression-stack progression-stack--compact' data-export-audience={ExportAudience.Shareable}>
            <p className='progression-text'>{text.previewNote}</p>
            <LabeledDropdown label={text.character} value={source?.id.toString() ?? ''} options={sources.map(({ id, name }) => ({ value: id.toString(), label: name }))}
                onChange={value => { setSelected(value); setIncludeClass(false); setSaveFailed(false); }} />
            <LabeledTextInput label={text.nickname} help={text.nicknameHelp} value={nickname} maxLength={maxNicknameLength * 2}
                onChange={value => { setNickname(value); setSaveFailed(false); }} />
            {source && classToken(source.class) && <Checkbox label={text.includeClass} checked={includeClass}
                onChange={checked => { setIncludeClass(checked); setSaveFailed(false); }} />}
            {canSave && <ShareableTextPreview value={preview} />}
            {error && <div role='alert'><Message severity='error' text={error} live={false} /></div>}
        </div>
    </Dialog>;
};
