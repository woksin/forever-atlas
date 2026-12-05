// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { type ReactNode, useId, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Alert, Box, Button, Chip, MenuItem, Paper, TextField, Typography } from '@mui/material';
import { formatRelative } from '../../../Design/format';
import { panelPadding } from '../../../Design/responsive';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { CharactersInWorkspace } from '../../Roster/Directory/Directory';
import { CharactersText, charactersText } from '../../charactersText';
import { ArchiveCharacter } from '../Archiving/Archiving';
import { DismissCharacterLinkSuggestion } from '../Dismissing/Dismissing';
import { LinkCharacterIdentities } from '../Linking/Linking';
import { RestoreCharacter } from '../Restoring/Restoring';
import { UnlinkCharacterIdentities } from '../Unlinking/Unlinking';
import { IdentityReviewForWorkspace } from './Review';

type Review = ReturnType<typeof IdentityReviewForWorkspace.use>[0]['data'];
type Suggestion = Review['suggestions'][number];
type IdentityText = CharactersText['identity'];
type Format = ReturnType<typeof useMessageFormat>;

/** A character counts as a stale alt, and is offered for archiving, when nothing observed it for this long. */
const staleAltDays = 30;
const isStaleAlt = (observedAt: Date | string, now: Date) => now.getTime() - new Date(observedAt).getTime() > staleAltDays * 86_400_000;

const Group = ({ title, label, note, children }: { title: string; label: string; note?: string; children: ReactNode }) => (
    <Box sx={{ display: 'flex', flexDirection: 'column', gap: 0.75, minWidth: 0 }}>
        <Typography component='h3' variant='subtitle1' sx={{ fontWeight: 700 }}>{title}</Typography>
        {note && <Typography variant='body2' color='text.secondary'>{note}</Typography>}
        <Box component='ul' aria-label={label} sx={{ listStyle: 'none', m: 0, p: 0, display: 'grid', gap: 1 }}>{children}</Box>
    </Box>
);

const Row = ({ children, actions }: { children: ReactNode; actions: ReactNode }) => (
    <Box component='li' sx={{ display: 'flex', flexWrap: 'wrap', alignItems: 'center', justifyContent: 'space-between', gap: 1, minWidth: 0 }}>
        <Box sx={{ minWidth: 0, overflowWrap: 'anywhere' }}>{children}</Box>
        <Box sx={{ display: 'flex', flexWrap: 'wrap', gap: 1 }}>{actions}</Box>
    </Box>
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
        <Button size='small' variant='contained' disabled={busy} onClick={onLink}>{text.confirm}</Button>
        <Button size='small' disabled={busy} onClick={() => setConfirming(false)}>{text.cancel}</Button>
    </> : <>
        <Button size='small' variant='outlined' disabled={busy} onClick={() => setConfirming(true)}>{text.link}</Button>
        <Button size='small' disabled={busy} onClick={onDismiss}>{text.dismiss}</Button>
    </>;
    return (
        <Row actions={actions}>
            <Typography sx={{ fontWeight: 700 }}>{format.fill(text.suggestion, names)} · {described}</Typography>
            <Typography variant='body2' color='text.secondary'>
                {format.fill(text.evidence, {
                    ...names,
                    earlierSeen: formatRelative(earlier.lastObservedAt, undefined, format.locale),
                    laterSeen: formatRelative(later.firstObservedAt, undefined, format.locale),
                })}
            </Typography>
            <Box sx={{ display: 'flex', flexWrap: 'wrap', gap: 0.5, mt: 0.5 }}>
                {suggestion.nameChanged && <Chip size='small' variant='outlined' label={text.nameChanged} />}
                {suggestion.factionChanged && <Chip size='small' variant='outlined' label={text.factionChanged} />}
                {suggestion.otherCandidates > 0 && <Chip size='small' color='warning' label={text.ambiguous} />}
            </Box>
            {confirming && <Alert severity='info' sx={{ mt: 1 }}>{format.fill(text.confirmQuestion, names)}</Alert>}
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
        <Box sx={{ display: 'flex', flexDirection: 'column', gap: 1, minWidth: 0 }}>
            <Typography component='h3' variant='subtitle1' sx={{ fontWeight: 700 }}>{text.manualTitle}</Typography>
            <Typography variant='body2' color='text.secondary'>{text.manualNote}</Typography>
            <Box sx={{ display: 'flex', flexWrap: 'wrap', alignItems: 'center', gap: 1 }}>
                <TextField select size='small' label={text.manualKeep} value={kept} onChange={event => choose(setKept)(event.target.value)} sx={{ minWidth: 200 }}>
                    {keepable.map(character => <MenuItem key={character.id} value={character.id}>{character.name}</MenuItem>)}
                </TextField>
                <TextField select size='small' label={text.manualAlias} value={aliases.some(character => character.id === alias) ? alias : ''}
                    onChange={event => choose(setAlias)(event.target.value)} sx={{ minWidth: 200 }}>
                    {aliases.map(character => <MenuItem key={character.id} value={character.id}>{character.name}</MenuItem>)}
                </TextField>
                {confirming ? <>
                    <Button size='small' variant='contained' disabled={busy || !ready} onClick={confirm}>{text.confirm}</Button>
                    <Button size='small' disabled={busy} onClick={() => setConfirming(false)}>{text.cancel}</Button>
                </> : <Button size='small' variant='outlined' disabled={busy || !ready} onClick={() => setConfirming(true)}>{text.link}</Button>}
            </Box>
            {confirming && ready && <Alert severity='info'>{format.fill(text.confirmQuestion, { earlier: nameOf(kept), later: nameOf(alias) })}</Alert>}
        </Box>
    );
};

