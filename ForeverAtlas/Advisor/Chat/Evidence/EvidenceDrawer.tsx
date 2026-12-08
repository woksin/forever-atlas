// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Button } from '@cratis/components/Common';
import { Dialog, DialogInitialFocus } from '@cratis/components/Dialogs';
import { AtlasLinkButton } from '../../../Design/AtlasLink';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { Evidence } from '../../advisorApi';
import { advisorText } from '../../advisorText';
import '../../advisor.css';

export const EvidenceDetails = ({ item }: { item: Evidence }) => {
    const { evidence: text } = useTranslation(advisorText);
    const format = useMessageFormat();
    const minutes = item.tool === 'today_plan' ? (item.observation as { minutes?: unknown } | null)?.minutes : undefined;
    return <div className='advisor-stack'>
        <h4 className='advisor-label advisor-text'>{item.localSource ?? item.source} · {item.tool}</h4>
        {typeof minutes === 'number' && Number.isSafeInteger(minutes) && minutes >= 0 && <p className='advisor-text'>
            {format.fill(text.duration, { minutes })}
        </p>}
        <pre className='advisor-pre advisor-text--small'>
            {JSON.stringify(item.observation, null, 2)}
        </pre>
    </div>;
};

export const EvidenceDrawer = ({ item, onClose }: { item?: Evidence; onClose: () => void }) => {
    const { evidence: text, chat } = useTranslation(advisorText);
    return <Dialog title={text.title} subtitle={text.notGenerated} placement='end' width='min(470px, 100vw)' visible={Boolean(item)}
        buttons={null} dismissable initialFocus={DialogInitialFocus.Content} closeAriaLabel={text.close} onClose={() => onClose()}>
        <div className='advisor-evidence'>
            {item && <EvidenceDetails item={item} />}
            {item?.localLink && <AtlasLinkButton variant='ghost' to={item.localLink} onClick={onClose} className='advisor-start'>{chat.openInToday}</AtlasLinkButton>}
            <Button className='advisor-start' variant='ghost' onClick={onClose}>{text.close}</Button>
        </div>
    </Dialog>;
};
