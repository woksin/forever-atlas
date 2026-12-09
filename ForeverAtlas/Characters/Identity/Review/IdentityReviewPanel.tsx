// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { type ReactNode, useId, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { Guid } from '@cratis/fundamentals';
import { Button, Surface } from '@cratis/components/Common';
import { Message, Tag } from '@cratis/components/Display';
import { Dropdown } from '@cratis/components/Dropdown';
import { formatRelative } from '../../../Design/format';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { CharactersInWorkspace } from '../../Roster/Directory/Directory';
import { CharactersText, charactersText } from '../../charactersText';
import { ArchiveCharacter } from '../Archiving/Archiving';
import { DismissCharacterLinkSuggestion } from '../Dismissing/Dismissing';
import { LinkCharacterIdentities } from '../Linking/Linking';
import { RestoreCharacter } from '../Restoring/Restoring';
import { UnlinkCharacterIdentities } from '../Unlinking/Unlinking';
import { IdentityReviewViewModel } from './IdentityReviewViewModel';
import { IdentityReviewForWorkspace } from './Review';
import './IdentityReviewPanel.css';

type Review = ReturnType<typeof IdentityReviewForWorkspace.use>[0]['data'];
type Suggestion = Review['suggestions'][number];
type IdentityText = CharactersText['identity'];
type Format = ReturnType<typeof useMessageFormat>;

/** A character counts as a stale alt, and is offered for archiving, when nothing observed it for this long. */
const staleAltDays = 30;
const isStaleAlt = (observedAt: Date | string, now: Date) => now.getTime() - new Date(observedAt).getTime() > staleAltDays * 86_400_000;

const Group = ({ title, label, note, children }: { title: string; label: string; note?: string; children: ReactNode }) => (
    <div className='identity-review__group'>
        <h3 className='identity-review__heading'>{title}</h3>
        {note && <p className='identity-review__text identity-review__text--secondary'>{note}</p>}
        <ul aria-label={label} className='identity-review__list'>{children}</ul>
    </div>
);

const Row = ({ children, actions }: { children: ReactNode; actions: ReactNode }) => (
    <li className='identity-review__row'>
        <div className='identity-review__row-body'>{children}</div>
        <div className='identity-review__actions'>{actions}</div>
    </li>
);

interface SuggestionRowProps {
    suggestion: Suggestion;
    text: IdentityText;
    format: Format;
    busy: boolean;
    onLink: () => void;
    onDismiss: () => void;
}

/** One suggested link. Linking takes two steps: the second states what will happen and is the confirmation. */
const SuggestionRow = ({ suggestion, text, format, busy, onLink, onDismiss }: SuggestionRowProps) => {
    const [confirming, setConfirming] = useState(false);
    const { earlier, later } = suggestion;
    const names = { earlier: earlier.name.toString(), later: later.name.toString() };
    const described = format.fill(text.describe, { level: later.level ?? text.unknown, class: later.class ?? text.unknown });
    const actions = confirming ? <>
        <Button size='small' disabled={busy} onClick={onLink} label={text.confirm} />
        <Button size='small' variant='ghost' disabled={busy} onClick={() => setConfirming(false)} label={text.cancel} />
    </> : <>
        <Button size='small' variant='outline' disabled={busy} onClick={() => setConfirming(true)} label={text.link} />
        <Button size='small' variant='ghost' disabled={busy} onClick={onDismiss} label={text.dismiss} />
    </>;
    return (
        <Row actions={actions}>
            <p className='identity-review__text identity-review__text--strong'>{format.fill(text.suggestion, names)} · {described}</p>
            <p className='identity-review__text identity-review__text--secondary'>
                {format.fill(text.evidence, {
                    ...names,
                    earlierSeen: formatRelative(earlier.lastObservedAt, undefined, format.locale),
                    laterSeen: formatRelative(later.firstObservedAt, undefined, format.locale),
                })}
            </p>
            <div className='identity-review__tags'>
                {suggestion.nameChanged && <Tag severity='secondary' value={text.nameChanged} />}
                {suggestion.factionChanged && <Tag severity='secondary' value={text.factionChanged} />}
                {suggestion.otherCandidates > 0 && <Tag severity='warn' value={text.ambiguous} />}
            </div>
            {confirming && <div className='identity-review__confirm' role='alert'><Message severity='info' text={format.fill(text.confirmQuestion, names)} live={false} /></div>}
        </Row>
    );
};

