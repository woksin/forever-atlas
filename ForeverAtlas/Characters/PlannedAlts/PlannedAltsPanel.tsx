// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { CommandDialog } from '@cratis/components/CommandDialog';
import { Button } from '@cratis/components/Common';
import { DialogInitialFocus } from '@cratis/components/Dialogs';
import { Chip, Message } from '@cratis/components/Display';
import type { Guid } from '@cratis/fundamentals';
import { Panel } from '../../Design/Planning';
import { QueryState } from '../../Design/QueryState';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { AltPlanDialog, altPurposes } from './AltPlanDialog';
import { LinkPlannedAlt } from './Linking/Linking';
import { RemovePlannedAlt } from './Removing/Removing';
import { PlannedAltsInWorkspace, type PlannedAlt } from './Shelf/Shelf';
import { UnlinkPlannedAlt } from './Unlinking/Unlinking';
import { plannedAltsText } from './plannedAltsText';
import './plannedAlts.css';

const PlannedAltLinkStatus = ({ plan }: { plan: PlannedAlt }) => {
    const text = useTranslation(plannedAltsText);
    const format = useMessageFormat();
    if (plan.isLinkStale) return <Chip label={text.staleLink} />;
    if (!plan.characterId) return <Chip label={text.notCreated} />;
    return <Chip label={plan.characterName ? format.fill(text.linkedTo, { character: plan.characterName }) : text.linked} />;
};

const PlannedAltRow = ({ plan, workspaceId, edit }: { plan: PlannedAlt; workspaceId: Guid; edit: () => void }) => {
    const text = useTranslation(plannedAltsText);
    const format = useMessageFormat();
    const { intent, id: planId, characterId } = plan;
    const [link, setLink] = LinkPlannedAlt.use({ workspaceId, planId });
    const [unlink] = UnlinkPlannedAlt.use({ workspaceId, planId });
    const [busy, setBusy] = useState(false);
    const [failed, setFailed] = useState(false);
    const [confirmingRemoval, setConfirmingRemoval] = useState(false);
    const closeRemoval = () => setConfirmingRemoval(false);
    const professions = [intent.firstProfession, intent.secondProfession].filter(Boolean).join(', ');

    const update = async (action: () => Promise<{ isSuccess: boolean }>) => {
        setBusy(true);
        setFailed(false);
        try { setFailed(!(await action()).isSuccess); }
        catch { setFailed(true); }
        finally { setBusy(false); }
    };

    return <li className='planned-alts__row'>
        <div className='planned-alts__actions'>
            <h3 className='atlas-text-body'>{intent.nameIdea || intent.class}</h3>
            <PlannedAltLinkStatus plan={plan} />
        </div>
        <p className='atlas-text-body atlas-text-secondary'>
            {[intent.class, intent.race, intent.faction === 'Horde' ? text.horde : text.alliance, intent.realm, text[altPurposes[intent.purpose]], professions]
                .filter(Boolean).join(' · ')}
        </p>
        {intent.note && <p className='atlas-text-body planned-alts__note'>{intent.note}</p>}
        <div className='planned-alts__actions'>
            <Button label={text.edit} size='small' variant='ghost' disabled={busy} onClick={edit} />
            <Button label={text.remove} size='small' variant='ghost' disabled={busy} onClick={() => setConfirmingRemoval(true)} />
            {characterId ? <Button label={text.unlink} size='small' variant='ghost' disabled={busy}
                onClick={() => void update(() => unlink.execute())} /> : plan.suggestedMatches.map(match =>
                <Button key={match.id.toString()} label={format.fill(text.link, { character: match.name })} size='small' disabled={busy} onClick={() => {
                    setLink({ characterId: match.id });
                    void update(() => link.execute());
                }} />)}
        </div>
        {failed && <Message severity='error'>{text.failed}</Message>}
        {confirmingRemoval && <CommandDialog<RemovePlannedAlt> command={RemovePlannedAlt} title={text.removeTitle}
            initialValues={{ workspaceId, planId }} initialFocus={DialogInitialFocus.Cancel}
            okLabel={text.remove} cancelLabel={text.cancel} onSuccess={closeRemoval} onCancel={closeRemoval} onClose={closeRemoval}>
            <p>{text.removeBody}</p>
        </CommandDialog>}
    </li>;
};

export const PlannedAltsPanel = ({ workspaceId }: { workspaceId: Guid }) => {
    const text = useTranslation(plannedAltsText);
    const [result] = PlannedAltsInWorkspace.use({ workspaceId });
    const [editing, setEditing] = useState<PlannedAlt | 'new' | null>(null);
    return <Panel title={text.title} aside={<Button label={text.add} onClick={() => setEditing('new')} />}>
        <p className='atlas-text-body atlas-text-secondary'>{text.intro}</p>
        <QueryState isPerforming={result.isPerforming} isReady={result.isReady} hasData={result.hasData} isAuthorized={result.isAuthorized}
            isSuccess={result.isSuccess} isEmpty={result.data.length === 0} emptyMessage={text.empty}>
            <ul className='planned-alts__list'>
                {result.data.map(plan => <PlannedAltRow key={plan.id.toString()} plan={plan} workspaceId={workspaceId} edit={() => setEditing(plan)} />)}
            </ul>
        </QueryState>
        {editing && <AltPlanDialog workspaceId={workspaceId} plan={editing === 'new' ? undefined : editing} close={() => setEditing(null)} />}
    </Panel>;
};
