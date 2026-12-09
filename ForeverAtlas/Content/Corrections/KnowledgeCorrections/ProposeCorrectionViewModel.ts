// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { ProposeKnowledgeCorrection } from './KnowledgeCorrections';
import { CorrectionEvidenceKind } from '../CorrectionEvidenceKind';
import { ContentSubjectKind } from '../../ContentSubjectKind';

type Evidence = ProposeKnowledgeCorrection['evidence'][number];
type EvidenceRow = Evidence & { id: number };

const emptyEvidence = (id: number): EvidenceRow => ({ id, kind: CorrectionEvidenceKind.link, value: '' });
const proposer = 'Local reviewer';

export class ProposeCorrectionViewModel {
    target: ProposeKnowledgeCorrection['target'] = { kind: ContentSubjectKind.item, key: '' };
    evidence = [emptyEvidence(0)];
    isSubmitting = false;
    error: string | undefined = undefined;
    saved = false;
    private _nextEvidenceId = 1;

    get canAddEvidence() { return this.evidence.length < 5; }
    get canRemoveEvidence() { return this.evidence.length > 1; }

    updateTarget(change: Partial<ProposeKnowledgeCorrection['target']>) {
        this.target = { ...this.target, ...change };
    }

    addEvidence() {
        if (this.canAddEvidence) this.evidence = [...this.evidence, emptyEvidence(this._nextEvidenceId++)];
    }

    updateEvidence(id: number, change: Partial<Evidence>) {
        this.evidence = this.evidence.map(row => row.id === id ? { ...row, ...change } : row);
    }

    removeEvidence(id: number) {
        if (this.canRemoveEvidence) this.evidence = this.evidence.filter(row => row.id !== id);
    }

    prepareSubmission(workspaceId: ProposeKnowledgeCorrection['workspaceId']) {
        return {
            workspaceId,
            target: { kind: this.target.kind, key: this.target.key.trim() },
            evidence: this.evidence.map(({ kind, value }) => ({ kind, value: value.trim() })).filter(row => row.value),
            proposer,
        } satisfies Partial<ProposeKnowledgeCorrection>;
    }

    /** Executes the proposal; a refusal keeps its first message, a failure the fallback. Returns whether it was accepted. */
    async submit(execute: () => Promise<{ isSuccess: boolean; validationResults: { message: string }[] }>, fallback: string) {
        this.isSubmitting = true;
        this.saved = false;
        try {
            const result = await execute();
            this.error = result.isSuccess ? undefined : (result.validationResults[0]?.message ?? fallback);
        } catch {
            this.error = fallback;
        }
        this.saved = this.error === undefined;
        if (this.saved) this.evidence = [emptyEvidence(this.evidence[0].id)];
        this.isSubmitting = false;
        return this.saved;
    }
}
