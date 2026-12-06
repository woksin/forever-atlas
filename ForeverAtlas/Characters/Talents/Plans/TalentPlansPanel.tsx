// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Alert, Box, Button, Chip, Dialog, DialogActions, DialogContent, DialogTitle, Paper, TextField, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { QueryState } from '../../../Design/QueryState';
import { useCommandRunner } from '../../../Design/useCommandRunner';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { DeleteTalentBuild } from '../DeletingBuild/DeletingBuild';
import { TalentsForCharacter } from '../Observing/TalentsQuery';
import { RenameTalentBuild } from '../RenamingBuild/RenamingBuild';
import { SaveTalentBuild } from '../SavingBuild/SavingBuild';
import { SetTalentBuildTarget } from '../SettingTarget/SettingTarget';
import { TalentPlansForCharacter } from './Plans';
import type { PlannedTalent, TalentBuild } from './planTypes';
import { TalentBuildEditor } from './TalentBuildEditor';
import { TalentPlanDiff } from './TalentPlanDiff';
import { observedRanks } from './talentPlanComparison';
import { talentPlansText } from './talentPlansText';

const maximumBuilds = 12;

interface Props { workspaceId: Guid; characterId: Guid; level?: number }
type Editing = { kind: 'new' } | { kind: 'ranks' | 'rename' | 'delete'; build: TalentBuild };

export const TalentPlansPanel = ({ workspaceId, characterId, level }: Props) => {
    const text = useTranslation(talentPlansText);
    const format = useMessageFormat();
    const ids = { workspaceId, characterId };
    const [plans] = TalentPlansForCharacter.use(ids);
    const [talents] = TalentsForCharacter.use({ characterId });
    const [save, setSave] = SaveTalentBuild.use();
    const [rename, setRename] = RenameTalentBuild.use();
    const [remove, setRemove] = DeleteTalentBuild.use();
    const [setTarget, setTargetValues] = SetTalentBuildTarget.use();
    const runner = useCommandRunner(text.failed);
    const [editing, setEditing] = useState<Editing>();
    const [name, setName] = useState('');
    const [newId, setNewId] = useState<Guid>();
    const state = plans.data?.[0];
    const builds = state?.builds ?? [];
    const target = builds.find(build => String(build.id) === String(state?.targetBuildId));
    const full = builds.length >= maximumBuilds;
    const snapshot = talents.data?.[0];
    const observed = observedRanks(snapshot);
    const close = () => { if (!runner.busy) setEditing(undefined); };
    const saveRanks = async (buildName: string, ranks: PlannedTalent[]) => {
        if (!editing) return;
        const buildId = editing.kind === 'new' ? newId : editing.build.id;
        if (!buildId) return;
        setSave({ ...ids, buildId, newBuildName: editing.kind === 'new' ? buildName : undefined, talents: ranks });
        if (await runner.run(() => save.execute())) setEditing(undefined);
    };
    const renameBuild = async (buildId: Guid) => {
        if (!name.trim()) return;
        setRename({ ...ids, buildId, name: name.trim() });
        if (await runner.run(() => rename.execute())) setEditing(undefined);
    };
    const removeBuild = async (buildId: Guid) => {
        setRemove({ ...ids, buildId });
        if (await runner.run(() => remove.execute())) setEditing(undefined);
    };
    const toggleTarget = async (buildId?: Guid) => {
        setTargetValues({ ...ids, buildId });
        await runner.run(() => setTarget.execute());
    };
    const errors = runner.errors.map(error => <Alert key={error} severity='error'>{error}</Alert>);
    const addBuild = () => { setNewId(Guid.create()); setEditing({ kind: 'new' }); };

    return <Paper component='section' variant='outlined' sx={{ p: 2, display: 'grid', gap: 1 }}>
        <Typography component='h2' variant='h6'>{text.title}</Typography>
        <QueryState {...plans}>
            {builds.length === 0 && <Typography variant='body2'>{text.empty}</Typography>}
            <Box><Button variant='outlined' onClick={addBuild} disabled={!observed.length || full || runner.busy}>{text.create}</Button></Box>
            {full && <Typography variant='body2' color='text.secondary'>{format.fill(text.limit, { count: maximumBuilds })}</Typography>}
            {observed.length === 0 && <Typography variant='body2' color='text.secondary'>{text.noRows}</Typography>}
            {builds.map(build => <Box key={String(build.id)} sx={{ display: 'flex', alignItems: 'center', gap: 1, flexWrap: 'wrap' }}>
                <Typography variant='subtitle2'>{build.name}</Typography>
                {build === target && <Chip size='small' label={text.target} />}
                <Button size='small' onClick={() => void toggleTarget(build === target ? undefined : build.id)} disabled={runner.busy}>
                    {build === target ? text.clearTarget : text.setTarget}
                </Button>
                <Button size='small' onClick={() => setEditing({ kind: 'ranks', build })} disabled={runner.busy}>{text.edit}</Button>
                <Button size='small' onClick={() => { setName(build.name); setEditing({ kind: 'rename', build }); }} disabled={runner.busy}>{text.rename}</Button>
                <Button size='small' color='error' onClick={() => setEditing({ kind: 'delete', build })} disabled={runner.busy}>{text.delete}</Button>
            </Box>)}
            <TalentPlanDiff level={level} snapshot={snapshot} target={target} />
        </QueryState>
        {!editing && errors}
        {editing && <Dialog open onClose={close} fullWidth maxWidth='sm' aria-labelledby='talent-build-dialog-title'>
            <DialogTitle id='talent-build-dialog-title'>
                {editing.kind === 'new' ? text.create : editing.kind === 'ranks' ? text.edit : editing.kind === 'rename' ? text.rename : text.delete}
            </DialogTitle>
            <DialogContent sx={{ display: 'grid', gap: 1 }}>
                {editing.kind === 'new' && <TalentBuildEditor observed={observed} busy={runner.busy} onSave={(n, ranks) => void saveRanks(n, ranks)} />}
                {editing.kind === 'ranks' && <TalentBuildEditor build={editing.build} observed={observed} busy={runner.busy} onSave={(n, ranks) => void saveRanks(n, ranks)} />}
                {editing.kind === 'rename' && <Box component='form' onSubmit={event => { event.preventDefault(); if (!runner.busy) void renameBuild(editing.build.id); }} sx={{ display: 'grid', gap: 1 }}>
                    <TextField label={text.name} autoFocus required size='small' value={name} onChange={event => setName(event.target.value)}
                        slotProps={{ htmlInput: { maxLength: 80 } }} />
                    <Box><Button type='submit' variant='contained' disabled={!name.trim() || runner.busy}>{text.save}</Button></Box>
                </Box>}
                {editing.kind === 'delete' && <Typography>{format.fill(text.confirmDelete, { name: editing.build.name })}</Typography>}
                {errors}
            </DialogContent>
            <DialogActions>
                <Button onClick={close} disabled={runner.busy}>{text.cancel}</Button>
                {editing.kind === 'delete' && <Button color='error' onClick={() => void removeBuild(editing.build.id)} disabled={runner.busy}>{text.delete}</Button>}
            </DialogActions>
        </Dialog>}
    </Paper>;
};