interface ManualLinkProps {
    /** Entries that can be kept: everything on the roster, including one that already has aliases. */
    keepable: { id: string; name: string }[];
    /** Ids that cannot be linked away because other entries are linked to them. */
    keptIds: Set<string>;
    text: IdentityText;
    format: Format;
    busy: boolean;
    onLink: (keptCharacterId: string, aliasCharacterId: string) => Promise<boolean>;
}

/**
 * Links two entries the suggestions did not pair, such as a third name after a second rename. The same two steps as a
 * suggestion: choose, then confirm. An entry that already keeps aliases can be kept again but not linked away.
 */
const ManualLink = ({ keepable, keptIds, text, format, busy, onLink }: ManualLinkProps) => {
    const ids = useId();
    const [kept, setKept] = useState('');
    const [alias, setAlias] = useState('');
    const [confirming, setConfirming] = useState(false);
    const aliases = keepable.filter(character => character.id !== kept && !keptIds.has(character.id));
    const nameOf = (id: string) => keepable.find(character => character.id === id)?.name ?? '';
    const ready = kept !== '' && alias !== '' && kept !== alias && aliases.some(character => character.id === alias);
    const choose = (set: (value: string) => void) => (value: string) => {
        set(value);
        setConfirming(false);
    };
    const confirm = async () => {
        if (!(await onLink(kept, alias))) return;
        setAlias('');
        setConfirming(false);
    };
    return (
        <div className='identity-review__manual'>
            <h3 className='identity-review__heading'>{text.manualTitle}</h3>
            <p className='identity-review__text identity-review__text--secondary'>{text.manualNote}</p>
            <div className='identity-review__pickers'>
                <div className='identity-review__picker'>
                    <label id={`${ids}-keep-label`} htmlFor={`${ids}-keep`}>{text.manualKeep}</label>
                    <Dropdown<string | null> id={`${ids}-keep`} aria-labelledby={`${ids}-keep-label`} placeholder='' value={kept}
                        onChange={value => { if (value != null) choose(setKept)(value); }}
                        options={keepable.map(character => ({ value: character.id, label: character.name }))} />
                </div>
                <div className='identity-review__picker'>
                    <label id={`${ids}-alias-label`} htmlFor={`${ids}-alias`}>{text.manualAlias}</label>
                    <Dropdown<string | null> id={`${ids}-alias`} aria-labelledby={`${ids}-alias-label`} placeholder='' value={aliases.some(character => character.id === alias) ? alias : ''}
                        onChange={value => { if (value != null) choose(setAlias)(value); }}
                        options={aliases.map(character => ({ value: character.id, label: character.name }))} />
                </div>
                {confirming ? <>
                    <Button size='small' disabled={busy || !ready} onClick={confirm} label={text.confirm} />
                    <Button size='small' variant='ghost' disabled={busy} onClick={() => setConfirming(false)} label={text.cancel} />
                </> : <Button size='small' variant='outline' disabled={busy || !ready} onClick={() => setConfirming(true)} label={text.link} />}
            </div>
            {confirming && ready && <div role='alert'><Message severity='info' text={format.fill(text.confirmQuestion, { earlier: nameOf(kept), later: nameOf(alias) })} live={false} /></div>}
        </div>
    );
};

/**
 * Character identity hygiene (ADR 0160): suggested links to confirm or dismiss, confirmed links to undo, stale alts
 * to archive and archived characters to restore. Renders nothing when there is nothing to review.
 */
