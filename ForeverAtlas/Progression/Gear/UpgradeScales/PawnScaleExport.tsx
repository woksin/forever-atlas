// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ExportAudience, ExportNotice } from '../../../Exporting/ExportNotice';
import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { useId } from 'react';
import { Button, TextArea } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { formatPawnScaleTag } from './pawnScaleTag';
import { gearText } from '../gearText';
import '../Gear.css';

type CopyResult = { tag: string; copied: boolean };

export const PawnScaleExport = ({ name, weights }: { name: string; weights: readonly { token: string; weight: number }[] }) => {
    const { pawn } = useTranslation(gearText);
    const tagId = useId();
    const [result, setResult] = useState<CopyResult>();
    const tag = formatPawnScaleTag(name, weights);
    const copy = async () => {
        if (!tag) return;
        try {
            await navigator.clipboard.writeText(tag);
            setResult({ tag, copied: true });
        } catch {
            setResult({ tag, copied: false });
        }
    };

    return (
        <div className='gear-stack gear-stack--start'>
            <ExportNotice audience={ExportAudience.Private} />
            <Button disabled={!tag} onClick={() => void copy()}>{pawn.copy}</Button>
            <p className='gear-text gear-muted'>
                {tag ? pawn.usesSaved : pawn.needsStat}
            </p>
            {tag && result?.tag === tag && (result.copied
                ? <p role='status' className='gear-text'>{pawn.copied}</p>
                : <>
                    <div role='alert'><Message severity='warn' text={pawn.clipboard} live={false} /></div>
                    <div className='gear-field'>
                        <label htmlFor={tagId}>{pawn.tagToCopy}</label>
                        <TextArea id={tagId} value={tag} rows={3} readOnly />
                    </div>
                </>)}
        </div>
    );
};
