// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { agendaText } from '../../Agenda/agendaText';
import { useInstanceCapText } from '../../Agenda/Instances';
import { useMailboxGoldLabel } from '../../Agenda/Mailbox/Waiting/MailboxGoldPanel';
import { useHearthLabel } from '../../Characters/Travel/Hearth/HearthReading';
import { loginChecklistText } from '../../Characters/LoginChecklist/loginChecklistText';
import { useEquipmentWarnings } from '../../Settings/EquipmentWarnings/useEquipmentWarnings';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { useMailCollectionText } from '../Advice/Current/useMailCollectionText';
import { useAdviceNote } from '../Advice/useAdviceNote';
import { todayText } from '../todayText';
import type { LoginReason } from './LoginReason';
import { LoginReasonKind } from './LoginReasonKind';
import { LoginRouteInWorkspace, type LoginRouteReason, type LoginRouteStop } from './Planning';
import { loginRouteText } from './loginRouteText';
import { reasonLabelWith } from './reasonLabel';

export interface LoginRouteInputs {
    workspaceId: Guid;
    marketKey: string;
}

export const useLoginRoute = ({ workspaceId, marketKey }: LoginRouteInputs) => {
    const text = useTranslation(loginRouteText);
    const checklistText = useTranslation(loginChecklistText);
    const { items } = useTranslation(agendaText);
    const { eligibility } = useTranslation(todayText);
    const format = useMessageFormat();
    const mailText = useMailCollectionText();
    const capText = useInstanceCapText();
    const mailboxGoldLabel = useMailboxGoldLabel();
    const adviceNote = useAdviceNote();
    const hearthLabel = useHearthLabel();
    const { policy: { repairThreshold } } = useEquipmentWarnings(workspaceId);
    const [query] = LoginRouteInWorkspace.use({ workspaceId, marketKey, repairThreshold });
    const unavailable = !query.isAuthorized || (!query.isPerforming && !query.isSuccess);
    const loading = query.isAuthorized && query.isPerforming && !query.hasData;
    const data = !unavailable && query.isReady && query.hasData ? query.data : undefined;

    const reasonLabel = reasonLabelWith({ text, checklistText, repairTitle: items.repairTitle, eligibility, format, mailText, capText, mailboxGoldLabel, adviceNote });
    const stops = (data?.stops ?? []).flatMap(stop => presentStop(stop, reasonLabel,
        stop.hearth && data ? hearthLabel(stop.hearth, data.asOf) : undefined));

    return { stops, loading, unavailable: unavailable || !!data?.unavailableSources?.length,
        availableMinutes: data?.availableMinutes ?? undefined, now: data?.asOf, text, checklistText, format, capText };
};

const presentStop = (stop: LoginRouteStop, reasonLabel: (reason: LoginRouteReason) => string, hearth?: string) => {
    const rows = stop.reasons.map((reason): LoginReason => ({
        key: reason.key, label: reasonLabel(reason), to: reason.link, stale: reason.stale, verify: reason.verify,
        evidenceAt: reason.evidenceAt ?? undefined, someUndated: reason.someUndated, usesFixture: reason.usesFixture,
        instanceCap: reason.instanceCap ?? undefined,
        oldestEvidence: reason.kind === LoginReasonKind.todayPick,
    }));
    const [first] = rows;
    if (!first) return [];
    return [{
        character: { id: stop.characterId, name: stop.name, isDemo: stop.isDemo }, rows, first, hearth, stale: stop.stale,
        verifyOnly: stop.verifyOnly, fits: stop.fits ?? undefined, low: stop.lowMinutes, high: stop.highMinutes,
    }];
};
