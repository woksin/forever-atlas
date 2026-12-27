import { useRef, useState } from 'react';
import { Link } from 'react-router-dom';
import { useTranslation } from '@cratis/arc.react';
import { Button } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import type { Guid } from '@cratis/fundamentals';
import { refusalMessages } from '../../Design/Commands/commandFeedback';
import { QueryState } from '../../Design/QueryState';
import { useRefreshOn } from '../../Design/useRefreshOn';
import { PrivatePageQueryState, usePrivatePageAnswer } from '../../Workspaces/PrivatePages/usePrivatePageAnswer';
import { usePrivatePagesChangeToken } from '../../Workspaces/PrivatePages/usePrivatePagesChangeToken';
import { useSelectedWorkspace } from '../../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { SplitCosts } from './Costs/SplitCosts';
import { CandidatesForSplit } from './Linking/SplitCandidates';
import { SplitSales } from './Linking/SplitSales';
import { SplitPot } from './Pot/SplitPot';
import { SplitRules } from './Rules/SplitRules';
import { SplitSeats } from './Seats/SplitSeats';
import { SplitForm } from './SplitForm';
import { StartFromRunPanel } from './StartFromRunPanel';
import { SplitsInWorkspace } from './Statement/SplitQueries';
import { DetailsForSplit } from './Statement/Statement';
import { SplitStatement } from './Statement/SplitStatement';
import type { RunSplitCommand, SplitIdentity, SplitSectionProps } from './splitScreenTypes';
import { splitText } from './splitText';
import '../../Agenda/agenda.css';
import './GroupSplitsScreen.css';

const SplitEditing = ({ changeToken, savedRevision, ...props }: SplitSectionProps & { changeToken?: string; savedRevision: number }) => {
    const text = useTranslation(splitText);
    const [result, refresh] = CandidatesForSplit.use(props.ids);
    const { answer: candidates } = usePrivatePageAnswer(result, String(props.ids.workspaceId), String(props.ids.splitId));
    useRefreshOn(changeToken, () => { void refresh(props.ids); }, true);
    useRefreshOn(String(savedRevision), () => { void refresh(props.ids); });
    const { loot = [], sales = [], expired = [], vendors = [] } = (candidates.isAuthorized ? candidates.data : undefined) ?? {};
    return <>
        <SplitRules {...props} />
        <SplitSeats {...props} />
        {!result.isSuccess && !result.isPerforming && <Message severity='warn' text={text.suggestionsFailed} />}
        <SplitPot {...props} candidates={loot} />
        <SplitSales {...props} candidates={{ loot, sales, expired, vendors }} />
        <SplitCosts {...props} expired={expired} />
    </>;
};

const SelectedSplit = ({ ids, sample, run, onChange, changeToken }: {
    ids: SplitIdentity; sample: boolean; run: RunSplitCommand; onChange: () => Promise<unknown>; changeToken?: string;
}) => {
    const text = useTranslation(splitText);
    const [result, refresh] = DetailsForSplit.use(ids);
    const { answer: details, rereadFailed } = usePrivatePageAnswer(result, String(ids.workspaceId), String(ids.splitId));
    useRefreshOn(changeToken, () => { void refresh(ids); }, true);
    const [savedRevision, setSavedRevision] = useState(0);
    const runAndRefresh: RunSplitCommand = action => run(async () => {
        const outcome = await action();
        if (outcome.isSuccess) {
            await Promise.all([refresh(ids), onChange()]);
            setSavedRevision(previous => previous + 1);
        }
        return outcome;
    });
    const loaded = details.data?.split;
    const locked = loaded?.closedAt || (loaded?.sent.length ?? 0) > 0;
    const props = { ids, details: details.data, run: runAndRefresh };
    return <PrivatePageQueryState {...details} rereadFailed={rereadFailed} retry={() => refresh(ids)} hasData={details.hasData} isEmpty={!loaded} emptyMessage={text.gone}>
        {loaded && <>
            <h2 className='agenda-heading'>{loaded.instance} · {loaded.date}</h2>
            {!sample && locked && <p>{loaded.closedAt ? text.closedHint : text.sentHint}</p>}
            <SplitStatement {...props} sample={sample} />
            {!sample && !locked && <SplitEditing {...props} changeToken={changeToken} savedRevision={savedRevision} />}
        </>}
    </PrivatePageQueryState>;
};

const SplitWorkspace = ({ workspaceId, demo }: { workspaceId: Guid; demo: boolean }) => {
    const text = useTranslation(splitText);
    const [result, refresh] = SplitsInWorkspace.use({ workspaceId });
    const { answer: rows, rereadFailed } = usePrivatePageAnswer(result, String(workspaceId));
    const changeToken = usePrivatePagesChangeToken(workspaceId);
    useRefreshOn(changeToken, () => { void refresh({ workspaceId }); }, true);
    const [selected, choose] = useState<Guid>();
    const [busy, setBusy] = useState(false);
    const [error, setError] = useState('');
    const running = useRef(false);
    const active = selected ?? (demo ? rows.data[0]?.id : undefined);
    const run: RunSplitCommand = async action => {
        if (running.current) return false;
        running.current = true; setBusy(true); setError('');
        const failure = text.saveFailed;
        try {
            const outcome = await action();
            if (!outcome.isSuccess) setError(refusalMessages(outcome, failure).join(' '));
            return outcome.isSuccess;
        } catch { setError(failure); return false; }
        finally { running.current = false; setBusy(false); }
    };
    return <>
        {error && <Message severity='error' text={error} />}
        {demo && <Message severity='info' text={text.sample} />}
        <fieldset className='split-workspace' disabled={busy} aria-busy={busy} aria-label={text.workspaceLabel}>
            {!demo && <StartFromRunPanel workspaceId={workspaceId} run={run} onStarted={id => { choose(id); void refresh({ workspaceId }); }} changeToken={changeToken} />}
            {!demo && <SplitForm workspaceId={workspaceId} run={run} onStarted={id => { choose(id); void refresh({ workspaceId }); }} />}
            <PrivatePageQueryState {...rows} rereadFailed={rereadFailed} retry={() => refresh({ workspaceId })} hasData={rows.hasData} isEmpty={rows.data.length === 0} emptyMessage={text.none}>
                <ul className='split-list split-switcher'>{rows.data.map(row => <li key={String(row.id)}>
                    <Button variant={String(row.id) === String(active) ? 'solid' : 'outline'} onClick={() => { setError(''); choose(row.id); }}>
                        {row.instance} · {row.date} · {row.closed ? text.closed : text.open}
                    </Button>
                </li>)}</ul>
            </PrivatePageQueryState>
            {rows.isAuthorized && active && <SelectedSplit key={String(active)} ids={{ workspaceId, splitId: active }} sample={demo} run={run}
                onChange={() => refresh({ workspaceId })} changeToken={changeToken} />}
        </fieldset>
    </>;
};

export const GroupSplitsScreen = () => {
    const text = useTranslation(splitText);
    const { selected, isLoading, isFailed } = useSelectedWorkspace();
    return <div className='split-screen'>
        <header className='agenda-stack agenda-stack--tight'><h1 className='agenda-title'>{text.title}</h1><Link to='/groups/members' className='agenda-link agenda-start'>{text.members}</Link></header>
        {selected ? <SplitWorkspace key={String(selected.id)} workspaceId={selected.id} demo={selected.isDemo} /> :
            <QueryState isReady isPerforming={isLoading} hasData={false} isAuthorized isSuccess={!isFailed} isEmpty emptyMessage={text.workspace}>{null}</QueryState>}
    </div>;
};
