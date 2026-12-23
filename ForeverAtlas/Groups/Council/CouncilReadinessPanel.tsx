import { useState } from 'react';
import { useLocale, useTranslation } from '@cratis/arc.react';
import { Button, Checkbox, Surface } from '@cratis/components/Common';
import type { Guid } from '@cratis/fundamentals';
import { useNow } from '../../Agenda/useNow';
import { AtlasLink } from '../../Design/AtlasLink';
import { ShareableTextPreview } from '../../Exporting/ExportNotice';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import type { CouncilBoard, CouncilProfileStatus } from './Board/CouncilBoard';
import { councilReadiness, councilRequest } from './Board/councilReadiness';
import { councilText } from './councilText';

const ReadinessGroup = ({ title, rows }: { title: string; rows: { id: Guid; label: string }[] }) => rows.length === 0 ? null : <>
    <strong>{title}</strong>
    <ul className='agenda-list'>{rows.map(row => <li key={row.id.toString()}>{row.label}</li>)}</ul>
</>;

/** The message to copy to the group. Nothing is sent, and the choice to include names is not remembered. */
const ProfileRequest = ({ labels }: { labels: string[] }) => {
    const text = useTranslation(councilText);
    const locale = useLocale()?.formatLocale?.startsWith('nb') ? 'nb' : 'en';
    const [named, setNamed] = useState(false);
    const [copied, setCopied] = useState<{ message: string; status: string }>();
    const message = councilRequest(locale, named ? labels : []);
    const copy = async () => {
        try { await navigator.clipboard.writeText(message); setCopied({ message, status: text.requestCopied }); }
        catch { setCopied({ message, status: text.requestCopyFailed }); }
    };
    return <>
        {labels.length > 0 && <Checkbox checked={named} onChange={() => setNamed(!named)} label={text.requestNames} />}
        <ShareableTextPreview value={message} />
        <div><Button variant='outline' onClick={() => { void copy(); }}>{text.requestCopy}</Button></div>
        {copied?.message === message && <p role='status'>{copied.status}</p>}
    </>;
};

export const CouncilReadinessPanel = ({ board, workspaceId }: { board: CouncilBoard; workspaceId: Guid }) => {
    const text = useTranslation(councilText);
    const format = useMessageFormat();
    const now = useNow();
    if (board.members.length === 0) return <Surface className='agenda-panel'>
        <p>{text.noMembers} <AtlasLink to={`/groups/members?workspace=${workspaceId}`}>{text.addMembers}</AtlasLink></p>
    </Surface>;
    const { missing, expired, expiring, current } = councilReadiness(board, now);
    const day = new Intl.DateTimeFormat(format.locale, { dateStyle: 'medium', timeZone: 'UTC' });
    const dated = (row: CouncilProfileStatus) => ({ id: row.memberId,
        label: `${row.label} · ${text.until} ${day.format(new Date(row.validUntil))}${row.assumedValidity ? ` (${text.assumed})` : ''}` });
    return <Surface className='agenda-panel'>
        <details className='agenda-details'>
            <summary>{format.fill(text.readiness, { ready: expiring.length + current.length, total: board.members.length })}</summary>
            <ReadinessGroup title={text.readinessMissing} rows={missing} />
            <ReadinessGroup title={text.readinessExpired} rows={expired.map(dated)} />
            <ReadinessGroup title={text.readinessExpiring} rows={expiring.map(dated)} />
            {current.length === board.members.length && <p>{text.readinessAll}</p>}
        </details>
        <ProfileRequest labels={[...missing, ...expired].map(row => row.label)} />
    </Surface>;
};