/**
 * Character identity hygiene (ADR 0160): suggested links to confirm or dismiss, confirmed links to undo, stale alts
 * to archive and archived characters to restore. Renders nothing when there is nothing to review.
 */
export const IdentityReviewPanel = ({ workspaceId }: { workspaceId: Guid }) => {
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
    const [busy, setBusy] = useState(false);
    const [failed, setFailed] = useState(false);

    const run = async (command: { execute: () => Promise<{ isSuccess: boolean }> }, values: Record<string, unknown>) => {
        setBusy(true);
        setFailed(false);
        Object.assign(command, { workspaceId, ...values });
        try {
            const succeeded = (await command.execute()).isSuccess;
            setFailed(!succeeded);
            return succeeded;
        } catch {
            setFailed(true);
            return false;
        } finally {
            setBusy(false);
        }
    };

    const suggestions = review.hasData ? review.data?.suggestions ?? [] : [];
    const links = review.hasData ? review.data?.links ?? [] : [];
    const archived = review.hasData ? review.data?.archived ?? [] : [];
    const now = new Date();
    const active = roster.hasData ? roster.data ?? [] : [];
    const stale = active.filter(character => !character.isDemo && isStaleAlt(character.lastObservedAt, now));
    // The roster holds no aliases, so every entry on it can be kept. Two entries are needed to link by hand.
    const keepable = active.map(character => ({ id: character.id.toString(), name: character.name.toString() }));
    const keptIds = new Set(links.map(({ kept }) => kept.id.toString()));
    const canLinkByHand = keepable.length > 1;
    if (suggestions.length + links.length + archived.length + stale.length === 0 && !canLinkByHand) return null;
    const ago = (value: Date | string | undefined) => formatRelative(value, undefined, format.locale);

    return (
        <Paper id='identity' component='section' variant='outlined' aria-labelledby={heading} sx={{ p: panelPadding, minWidth: 0, display: 'flex', flexDirection: 'column', gap: 2 }}>
            <Typography id={heading} component='h2' variant='h6'>{text.title}</Typography>
            <Typography variant='body2' color='text.secondary'>{text.note}</Typography>
            {failed && <Alert severity='error'>{text.failed}</Alert>}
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
                    <Row key={alias.id.toString()} actions={<Button size='small' disabled={busy} onClick={() => run(unlink, { aliasCharacterId: alias.id })}>{text.unlink}</Button>}>
                        <Typography>{format.fill(text.linked, { alias: alias.name.toString(), kept: kept.name.toString(), when: ago(linkedAt) })}</Typography>
                    </Row>
                ))}
            </Group>}
            {stale.length > 0 && <Group title={text.staleTitle} label={text.staleLabel} note={text.staleNote}>
                {stale.map(character => (
                    <Row key={character.id.toString()} actions={<Button size='small' disabled={busy} onClick={() => run(archive, { characterId: character.id })}>{text.archive}</Button>}>
                        <Typography>{format.fill(text.lastObserved, { name: character.name.toString(), when: ago(character.lastObservedAt) })}</Typography>
                    </Row>
                ))}
            </Group>}
            {archived.length > 0 && <Group title={text.archivedTitle} label={text.archivedLabel}>
                {archived.map(character => (
                    <Row key={character.id.toString()} actions={<Button size='small' disabled={busy} onClick={() => run(restore, { characterId: character.id })}>{text.restore}</Button>}>
                        <Typography>{format.fill(text.lastObserved, { name: character.name.toString(), when: ago(character.lastObservedAt) })}</Typography>
                    </Row>
                ))}
            </Group>}
        </Paper>
    );
};
