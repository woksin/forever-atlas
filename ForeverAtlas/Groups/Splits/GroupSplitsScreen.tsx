import { useRef, useState } from 'react';
import { Link } from 'react-router-dom';
import { Button } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import type { Guid } from '@cratis/fundamentals';
import { refusalMessages } from '../../Design/Commands/commandFeedback';
import { QueryState } from '../../Design/QueryState';
import { useSelectedWorkspace } from '../../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { SplitCosts } from './Costs/SplitCosts';
import { CandidatesForSplit } from './Linking/SplitCandidates';
import { SplitSales } from './Linking/SplitSales';
import { SplitPot } from './Pot/SplitPot';
import { SplitRules } from './Rules/SplitRules';
import { SplitSeats } from './Seats/SplitSeats';
import { SplitForm } from './SplitForm';
import { SplitsInWorkspace } from './Statement/SplitQueries';
import { DetailsForSplit } from './Statement/Statement';
import { SplitStatement } from './Statement/SplitStatement';
import type { RunSplitCommand, SplitIdentity, SplitSectionProps } from './splitScreenTypes';
import './GroupSplitsScreen.css';

const SplitEditing = (props: SplitSectionProps) => {
    const [candidates] = CandidatesForSplit.use(props.ids);
    const { loot = [], sales = [], expired = [], vendors = [] } = candidates.data;
    return <>
        <SplitRules {...props} />
        <SplitSeats {...props} />
        {!candidates.isSuccess && !candidates.isPerforming && <Message severity='warn' text='Could not load import suggestions. You can still record items and costs by hand.' />}
        <SplitPot {...props} candidates={loot} />
        <SplitSales {...props} candidates={{ loot, sales, expired, vendors }} />
        <SplitCosts {...props} expired={expired} />
    </>;
};

const SelectedSplit = ({ ids, sample, run, onChange }: { ids: SplitIdentity; sample: boolean; run: RunSplitCommand; onChange: () => Promise<unknown> }) => {
    const [details, refresh] = DetailsForSplit.use(ids);
    const [revision, setRevision] = useState(0);
    const runAndRefresh: RunSplitCommand = action => run(async () => {
        const outcome = await action();
        if (outcome.isSuccess) {
            await Promise.all([refresh(ids), onChange()]);
            setRevision(previous => previous + 1);
        }
        return outcome;
    });
    const loaded = details.data?.split;
    const locked = loaded?.closedAt || (loaded?.sent.length ?? 0) > 0;
    const props = { ids, details: details.data, run: runAndRefresh };
    return <QueryState isReady={details.isReady} isPerforming={details.isPerforming} hasData={details.hasData} isAuthorized={details.isAuthorized}
        isSuccess={details.isSuccess} isEmpty={!loaded} emptyMessage='This split is no longer available.'>
        {loaded && <>
            <h2>{loaded.instance} · {loaded.date}</h2>
            {!sample && locked && <p>{loaded.closedAt ? 'Closed. Reopen to make corrections.' : 'Unmark sent payouts before editing the pot, seats or rules.'}</p>}
            <SplitStatement {...props} sample={sample} />
            {!sample && !locked && <SplitEditing key={revision} {...props} />}
        </>}
    </QueryState>;
};

const SplitWorkspace = ({ workspaceId, demo }: { workspaceId: Guid; demo: boolean }) => {
    const [rows, refresh] = SplitsInWorkspace.use({ workspaceId });
    const [selected, choose] = useState<Guid>();
    const [busy, setBusy] = useState(false);
    const [error, setError] = useState('');
    const running = useRef(false);
    const active = selected ?? (demo ? rows.data[0]?.id : undefined);
    const run: RunSplitCommand = async action => {
        if (running.current) return false;
        running.current = true; setBusy(true); setError('');
        const failure = 'Could not save the split. Refresh and try again.';
        try {
            const outcome = await action();
            if (!outcome.isSuccess) setError(refusalMessages(outcome, failure).join(' '));
            return outcome.isSuccess;
        } catch { setError(failure); return false; }
        finally { running.current = false; setBusy(false); }
    };
    return <>
        {error && <Message severity='error' text={error} />}
        {demo && <Message severity='info' text='Sample data · read-only split' />}
        <fieldset className='split-workspace' disabled={busy} aria-busy={busy} aria-label='Party loot splits'>
            {!demo && <SplitForm workspaceId={workspaceId} run={run} onStarted={id => { choose(id); void refresh({ workspaceId }); }} />}
            <QueryState isReady={rows.isReady} isPerforming={rows.isPerforming} hasData={rows.hasData} isAuthorized={rows.isAuthorized}
                isSuccess={rows.isSuccess} isEmpty={rows.data.length === 0} emptyMessage='No splits in this workspace.'>
                <ul className='split-list split-switcher'>{rows.data.map(row => <li key={String(row.id)}>
                    <Button variant={String(row.id) === String(active) ? 'solid' : 'outline'} onClick={() => { setError(''); choose(row.id); }}>
                        {row.instance} · {row.date} · {row.closed ? 'Closed' : 'Open'}
                    </Button>
                </li>)}</ul>
            </QueryState>
            {active && <SelectedSplit key={String(active)} ids={{ workspaceId, splitId: active }} sample={demo} run={run} onChange={() => refresh({ workspaceId })} />}
        </fieldset>
    </>;
};

export const GroupSplitsScreen = () => {
    const { selected, isLoading, isFailed } = useSelectedWorkspace();
    return <div className='split-screen'>
        <header><h1>Groups · Splits</h1><Link to='/groups/members'>Group members</Link></header>
        {selected ? <SplitWorkspace key={String(selected.id)} workspaceId={selected.id} demo={selected.isDemo} /> :
            <QueryState isReady isPerforming={isLoading} hasData={false} isAuthorized isSuccess={!isFailed} isEmpty emptyMessage='Choose a workspace first.'>{null}</QueryState>}
    </div>;
};