export const IdentityReviewPanel = withViewModel<IdentityReviewViewModel, { workspaceId: Guid }>(IdentityReviewViewModel, ({ viewModel: panel, props: { workspaceId } }) => {
    const { identity: text } = useTranslation(charactersText);
    const format = useMessageFormat();
    const heading = useId();
    const [review] = IdentityReviewForWorkspace.use({ workspaceId: workspaceId as never });
    const [roster] = CharactersInWorkspace.use({ workspaceId: workspaceId as never });
    const [link] = LinkCharacterIdentities.use();
    const [unlink] = UnlinkCharacterIdentities.use();
    const [dismiss] = DismissCharacterLinkSuggestion.use();
    const [archive] = ArchiveCharacter.use();
    const [restore] = RestoreCharacter.use();
    const { busy, failed } = panel;
    const run = (command: { execute: () => Promise<{ isSuccess: boolean }> }, values: Record<string, unknown>) => panel.run(command, workspaceId, values);

    const suggestions = review.isReady && review.hasData ? review.data?.suggestions ?? [] : [];
    const links = review.isReady && review.hasData ? review.data?.links ?? [] : [];
    const archived = review.isReady && review.hasData ? review.data?.archived ?? [] : [];
    const now = new Date();
    const active = roster.isReady && roster.hasData ? roster.data ?? [] : [];
    const stale = active.filter(character => !character.isDemo && isStaleAlt(character.lastObservedAt, now));
    // The roster holds no aliases, so every entry on it can be kept. Two entries are needed to link by hand.
    const keepable = active.map(character => ({ id: character.id.toString(), name: character.name.toString() }));
    const keptIds = new Set(links.map(({ kept }) => kept.id.toString()));
    const canLinkByHand = keepable.length > 1;
    if (suggestions.length + links.length + archived.length + stale.length === 0 && !canLinkByHand) return null;
    const ago = (value: Date | string | undefined) => formatRelative(value, undefined, format.locale);

    return (
        <Surface as='section' id='identity' className='identity-review' aria-labelledby={heading}>
            <h2 id={heading} className='identity-review__title'>{text.title}</h2>
            <p className='identity-review__text identity-review__text--secondary'>{text.note}</p>
            {failed && <Message severity='error' text={text.failed} />}
            {suggestions.length > 0 && <Group title={text.suggestionsTitle} label={text.suggestionsLabel}>
                {suggestions.map(suggestion => (
                    <SuggestionRow key={`${suggestion.earlier.id}:${suggestion.later.id}`} suggestion={suggestion} text={text} format={format} busy={busy}
                        onLink={() => run(link, { keptCharacterId: suggestion.earlier.id, aliasCharacterId: suggestion.later.id })}
                        onDismiss={() => run(dismiss, { earlierCharacterId: suggestion.earlier.id, laterCharacterId: suggestion.later.id })} />
                ))}
            </Group>}
            {canLinkByHand && <ManualLink keepable={keepable} keptIds={keptIds} text={text} format={format} busy={busy}
                onLink={(kept, alias) => run(link, { keptCharacterId: Guid.parse(kept), aliasCharacterId: Guid.parse(alias) })} />}
            {links.length > 0 && <Group title={text.linksTitle} label={text.linksLabel}>
                {links.map(({ kept, alias, linkedAt }) => (
                    <Row key={alias.id.toString()} actions={<Button size='small' variant='ghost' disabled={busy} label={text.unlink} onClick={() => run(unlink, { aliasCharacterId: alias.id })} />}>
                        <p className='identity-review__text'>{format.fill(text.linked, { alias: alias.name.toString(), kept: kept.name.toString(), when: ago(linkedAt) })}</p>
                    </Row>
                ))}
            </Group>}
            {stale.length > 0 && <Group title={text.staleTitle} label={text.staleLabel} note={text.staleNote}>
                {stale.map(character => (
                    <Row key={character.id.toString()} actions={<Button size='small' variant='ghost' disabled={busy} label={text.archive} onClick={() => run(archive, { characterId: character.id })} />}>
                        <p className='identity-review__text'>{format.fill(text.lastObserved, { name: character.name.toString(), when: ago(character.lastObservedAt) })}</p>
                    </Row>
                ))}
            </Group>}
            {archived.length > 0 && <Group title={text.archivedTitle} label={text.archivedLabel}>
                {archived.map(character => (
                    <Row key={character.id.toString()} actions={<Button size='small' variant='ghost' disabled={busy} label={text.restore} onClick={() => run(restore, { characterId: character.id })} />}>
                        <p className='identity-review__text'>{format.fill(text.lastObserved, { name: character.name.toString(), when: ago(character.lastObservedAt) })}</p>
                    </Row>
                ))}
            </Group>}
        </Surface>
    );
});
