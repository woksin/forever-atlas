// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ReactNode, useCallback, useMemo } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Surface } from '@cratis/components/Common';
import { Message, Tag, type TagSeverity } from '@cratis/components/Display';
import { formatRange } from '../Design/evidence';
import { WithGlossary } from '../Glossary/GlossaryHint';
import { formatCopper } from '../Design/format';
import { fillTemplate } from '../Localization/fillTemplate';
import { CommandRunViewModel } from './CommandRunViewModel';
import { progressionText, ProgressionText } from './progressionText';
import './progressionShared.css';

/** The enum label lists for the active locale, indexed by the numeric wire value in the order the backend enums declare their members. */
export const progressionLabels = (enums: ProgressionText['enums']) => ({
    gearRoles: Object.values(enums.gearRoles),
    acquisitionKinds: Object.values(enums.acquisitionKinds),
    evidenceLabels: Object.values(enums.evidenceLabels),
    confidences: Object.values(enums.confidences),
    bindRules: Object.values(enums.bindRules),
    upgradeBuckets: Object.values(enums.upgradeBuckets),
    prerequisiteStates: Object.values(enums.prerequisiteStates),
    transferStates: Object.values(enums.transferStates),
    trainingKinds: Object.values(enums.trainingKinds),
    trainingStates: Object.values(enums.trainingStates),
    readinessStates: Object.values(enums.readinessStates),
    prepCategories: Object.values(enums.prepCategories),
    contentTypes: Object.values(enums.contentTypes),
    resetRules: Object.values(enums.resetRules),
    standings: Object.values(enums.standings),
    attunementStates: Object.values(enums.attunementStates),
    questEvidences: Object.values(enums.questEvidences),
    levelingStyles: Object.values(enums.levelingStyles),
    cancelReasons: Object.values(enums.cancelReasons),
});

/** Localized enum label lists, indexed by the numeric wire value. */
export const useProgressionLabels = () => {
    const { enums } = useTranslation(progressionText);
    return useMemo(() => progressionLabels(enums), [enums]);
};

export const label = (labels: string[], value: unknown, unknown = 'Unknown'): string => labels[Number(value)] ?? unknown;

type ChipColor = 'default' | 'success' | 'warning' | 'error' | 'info';

/** Maps a tri-state (unknown / good / bad) numeric enum to a chip colour. */
export const stateColor = (value: unknown, good: number, bad: number): ChipColor =>
    Number(value) === good ? 'success' : Number(value) === bad ? 'error' : 'default';

/** The `Tag` severity for the same tri-state as {@link stateColor}. */
export const stateSeverity = (value: unknown, good: number, bad: number): TagSeverity =>
    Number(value) === good ? 'success' : Number(value) === bad ? 'danger' : 'secondary';

export const copperOrUnknown = (copper: number | undefined | null, unknown = 'Unknown', locale: string | undefined): string =>
    copper === undefined || copper === null ? unknown : formatCopper(Number(copper), locale);

export const minutesRange = (low: number | undefined | null, high: number | undefined | null, text: ProgressionText['common'], locale: string | undefined): string => {
    if (low == null && high == null) return text.timeUnknown;
    if (low != null && high != null && low !== high) return fillTemplate(text.minutesRange, { range: formatRange(String(low), String(high), locale) });
    return fillTemplate(text.minutesSingle, { minutes: low ?? high ?? 0 });
};

export const formatInstant = (value: Date | string, timeZone: string | null | undefined, locale: string | undefined): string => {
    const date = new Date(value);
    try {
        return new Intl.DateTimeFormat(locale, { dateStyle: 'medium', timeStyle: 'short', timeZone: timeZone ?? undefined, timeZoneName: 'short' }).format(date);
    } catch {
        return date.toISOString();
    }
};

export interface CatalogVersionLike {
    version: string;
    isFixture: boolean;
    note: string;
    gameBuild: unknown;
}

/** Says plainly when the catalog behind a screen is the synthetic fixture. */
export const CatalogNotice = ({ catalog }: { catalog?: CatalogVersionLike }) => {
    const { common } = useTranslation(progressionText);
    if (!catalog) return null;
    const values = { version: catalog.version, build: String(catalog.gameBuild), note: catalog.note };
    return catalog.isFixture
        ? <div role='alert'><Message severity='warn' text={fillTemplate(common.fixtureCatalog, values)} live={false} /></div>
        : <span className='progression-caption'>{fillTemplate(common.catalogVersion, values)}</span>;
};

export const DemoChip = ({ isDemo }: { isDemo?: boolean }) => {
    const { common } = useTranslation(progressionText);
    return isDemo ? <WithGlossary term='demo'><Tag severity='warn' value={common.demoData} /></WithGlossary> : null;
};

export const Notes = ({ title, items, severity = 'info' }: { title: string; items?: string[]; severity?: 'info' | 'warning' }) => {
    if (!items || items.length === 0) return null;
    return (
        <div role='alert'>
            <Message severity={severity === 'warning' ? 'warn' : 'info'} live={false}>
                <div className='progression-notes__title'>{title}</div>
                <ul className='progression-notes__list'>{items.map(item => <li key={item}><span>{item}</span></li>)}</ul>
            </Message>
        </div>
    );
};

export const Panel = ({ title, action, children }: { title: string; action?: ReactNode; children: ReactNode }) => (
    <Surface as='div' className='progression-panel'>
        <div className='progression-panel__header'>
            <h2 className='progression-panel__title'>{title}</h2>
            {action}
        </div>
        {children}
    </Surface>
);

/** Binds a screen's command run view model to the screen's refresh and localized refusal texts. */
export const useRunner = (runner: CommandRunViewModel, after?: () => void) => {
    const { common } = useTranslation(progressionText);
    const run = useCallback((command: Parameters<CommandRunViewModel['run']>[0]) => runner.run(command, common, after), [runner, after, common]);
    return { run, error: runner.error, busy: runner.busy };
};

export const RunError = ({ error }: { error?: string }) => error ? <Message severity='error' text={error} /> : null;
