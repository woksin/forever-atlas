// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId, useState } from 'react';
import { Button, Radio } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { Guid } from '@cratis/fundamentals';
import { useTranslation } from '@cratis/arc.react';
import { DialogButtons, DialogResult, useConfirmationDialog } from '@cratis/arc.react/dialogs';
import { MatrixProfession, MatrixRecipe } from '../../Matrix/Overview/Overview';
import { RecipeBandsForCharacter } from '../../Recipes/Bands/Bands';
import { QueryState } from '../../../Design/QueryState';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { specializationsText } from '../specializationsText';
import '../../professionsLayout.css';

type DropTarget = 'profession' | 'specialization';

const catalogKey = (key: string) => {
    const normalized = key.trim().toLowerCase();
    return /^legacy:(alchemy|enchanting|leatherworking|tailoring)$/.test(normalized) ? normalized.slice(7) : normalized;
};

const Review = ({ workspaceId, characterId, profession, recipes, onClose }: { workspaceId: Guid; characterId: Guid; profession: MatrixProfession; recipes: MatrixRecipe[]; onClose: () => void }) => {
    const { review: text } = useTranslation(specializationsText);
    const format = useMessageFormat();
    const scopeId = useId();
    const [target, setTarget] = useState<DropTarget>('profession');
    const [acknowledged, setAcknowledged] = useState(false);
    const [confirm] = useConfirmationDialog();
    const [bands] = RecipeBandsForCharacter.use({ workspaceId, characterId });
    const scan = bands.isReady && bands.hasData ? bands.data[0]?.scans.find(row => catalogKey(row.professionKey) === profession.professionKey) : undefined;
    const knownNames = [...new Set(recipes.filter(recipe => recipe.isKnown).map(recipe => recipe.recipeName))];
    const acknowledge = async () => {
        const answer = await confirm(text.title, `${text.caution} ${text.investment}`, DialogButtons.YesNo);
        if (answer === DialogResult.Yes) setAcknowledged(true);
    };

    return (
        <div className='professions-stack'>
            <h3 className='professions-heading'>{text.title}</h3>
            <div>
                <div id={scopeId}>{text.scope}</div>
                <div role='radiogroup' aria-labelledby={scopeId}>
                    <Radio name={scopeId} value='profession' label={text.profession} checked={target === 'profession'} onChange={() => { setTarget('profession'); setAcknowledged(false); }} />
                    <Radio name={scopeId} value='specialization' label={text.specialization} checked={target === 'specialization'} onChange={() => { setTarget('specialization'); setAcknowledged(false); }} />
                </div>
            </div>
            <div role='alert'><Message severity='warn' live={false}>{text.caution} {text.investment}</Message></div>
            {profession.isSkillKnown && <p className='professions-text professions-text--body'>{format.fill(text.skill, { skill: profession.skill })}</p>}
            <QueryState isReady={bands.isReady} isPerforming={bands.isPerforming} hasData={bands.hasData} isAuthorized={bands.isAuthorized} isSuccess={bands.isSuccess}>
                <p className='professions-text professions-text--body'>{scan ? format.fill(text.band, { date: format.dateTime(scan.observedAt), skill: scan.skill }) : text.unknownBand}</p>
            </QueryState>
            {knownNames.length > 0 ? (
                <details>
                    <summary className='professions-text professions-text--body'>{text.recipes}</summary>
                    <ul className='professions-list--scroll'>
                        {knownNames.map(name => <li key={name}>{name}</li>)}
                    </ul>
                </details>
            ) : <p className='professions-text professions-text--body'>{text.noRecipes}</p>}
            {acknowledged && <div role='alert'><Message severity='info' live={false}>{target === 'profession' ? text.professionAdvice : text.specializationAdvice} {text.nothingChanged}</Message></div>}
            <div className='professions-row'>
                {!acknowledged && <Button variant='outline' onClick={() => { void acknowledge(); }}>{text.confirm}</Button>}
                <Button variant='ghost' onClick={onClose}>{text.close}</Button>
            </div>
        </div>
    );
};

export const UnlearnReview = ({ workspaceId, characterId, profession, recipes }: { workspaceId: Guid; characterId: Guid; profession: MatrixProfession; recipes: MatrixRecipe[] }) => {
    const { review: text } = useTranslation(specializationsText);
    const [open, setOpen] = useState(false);
    return open ? <Review workspaceId={workspaceId} characterId={characterId} profession={profession} recipes={recipes} onClose={() => setOpen(false)} />
        : <div><Button variant='outline' onClick={() => setOpen(true)}>{text.open}</Button></div>;
};
