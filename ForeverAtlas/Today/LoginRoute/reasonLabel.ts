// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { useInstanceCapText } from '../../Agenda/Instances';
import type { useMailboxGoldLabel } from '../../Agenda/Mailbox/Waiting/MailboxGoldPanel';
import type { LoginChecklistText } from '../../Characters/LoginChecklist/loginChecklistText';
import type { useMessageFormat } from '../../Localization/useMessageFormat';
import type { useMailCollectionText } from '../Advice/Current/useMailCollectionText';
import type { useAdviceNote } from '../Advice/useAdviceNote';
import { labelOf } from '../todayText';
import { LoginReasonKind } from './LoginReasonKind';
import type { LoginRouteText } from './loginRouteText';
import type { LoginRouteReason } from './Planning';

interface LabelOptions {
    text: LoginRouteText;
    checklistText: LoginChecklistText;
    repairTitle: string;
    eligibility: Record<string, string>;
    format: ReturnType<typeof useMessageFormat>;
    mailText: ReturnType<typeof useMailCollectionText>;
    capText: ReturnType<typeof useInstanceCapText>;
    mailboxGoldLabel: ReturnType<typeof useMailboxGoldLabel>;
    adviceNote: ReturnType<typeof useAdviceNote>;
}

export const reasonLabelWith = ({ text, checklistText, repairTitle, eligibility, format, mailText, capText, mailboxGoldLabel, adviceNote }: LabelOptions) => {
    const withLabel = (template: string) => ({ label }: LoginRouteReason) => format.fill(template, { label: label ?? '' });
    const time = ({ at }: LoginRouteReason) => at ? format.instant(at) : '';
    const withTime = (template: string) => (reason: LoginRouteReason) => format.fill(template, { time: time(reason) });
    const withSlots = (template: string) => ({ freeSlots, totalSlots }: LoginRouteReason) =>
        format.fill(template, { free: freeSlots ?? 0, total: totalSlots ?? 0 });
    const labels: Record<LoginReasonKind, (reason: LoginRouteReason) => string> = {
        [LoginReasonKind.oldCharacter]: () => text.oldCharacter,
        [LoginReasonKind.timer]: withLabel(checklistText.timer),
        [LoginReasonKind.inferredTimer]: withLabel(checklistText.inferredTimer),
        [LoginReasonKind.checkTimer]: withLabel(checklistText.checkTimer),
        [LoginReasonKind.cooldown]: withLabel(checklistText.cooldown),
        [LoginReasonKind.inferredCooldown]: withLabel(checklistText.inferredCooldown),
        [LoginReasonKind.checkCooldown]: withLabel(checklistText.checkCooldown),
        [LoginReasonKind.reset]: reason => format.fill(text.reset, { label: reason.label ?? '', time: time(reason) }),
        [LoginReasonKind.reminder]: withLabel(checklistText.reminder),
        [LoginReasonKind.mail]: withTime(checklistText.mail),
        [LoginReasonKind.checkMail]: withTime(checklistText.checkMail),
        [LoginReasonKind.mailGold]: ({ mailGold }) => mailGold ? mailboxGoldLabel(mailGold) : '',
        [LoginReasonKind.repair]: () => repairTitle,
        [LoginReasonKind.checkRepair]: () => checklistText.checkRepair,
        [LoginReasonKind.bags]: withSlots(checklistText.bags),
        [LoginReasonKind.checkBags]: withSlots(checklistText.checkBags),
        [LoginReasonKind.expiringAuctions]: withTime(text.expiringAuctions),
        [LoginReasonKind.undercutAuctions]: () => text.undercutAuctions,
        [LoginReasonKind.passedAuctions]: withTime(text.passedAuctions),
        [LoginReasonKind.todayPick]: ({ label, title, isMailCollection, eligibility: state, instanceCap }) => instanceCap
            ? capText.title(instanceCap.logSource)
            : format.fill(checklistText.pick, {
                label: isMailCollection ? mailText.title(label ?? '') : title ? adviceNote(title) : label ?? '',
                state: labelOf(eligibility, state ?? ''),
            }),
    };
    return (reason: LoginRouteReason) => labels[reason.kind](reason);
};
