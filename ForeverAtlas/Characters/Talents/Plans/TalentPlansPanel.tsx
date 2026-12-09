// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { DialogButtons } from '@cratis/arc.react/dialogs';
import { Button, Surface, TextInput } from '@cratis/components/Common';
import { Dialog, DialogInitialFocus } from '@cratis/components/Dialogs';
import { Message, Tag } from '@cratis/components/Display';
import { Guid } from '@cratis/fundamentals';
import { QueryState } from '../../../Design/QueryState';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { DeleteTalentBuild } from '../DeletingBuild/DeletingBuild';
import { TalentsForCharacter } from '../Observing/Observing';
import { RenameTalentBuild } from '../RenamingBuild/RenamingBuild';
import { SaveTalentBuild } from '../SavingBuild/SavingBuild';
import { SetTalentBuildTarget } from '../SettingTarget/SettingTarget';
import { TalentPlansForCharacter } from './Plans';
import { TalentPlansViewModel } from './TalentPlansViewModel';
import type { PlannedTalent } from './planTypes';
import { TalentBuildEditor } from './TalentBuildEditor';
import { TalentPlanDiff } from './TalentPlanDiff';
import { observedRanks } from './talentPlanComparison';
import { talentPlansText } from './talentPlansText';
import './talents.css';

const maximumBuilds = 12;

interface Props { workspaceId: Guid; characterId: Guid; level?: number }

export const TalentPlansPanel = withViewModel<TalentPlansViewModel, Props>(TalentPlansViewModel, ({ viewModel: panel, props: { workspaceId, characterId, level } }) => {
    const text = useTranslation(talentPlansText);
    const format = useMessageFormat();
    const nameId = useId();
    const ids = { workspaceId, characterId };
    const [plans] = TalentPlansForCharacter.use(ids);
    const [talents] = TalentsForCharacter.use({ characterId });
    const saveCommand = SaveTalentBuild.use();
    const renameCommand = RenameTalentBuild.use();
    const removeCommand = DeleteTalentBuild.use();
    const targetCommand = SetTalentBuildTarget.use();
    const { editing, name, busy, errors: refusals } = panel;
    const state = plans.data?.[0];
    const builds = state?.builds ?? [];
    const target = builds.find(build => String(build.id) === String(state?.targetBuildId));
    const full = builds.length >= maximumBuilds;
    const snapshot = talents.data?.[0];
    const observed = observedRanks(snapshot);
    const close = () => panel.close();
    const saveRanks = (buildName: string, ranks: PlannedTalent[]) => panel.saveRanks(ids, saveCommand, buildName, ranks, text.failed);
    const renameBuild = (buildId: Guid) => panel.renameBuild(ids, renameCommand, buildId, text.failed);
    const removeBuild = (buildId: Guid) => panel.removeBuild(ids, removeCommand, buildId, text.failed);
    const toggleTarget = (buildId?: Guid) => panel.toggleTarget(ids, targetCommand, buildId, text.failed);
    const errors = refusals.map(error => <div key={error} role='alert'><Message severity='error' live={false} text={error} /></div>);
    const addBuild = () => panel.addBuild();

    return <Surface as='section' className='talents__panel'>
        <h2 className='talents__title'>{text.title}</h2>
        <QueryState {...plans} hasData={plans.hasData}>
            {builds.length === 0 && <p className='talents__text'>{text.empty}</p>}
            <div><Button variant='outline' onClick={addBuild} disabled={!observed.length || full || busy} label={text.create} /></div>
            {full && <p className='talents__text talents__text--secondary'>{format.fill(text.limit, { count: maximumBuilds })}</p>}
            {observed.length === 0 && <p className='talents__text talents__text--secondary'>{text.noRows}</p>}
            {builds.map(build => <div key={String(build.id)} className='talents__build'>
                <span className='talents__subtitle'>{build.name}</span>
                {build === target && <Tag severity='secondary' value={text.target} />}
                <Button size='small' variant='ghost' onClick={() => void toggleTarget(build === target ? undefined : build.id)} disabled={busy}
                    label={build === target ? text.clearTarget : text.setTarget} />
                <Button size='small' variant='ghost' onClick={() => panel.edit({ kind: 'ranks', build })} disabled={busy} label={text.edit} />
                <Button size='small' variant='ghost' onClick={() => panel.edit({ kind: 'rename', build })} disabled={busy} label={text.rename} />
                <Button size='small' variant='ghost' tone='critical' onClick={() => panel.edit({ kind: 'delete', build })} disabled={busy} label={text.delete} />
            </div>)}
            <TalentPlanDiff level={level} snapshot={snapshot} target={target} />
        </QueryState>
        {!editing && errors}
        {editing?.kind === 'delete' && <Dialog title={text.delete} buttons={DialogButtons.OkCancel} okLabel={text.delete} cancelLabel={text.cancel}
            initialFocus={DialogInitialFocus.Cancel} isBusy={busy} dismissable={!busy} onClose={close}
            onCancel={() => { close(); return !busy; }} onConfirm={() => removeBuild(editing.build.id)}>
            <div className='talents__grid'>
                <p className='talents__text'>{format.fill(text.confirmDelete, { name: editing.build.name })}</p>
                {errors}
            </div>
        </Dialog>}
        {editing && editing.kind !== 'delete' && <Dialog title={editing.kind === 'new' ? text.create : editing.kind === 'ranks' ? text.edit : text.rename}
            initialFocus={DialogInitialFocus.Content} isBusy={busy} dismissable={!busy} onClose={close}
            buttons={<>
                <Button variant='ghost' onClick={close} disabled={busy} label={text.cancel} />
            </>}>
            <div className='talents__grid'>
                {editing.kind === 'new' && <TalentBuildEditor observed={observed} busy={busy} onSave={(n, ranks) => void saveRanks(n, ranks)} />}
                {editing.kind === 'ranks' && <TalentBuildEditor build={editing.build} observed={observed} busy={busy} onSave={(n, ranks) => void saveRanks(n, ranks)} />}
                {editing.kind === 'rename' && <form className='talents__grid' onSubmit={event => { event.preventDefault(); if (!busy) void renameBuild(editing.build.id); }}>
                    <div className='talents__field'>
                        <label htmlFor={nameId}>{text.name}</label>
                        <TextInput id={nameId} autoFocus required value={name} maxLength={80} onChange={value => panel.setName(value)} />
                    </div>
                    <div><Button type='submit' disabled={!name.trim() || busy} label={text.save} /></div>
                </form>}
                {errors}
            </div>
        </Dialog>}
    </Surface>;});
