// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { ReactNode } from 'react';
import { isSectionOpen, type SectionSign } from './fold';
import { SectionSignTag } from './SectionSignTag';
import '../Design/Primitives.css';

export interface FoldedSectionProps {
    title: ReactNode;
    titleId?: string;
    level: 'h2' | 'h3';
    /** Opens the section by itself; leave out for a section that starts closed. */
    hasData?: boolean;
    /** What the user last did, kept by the caller so it outlives a remount; undefined until they open or close it. */
    choice: boolean | undefined;
    onChoose: (open: boolean) => void;
    sign?: SectionSign;
    className?: string;
    summaryClassName?: string;
    titleClassName?: string;
    bodyClassName?: string;
    children: ReactNode;
}

/** Like FoldedPanel, but it can open when its data arrives without undoing what the user chose. */
export const FoldedSection = ({
    title, titleId, level: Heading, hasData = false, choice, onChoose, sign, children,
    className = 'atlas-panel atlas-panel--folded', summaryClassName = 'atlas-panel__summary',
    titleClassName = 'atlas-panel__title', bodyClassName = 'atlas-panel__body',
}: FoldedSectionProps) => {
    const open = isSectionOpen(choice, hasData);
    return <details className={className} open={open} onToggle={event => {
        // Only the user (or a followed link) leaves the element different from what was rendered.
        const next = event.currentTarget.open;
        if (event.target === event.currentTarget && next !== open) onChoose(next);
    }}>
        <summary className={summaryClassName}>
            <Heading id={titleId} className={titleClassName}>{title}</Heading>
            <SectionSignTag sign={sign} />
        </summary>
        <div className={bodyClassName}>{children}</div>
    </details>;
};
