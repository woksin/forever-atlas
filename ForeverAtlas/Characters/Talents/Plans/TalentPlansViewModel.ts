// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Guid } from '@cratis/fundamentals';
import { refusalMessages } from '../../../Design/Commands/commandFeedback.ts';
import type { DeleteTalentBuild } from '../DeletingBuild/DeletingBuild';
import type { RenameTalentBuild } from '../RenamingBuild/RenamingBuild';
import type { SaveTalentBuild } from '../SavingBuild/SavingBuild';
import type { SetTalentBuildTarget } from '../SettingTarget/SettingTarget';
import type { PlannedTalent, TalentBuild } from './planTypes';

export type Editing = { kind: 'new' } | { kind: 'ranks' | 'rename' | 'delete'; build: TalentBuild };

type Ids = { workspaceId: Guid; characterId: Guid };
type Use<T extends { use: () => unknown }> = ReturnType<T['use']>;

/** The talent plans panel: which build is being edited, the rename draft, and one command at a time with its refusals. */
export class TalentPlansViewModel {
    editing: Editing | undefined = undefined;
    name = '';
    newId: Guid | undefined = undefined;
    busy = false;
    errors: string[] = [];

    close() {
        if (!this.busy) this.editing = undefined;
    }

    addBuild() {
        this.newId = Guid.create();
        this.editing = { kind: 'new' };
    }

    edit(editing: Editing) {
        if (editing.kind === 'rename') this.name = editing.build.name;
        this.editing = editing;
    }

    setName(name: string) {
        this.name = name;
    }

    async saveRanks(ids: Ids, [save, setSave]: Use<typeof SaveTalentBuild>, buildName: string, ranks: PlannedTalent[], fallback: string) {
        const editing = this.editing;
        if (!editing) return;
        const buildId = editing.kind === 'new' ? this.newId : editing.build.id;
        if (!buildId) return;
        setSave({ ...ids, buildId, newBuildName: editing.kind === 'new' ? buildName : undefined, talents: ranks });
        if (await this.run(() => save.execute(), fallback)) this.editing = undefined;
    }

    async renameBuild(ids: Ids, [rename, setRename]: Use<typeof RenameTalentBuild>, buildId: Guid, fallback: string) {
        if (!this.name.trim()) return;
        setRename({ ...ids, buildId, name: this.name.trim() });
        if (await this.run(() => rename.execute(), fallback)) this.editing = undefined;
    }

    async removeBuild(ids: Ids, [remove, setRemove]: Use<typeof DeleteTalentBuild>, buildId: Guid, fallback: string) {
        setRemove({ ...ids, buildId });
        const removed = await this.run(() => remove.execute(), fallback);
        if (removed) this.editing = undefined;
        return removed;
    }

    async toggleTarget(ids: Ids, [setTarget, setValues]: Use<typeof SetTalentBuildTarget>, buildId: Guid | undefined, fallback: string) {
        setValues({ ...ids, buildId });
        await this.run(() => setTarget.execute(), fallback);
    }

    private async run(execute: () => Promise<{ isSuccess: boolean; validationResults?: readonly { message?: string | null }[] | null }>, fallback: string) {
        this.busy = true;
        this.errors = [];
        try {
            const outcome = await execute();
            if (outcome.isSuccess) return true;
            this.errors = refusalMessages(outcome, fallback);
            return false;
        } catch {
            this.errors = [fallback];
            return false;
        } finally {
            this.busy = false;
        }
    }
}
