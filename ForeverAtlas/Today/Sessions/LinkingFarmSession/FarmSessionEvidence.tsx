// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useEffect } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { Button } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { LabeledDropdown } from '../../../Design/LabeledDropdown';
import { DialogButtons, DialogResult, useConfirmationDialog } from '@cratis/arc.react/dialogs';
import { Guid } from '@cratis/fundamentals';
import { Money, Panel } from '../../../Design/Planning';
import { QueryState } from '../../../Design/QueryState';
import { AtlasLinkButton } from '../../../Design/AtlasLink';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { todayText } from '../../todayText';
import { FarmSessionSource } from '../../../Farming/FarmSessionSource';
import { formatDuration, formatInstant } from '../../../Farming/money';
import { useCharacterNames } from '../../../Farming/useCharacterNames';
import './FarmSessionEvidence.css';
import { SessionPickerViewModel } from './SessionPickerViewModel';
import { FarmSessionEvidenceForRecommendation, FarmSessionEvidenceOption, FarmSessionEvidenceOutcome, LinkRecommendationFarmSession } from './LinkingFarmSession';

interface FarmSessionEvidenceProps {
    workspaceId: Guid;
    recommendationId: Guid;
}

const SessionOutcome = ({ outcome, workspaceId, label }: { outcome: FarmSessionEvidenceOutcome; workspaceId: Guid; label: string }) => {
    const { farm: text } = useTranslation(todayText);
    const format = useMessageFormat();
    return (
        <>
            <p className='farm-session__text'>{label}</p>
            <p className='farm-session__text'>{format.fill(text.activeTime, { duration: formatDuration(outcome.activeSeconds) })}</p>
            <p className='farm-session__text'>{format.parts(text.realizedNet, { money: <Money copper={outcome.recordedNetCashCopper} unknown={text.noCashEntries} /> })}</p>
            <p className='farm-session__text'>{format.parts(text.unsoldLoot, { money: <Money copper={outcome.estimatedUnsoldLootCopper} /> })}
                {outcome.unpricedLootLines > 0 && format.fill(text.unpricedLines, { count: outcome.unpricedLootLines })}
            </p>
            <p className='farm-session__muted'>
                {format.fill(text.purse, {
                    movement: outcome.session.source === FarmSessionSource.addonTelemetry
                        ? text.purseAddon
                        : outcome.session.source === FarmSessionSource.lootAppraiserReloaded ? text.purseUnknown : text.purseManual,
                })}
            </p>
            <AtlasLinkButton variant='ghost' to={`/farming?workspace=${workspaceId}`}>{text.journal}</AtlasLinkButton>
        </>
    );
};

interface SessionPickerProps extends FarmSessionEvidenceProps {
    options: FarmSessionEvidenceOption[];
    label: (session: FarmSessionEvidenceOption) => string;
}

const SessionPicker = withViewModel<SessionPickerViewModel, SessionPickerProps>(SessionPickerViewModel, ({ viewModel: picker, props }) => {
    const { workspaceId, recommendationId, options, label } = props;
    const { farm: text } = useTranslation(todayText);
    const format = useMessageFormat();
    const [command] = LinkRecommendationFarmSession.use();
    const [showConfirmation] = useConfirmationDialog();
    const selected = options.find(session => session.id.toString() === picker.selectedId);

    useEffect(() => picker.mount(), [picker]);

    const link = () => picker.link(command, { workspaceId, recommendationId, farmSessionId: selected?.id }, async () =>
        await showConfirmation(text.confirmTitle, format.fill(text.confirmBody, { session: label(selected!) }), DialogButtons.YesNo) === DialogResult.Yes,
        text.linkFailure);

    return <div className='farm-session__picker'>
        <p className='farm-session__text'>{text.linkIntro}</p>
        {options.length > 0 ? <>
            <LabeledDropdown label={text.finishedSession} value={selected ? picker.selectedId : ''} disabled={picker.busy}
                onChange={id => picker.select(id)} options={options.map(session => ({ value: session.id.toString(), label: label(session) }))} />
            <Button variant='outline' disabled={picker.busy || !selected} label={text.link} onClick={() => void link()} />
        </> : <p className='farm-session__muted'>{text.noEligible}</p>}
        {picker.confirmationFailed && <div role='alert'><Message severity='error' text={text.linkFailure} live={false} /></div>}
        {picker.linking.errors.map(message => <div key={message} role='alert'><Message severity='error' text={message} live={false} /></div>)}
        {picker.linking.succeeded && <div role='status'><Message severity='success' text={text.linkSaved} live={false} /></div>}
    </div>;
});

export const FarmSessionEvidence = ({ workspaceId, recommendationId }: FarmSessionEvidenceProps) => {
    const { farm: text } = useTranslation(todayText);
    const format = useMessageFormat();
    const [query] = FarmSessionEvidenceForRecommendation.use({ workspaceId, recommendationId });
    const { nameOf } = useCharacterNames(workspaceId.toString());
    const evidence = query.isReady && query.hasData ? query.data : undefined;
    const label = (session: FarmSessionEvidenceOption) => {
        const character = session.characterId ? nameOf(session.characterId) : text.noCharacter;
        const source = session.source === FarmSessionSource.lootAppraiserReloaded
            ? 'LootAppraiser Reloaded' : session.source === FarmSessionSource.addonTelemetry ? text.sourceAddon : text.sourceManual;
        return format.fill(text.sessionLabel, {
            started: formatInstant(session.startedAt, undefined, format.locale), ended: formatInstant(session.endedAt, undefined, format.locale), character, route: session.route ?? text.noRoute, source,
        });
    };

    return <Panel title={text.title}>
        <QueryState isAuthorized={query.isAuthorized} isSuccess={query.isSuccess} hasData={query.hasData} isReady={query.isReady} isPerforming={query.isPerforming}>
            {evidence?.isLinked ? (evidence.outcome
                ? <SessionOutcome outcome={evidence.outcome} workspaceId={workspaceId} label={label(evidence.outcome.session)} />
                : <div role='alert'><Message severity='warn' text={text.unavailable} live={false} /></div>) :
                <SessionPicker workspaceId={workspaceId} recommendationId={recommendationId} options={evidence?.eligibleSessions ?? []} label={label} />}
        </QueryState>
    </Panel>;
};
