// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { type FormEvent, useEffect, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Button } from '@cratis/components/Common';
import { Message, Tag } from '@cratis/components/Display';
import { isUnsavedDraft, type SectionSign } from '../../../../Design/fold';
import { SectionSignTag } from '../../../../Design/SectionSignTag';
import { idleFeedback, performCommand } from '../../../../Design/Commands/commandFeedback';
import { GearTargetHorizon } from '../GearTargetHorizon';
import { gearTargetText } from '../gearTargetText';
import type { GearTargetRow } from '../ReadingBoard/ReadingBoard';
import { SetGearTargetHorizon } from './Horizon';

const horizonLabels = (text: { horizons: { final: string; untilNextTier: string; stopgap: string } }) => ({
    [GearTargetHorizon.final]: text.horizons.final,
    [GearTargetHorizon.untilNextTier]: text.horizons.untilNextTier,
    [GearTargetHorizon.stopgap]: text.horizons.stopgap,
});

export const GearTargetDetails = ({ target }: { target: GearTargetRow }) => {
    const text = useTranslation(gearTargetText);
    return target.horizon == null ? null : <Tag value={horizonLabels(text)[target.horizon]} severity='secondary' />;
};

export const GearTargetDetailsEditor = ({ target, disabled, onSignChange }: { target: GearTargetRow; disabled: boolean; onSignChange?: (sign: SectionSign) => void }) => {
    const text = useTranslation(gearTargetText);
    const [sign, setSign] = useState<SectionSign>();
    useEffect(() => onSignChange?.(sign), [onSignChange, sign]);
    return <div className='gear-stack gear-stack--tight'>
        {target.sourceNote && <p className='gear-text'>{target.sourceNote}</p>}
        {target.guideLink && <p className='gear-text'><a href={target.guideLink} target='_blank' rel='noopener noreferrer'>{text.openGuide}</a></p>}
        <details>
            <summary>{text.editDetails}<SectionSignTag sign={sign} /></summary>
            <DetailsForm key={JSON.stringify([target.horizon, target.sourceNote, target.guideLink])} target={target} disabled={disabled} onSignChange={setSign} />
        </details>
    </div>;
};

const DetailsForm = ({ target, disabled, onSignChange }: { target: GearTargetRow; disabled: boolean; onSignChange?: (sign: SectionSign) => void }) => {
    const text = useTranslation(gearTargetText);
    const [command] = SetGearTargetHorizon.use();
    const [feedback] = useState(idleFeedback);
    const [busy, setBusy] = useState(false);
    const [failed, setFailed] = useState(false);
    const [horizon, setHorizon] = useState(target.horizon?.toString() ?? '');
    const [note, setNote] = useState(target.sourceNote ?? '');
    const [link, setLink] = useState(target.guideLink ?? '');
    const unsaved = isUnsavedDraft([horizon, note, link], [[target.horizon?.toString() ?? '', target.sourceNote ?? '', target.guideLink ?? '']]);
    const sign = failed ? 'problem' : unsaved ? 'unsaved' : undefined;
    useEffect(() => onSignChange?.(sign), [onSignChange, sign]);
    const save = async (event: FormEvent) => {
        event.preventDefault();
        if (feedback.busy) return;
        setBusy(true);
        setFailed(false);
        const accepted = await performCommand(feedback, () => {
            command.workspaceId = target.workspaceId;
            command.characterId = target.characterId;
            command.slot = target.slot;
            command.itemId = target.itemId;
            command.horizon = horizon ? Number(horizon) as GearTargetHorizon : undefined;
            command.sourceNote = note.trim() || undefined;
            command.guideLink = link.trim() || undefined;
            return command.execute();
        }, text.detailsFailed);
        setFailed(!accepted);
        setBusy(false);
    };

    const locked = disabled || busy;
    return <form className='gear-stack gear-stack--tight' onSubmit={save}>
        <label className='gear-row'>{text.horizon}
            <select value={horizon} onChange={event => setHorizon(event.target.value)} disabled={locked}>
                <option value=''>{text.noHorizon}</option>
                {Object.entries(horizonLabels(text)).map(([value, label]) => <option key={value} value={value}>{label}</option>)}
            </select>
        </label>
        <label className='gear-field'>{text.sourceNote}
            <input type='text' value={note} maxLength={80} onChange={event => setNote(event.target.value)} disabled={locked} />
        </label>
        <label className='gear-field'>{text.guideLink}
            <input type='url' value={link} maxLength={300} onChange={event => setLink(event.target.value)} disabled={locked} />
        </label>
        <Button type='submit' size='small' disabled={locked}>{text.saveDetails}</Button>
        {failed && <Message severity='error' text={text.detailsFailed} />}
    </form>;
};
