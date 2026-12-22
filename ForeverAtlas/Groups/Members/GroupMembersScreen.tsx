// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { DialogButtons } from '@cratis/arc.react/dialogs';
import { Button, Surface } from '@cratis/components/Common';
import { Dialog, DialogInitialFocus } from '@cratis/components/Dialogs';
import { Message } from '@cratis/components/Display';
import { Guid } from '@cratis/fundamentals';
import { LabeledTextInput } from '../../Design/LabeledTextInput';
import { QueryState } from '../../Design/QueryState';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { useSelectedWorkspace } from '../../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { ForWorkspace as PlayersMetForWorkspace } from '../../Workspaces/PlayersMet/PlayersMetPage';
import { AddGroupMember } from './Adding/Adding';
import { ForgetGroupMember } from './Forgetting/Forgetting';
import { ForWorkspace } from './GroupMembersPage';
import { GroupMembersScreenViewModel, maxLabelLength } from './GroupMembersScreenViewModel';
import { groupMembersText } from './groupMembersText';
import '../../Agenda/agenda.css';
import './GroupMembersScreen.css';

interface Props { workspaceId: string }

type Suggestions = { state: 'idle' } | { state: 'loading' } | { state: 'failed' } | { state: 'ready'; names: string[] };

/** Players met names are read only when the player asks, and nothing is copied until one is picked. */
const PlayersMetPick = ({ onPick, workspaceId }: { onPick: (label: string) => void; workspaceId: string }) => {
    const text = useTranslation(groupMembersText);
    const format = useMessageFormat();
    const [suggestions, setSuggestions] = useState<Suggestions>({ state: 'idle' });
    const load = async () => {
        setSuggestions({ state: 'loading' });
        try {
            const result = await new PlayersMetForWorkspace().perform({ workspaceId: Guid.parse(workspaceId), pageIndex: 0 });
            if (!result.isSuccess || !result.hasData) return setSuggestions({ state: 'failed' });
            const names = [...new Set(result.data.rows.map(({ encounter }) => `${encounter.name}-${encounter.realm}`.slice(0, maxLabelLength)))];
            setSuggestions({ state: 'ready', names });
        } catch {
            setSuggestions({ state: 'failed' });
        }
    };
    return <div className='group-members__row'>
        <Button variant='ghost' disabled={suggestions.state === 'loading'} onClick={() => void load()}>{text.pick}</Button>
        {suggestions.state === 'loading' && <span role='status' className='group-members__muted'>{text.pickLoading}</span>}
        {suggestions.state === 'failed' && <span role='alert' className='group-members__muted'>{text.pickFailed}</span>}
        {suggestions.state === 'ready' && suggestions.names.length === 0 && <span role='status' className='group-members__muted'>{text.pickEmpty}</span>}
        {suggestions.state === 'ready' && suggestions.names.map(name =>
            <Button key={name} variant='outline' onClick={() => { onPick(name); setSuggestions({ state: 'idle' }); }}>{format.fill(text.pickOne, { name })}</Button>)}
    </div>;
};

const MembersList = withViewModel<GroupMembersScreenViewModel, Props>(GroupMembersScreenViewModel, ({ viewModel: screen, props: { workspaceId } }) => {
    const text = useTranslation(groupMembersText);
    const format = useMessageFormat();
    const request = { workspaceId: Guid.parse(workspaceId) };
    const [result, refetch] = ForWorkspace.use(request);
    const [add] = AddGroupMember.use();
    const [forget] = ForgetGroupMember.use();
    const [label, setLabel] = useState('');
    const [pending, setPending] = useState<Guid>();
    const { busy, error } = screen;

    const addMember = async () => {
        if (!label.trim()) return;
        if (await screen.add(add, workspaceId, label, text.failed)) {
            setLabel('');
            await refetch(request);
        }
    };
    const forgetMember = async (id: Guid) => {
        const done = await screen.forget(forget, workspaceId, id, text.failed);
        setPending(undefined);
        if (done) await refetch(request);
    };
    const members = result.data?.members ?? [];

    return <>
        <div className='group-members__row'>
            <LabeledTextInput label={text.label} value={label} maxLength={maxLabelLength} onChange={setLabel} />
            <Button variant='solid' disabled={busy || !label.trim()} onClick={() => void addMember()}>{text.add}</Button>
        </div>
        <PlayersMetPick workspaceId={workspaceId} onPick={setLabel} />
        {error && <div role='alert'><Message severity='error' text={error} live={false} /></div>}
        <QueryState {...result} hasData={result.hasData} isEmpty={members.length === 0} emptyMessage={text.empty}>
            {members.map(member => <Surface key={member.id.toString()} className='group-members__card'>
                <strong>{member.label}</strong>
                <span className='group-members__muted'>{format.fill(text.lastUsed, { time: format.instant(new Date(member.lastUsedAt * 1000)) })}</span>
                <div>
                    <Button variant='ghost' aria-label={format.fill(text.forgetLabel, { label: member.label })} disabled={busy}
                        onClick={() => setPending(member.id)}>{text.forget}</Button>
                </div>
            </Surface>)}
        </QueryState>
        <Dialog title={text.confirmForget} visible={pending !== undefined} buttons={DialogButtons.OkCancel}
            okLabel={text.confirm} cancelLabel={text.cancel} initialFocus={DialogInitialFocus.Cancel} isBusy={busy} dismissable={!busy}
            onClose={() => { if (!busy) setPending(undefined); }}
            onCancel={() => { setPending(undefined); return !busy; }}
            onConfirm={async () => { if (pending) await forgetMember(pending); return true; }} children={null} />
    </>;
});

export const GroupMembersScreen = () => {
    const text = useTranslation(groupMembersText);
    const { selected, isLoading, isFailed } = useSelectedWorkspace();
    return (
        <div className='agenda-stack agenda-stack--loose'>
            <h1 className='agenda-title'>{text.title}</h1>
            <p className='group-members__muted'>{text.notice}</p>
            {selected && !selected.isDemo
                ? <MembersList key={selected.id.toString()} workspaceId={selected.id.toString()} />
                : <QueryState isReady isPerforming={isLoading} hasData={false} isAuthorized isSuccess={!isFailed} isEmpty emptyMessage={text.emptyWorkspace}>{null}</QueryState>}
        </div>
    );
};
