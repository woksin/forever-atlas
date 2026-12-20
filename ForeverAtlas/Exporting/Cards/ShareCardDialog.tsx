// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useEffect, useMemo, useState } from 'react';
import { renderToStaticMarkup } from 'react-dom/server';
import { useLocale, useTranslation } from '@cratis/arc.react';
import { Button, Checkbox } from '@cratis/components/Common';
import { Dialog, DialogInitialFocus } from '@cratis/components/Dialogs';
import { Message } from '@cratis/components/Display';
import type { Guid } from '@cratis/fundamentals';
import { CharactersInWorkspace } from '../../Characters/Roster/Directory/Directory';
import { levelingText } from '../../Progression/Leveling/levelingText';
import { featsText } from '../../Recap/Feats/featsText';
import { ExportAudience, ShareableTextPreview } from '../ExportNotice';
import { buildCardFields } from './cardFields';
import type { ShareCardRosterEntry, ShareCardSource } from './cardFields';
import { cardHeight, CardTemplate, cardWidth, includedFields, presentCard } from './cardTemplates';
import { cardText } from './cardText';
import { renderCardPng } from './renderCardPng';
import type { CardPng } from './renderCardPng';
import './ShareCardDialog.css';

interface ShareCardProps {
    workspaceId: Guid;
    source?: ShareCardSource;
    roster?: readonly ShareCardRosterEntry[];
}

const emptyRoster: readonly ShareCardRosterEntry[] = [];
type Presentation = ReturnType<typeof presentCard>;

const useCardPng = (svg?: string) => {
    const [state, setState] = useState<{ svg: string; image?: CardPng }>();
    useEffect(() => {
        if (!svg) return;
        let discarded = false;
        const render = async () => {
            try {
                const image = await renderCardPng(svg);
                if (!discarded) setState({ svg, image });
            } catch {
                if (!discarded) setState({ svg });
            }
        };
        void render();
        return () => { discarded = true; };
    }, [svg]);
    // An older render is never shown or exportable after the visible fields change.
    return state?.svg === svg ? state : undefined;
};

const CardPreview = ({ card, image }: { card: Presentation; image: CardPng }) => {
    const text = useTranslation(cardText);
    const [copyStatus, setCopyStatus] = useState<'copied' | 'copyFailed'>();
    const canCopy = typeof ClipboardItem !== 'undefined' && typeof navigator.clipboard?.write === 'function';
    const copy = async () => {
        try {
            await navigator.clipboard.write([new ClipboardItem({ 'image/png': image.blob })]);
            setCopyStatus('copied');
        } catch {
            setCopyStatus('copyFailed');
        }
    };
    return <div className='share-card__preview' data-export-audience={ExportAudience.Shareable}>
        <img className='share-card__image' src={image.url} width={cardWidth} height={cardHeight} alt={text.preview} />
        <strong>{text.included}</strong>
        <ShareableTextPreview value={includedFields(card)} />
        <div className='share-card__actions'>
            <a href={image.url} download='forever-atlas-card.png'>{text.download}</a>
            {canCopy && <Button label={text.copy} onClick={() => void copy()} />}
        </div>
        {!canCopy && <p>{text.copyUnavailable}</p>}
        {copyStatus && <p role='status'>{text[copyStatus]}</p>}
    </div>;
};

const useCardRoster = (workspaceId: Guid, roster?: readonly ShareCardRosterEntry[]) => {
    const [directory] = CharactersInWorkspace.when(roster === undefined).use({ workspaceId });
    if (roster) return roster;
    if (!directory.isAuthorized || !directory.isSuccess) return emptyRoster;
    return directory.isReady ? directory.data : undefined;
};

const RenderedCard = ({ card }: { card: Presentation }) => {
    const text = useTranslation(cardText);
    const svg = useMemo(() => renderToStaticMarkup(<CardTemplate card={card} />), [card]);
    const result = useCardPng(svg);
    if (!result) return <p role='status'>{text.rendering}</p>;
    if (!result.image) return <div role='alert'><Message severity='error' live={false} text={text.renderFailed} /></div>;
    return <CardPreview card={card} image={result.image} />;
};

export const ShareCardDialog = ({ workspaceId, source, roster, onClose }: ShareCardProps & { onClose: () => void }) => {
    const text = useTranslation(cardText);
    const feats = useTranslation(featsText);
    const { played } = useTranslation(levelingText);
    const locale = useLocale()?.formatLocale ?? 'en';
    const [names, setNames] = useState(false);
    const [gold, setGold] = useState(false);
    const characters = useCardRoster(workspaceId, roster);
    const card = useMemo(() => source && characters && presentCard(
        buildCardFields(workspaceId, characters, source, { includeNames: names, includeGold: gold }), { text, locale, played, feats }),
    [source, workspaceId, characters, names, gold, text, locale, played, feats]);
    return <Dialog title={text.open} width='min(46rem, 96vw)' buttons={null} dismissable initialFocus={DialogInitialFocus.Content}
        hideGlobalHeaderActions closeAriaLabel={text.close} onClose={onClose}>
        <p>{text.sharing}</p>
        <div className='share-card__options'>
            <Checkbox label={text.includeNames} checked={names} disabled={!card} onChange={setNames} />
            {source?.kind !== 'wrapped' && <Checkbox label={text.includeGold} checked={gold} disabled={!card} onChange={setGold} />}
        </div>
        {card ? <RenderedCard card={card} /> : <p role='status'>{text.loading}</p>}
    </Dialog>;
};

export const ShareCardButton = (props: ShareCardProps) => {
    const text = useTranslation(cardText);
    const [open, setOpen] = useState(false);
    return <>
        <Button size='small' variant='outline' label={text.open} onClick={() => setOpen(true)} />
        {open && <ShareCardDialog {...props} onClose={() => setOpen(false)} />}
    </>;
};
