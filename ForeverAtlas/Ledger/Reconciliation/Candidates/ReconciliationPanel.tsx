// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Button } from '@cratis/components/Common';
import { useTranslation } from '@cratis/arc.react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { ledgerText } from '../../ledgerText';
import { useLedgerLabels } from '../../useLedgerLabels';
import { LedgerLine } from '../../Statement/Statement';
import { ViewForWorkspace } from './Candidates';
import { CandidateActionsViewModel } from './CandidateActionsViewModel';
import { UnlinkButtonViewModel } from './UnlinkButtonViewModel';
import { LinkCashFlows } from '../Linking/Linking';
import { UnlinkCashFlows } from '../Unlinking/Unlinking';
import { DismissDuplicateCandidate } from '../Dismissing/Dismissing';
import { FoldedPanel } from '../../../Design/Planning';
import { QueryState } from '../../../Design/QueryState';
import { CharacterNames } from '../../../Farming/useCharacterNames';
import { formatInstant, formatSignedCopper } from '../../../Farming/money';
import '../../Ledger.css';

const LineSummary = ({ line, characters }: { line: LedgerLine; characters: CharacterNames }) => {
    const { categoryLabels, originLabels } = useLedgerLabels();
    const { locale } = useMessageFormat();
    return (
    <div>
        <p className='ledger-body-small'>{originLabels[line.origin]}: {categoryLabels[line.category]}</p>
        <div className='ledger-caption ledger-caption--secondary'>
            {formatInstant(line.at, undefined, locale)} · {characters.nameOf(line.characterId)}{line.description ? ` · ${line.description}` : ''}
        </div>
    </div>
    );
};

interface CandidateActionsProps { workspaceId: string; first: LedgerLine; second: LedgerLine }

const CandidateActions = withViewModel<CandidateActionsViewModel, CandidateActionsProps>(CandidateActionsViewModel, ({ viewModel: candidate, props: { workspaceId, first, second } }) => {
    const { reconcile: text } = useTranslation(ledgerText);
    const [link] = LinkCashFlows.use();
    const [dismiss] = DismissDuplicateCandidate.use();
    const error = candidate.feedback.errors.join(' ');
    return (
        <div role='group' aria-label={text.pairActionsAria} className='ledger-actions'>
            <Button size='small' variant='ghost' disabled={candidate.feedback.busy} onClick={() => candidate.keep(link, workspaceId, first, second, text.linkFailed)}>{text.keepFirst}</Button>
            <Button size='small' variant='ghost' disabled={candidate.feedback.busy} onClick={() => candidate.keep(link, workspaceId, second, first, text.linkFailed)}>{text.keepSecond}</Button>
            <Button size='small' variant='ghost' disabled={candidate.feedback.busy} onClick={() => candidate.dismiss(dismiss, workspaceId, first, second, text.dismissFailed)}>{text.different}</Button>
            {error && <div role='alert' className='ledger-caption ledger-caption--error'>{error}</div>}
        </div>
    );
});

const UnlinkButton = withViewModel<UnlinkButtonViewModel, { workspaceId: string; line: LedgerLine }>(UnlinkButtonViewModel, ({ viewModel: unlinking, props: { workspaceId, line } }) => {
    const { reconcile: text } = useTranslation(ledgerText);
    const [command] = UnlinkCashFlows.use();
    const format = useMessageFormat();
    const { categoryLabels, originLabels } = useLedgerLabels();
    const error = unlinking.feedback.errors.join(' ');
    const lineLabel = `${originLabels[line.origin]}, ${categoryLabels[line.category]}, ${formatInstant(line.at, undefined, format.locale)}`;
    return (
        <>
            <Button size='small' variant='ghost' aria-label={format.fill(text.unlinkAria, { line: lineLabel })} disabled={unlinking.feedback.busy} onClick={() => unlinking.unlink(command, workspaceId, line, text.unlinkFailed)}>{text.unlink}</Button>
            {error && <div role='alert' className='ledger-caption ledger-caption--error'>{error}</div>}
        </>
    );
});

/** Candidate duplicates across ledger sources. Nothing is merged until the user links a pair. */
export const ReconciliationPanel = ({ workspaceId, characters }: { workspaceId: string; characters: CharacterNames }) => {
    const { reconcile: text } = useTranslation(ledgerText);
    const format = useMessageFormat();
    const [result] = ViewForWorkspace.use({ workspaceId: workspaceId as never });
    const view = result.isReady && result.hasData ? result.data : undefined;
    const ready = result.hasData && !!view?.candidates;

    return (
        <FoldedPanel title={view?.candidates?.length ? `${text.title} (${format.number(view.candidates.length)})` : text.title}>
            <p className='ledger-body-small ledger-text--secondary'>
                {format.fill(text.intro, { window: view ? format.fill(text.window, { hours: view.windowHours }) : text.noWindow })}
            </p>
            <QueryState isReady={result.isReady} isPerforming={result.isPerforming} hasData={ready} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess}>
                {ready && (
                    <>
                        {view.candidates.length === 0 ? <p className='ledger-text ledger-text--secondary'>{text.none}</p> : (
                            <div className='ledger-scroll'>
                                <table className='ledger-table' aria-label={text.candidatesAria}>
                                    <thead>
                                        <tr>{text.candidateHeadings.map(h => <th scope='col' key={h}>{h}</th>)}</tr>
                                    </thead>
                                    <tbody>
                                        {view.candidates.map(candidate => (
                                            <tr key={candidate.pairKey}>
                                                <td>{formatSignedCopper(candidate.first.signedCopper, true, format.locale)}</td>
                                                <td><LineSummary line={candidate.first} characters={characters} /></td>
                                                <td><LineSummary line={candidate.second} characters={characters} /></td>
                                                <td>{format.fill(text.minutes, { count: Math.round(candidate.apartSeconds / 60) })}</td>
                                                <td><CandidateActions workspaceId={workspaceId} first={candidate.first} second={candidate.second} /></td>
                                            </tr>
                                        ))}
                                    </tbody>
                                </table>
                            </div>
                        )}
                        {view.links.length > 0 && (
                            <>
                                <h3 className='ledger-subheading'>{text.linkedTitle}</h3>
                                <div className='ledger-scroll'>
                                    <table className='ledger-table' aria-label={text.linkedAria}>
                                        <thead>
                                            <tr>{text.linkedHeadings.map(h => <th scope='col' key={h}>{h}</th>)}</tr>
                                        </thead>
                                        <tbody>
                                            {view.links.map(link => (
                                                <tr key={link.secondary.key}>
                                                    <td>{link.primary ? <LineSummary line={link.primary} characters={characters} /> : text.noLongerRecorded}</td>
                                                    <td><LineSummary line={link.secondary} characters={characters} /></td>
                                                    <td>{formatInstant(link.linkedAt, undefined, format.locale)}</td>
                                                    <td><UnlinkButton workspaceId={workspaceId} line={link.secondary} /></td>
                                                </tr>
                                            ))}
                                        </tbody>
                                    </table>
                                </div>
                            </>
                        )}
                        {view.dismissedPairs > 0 && <span className='ledger-caption ledger-caption--secondary'>{format.fill(view.dismissedPairs === 1 ? text.dismissedOne : text.dismissedOther, { count: view.dismissedPairs })}</span>}
                    </>
                )}
            </QueryState>
        </FoldedPanel>
    );
};
