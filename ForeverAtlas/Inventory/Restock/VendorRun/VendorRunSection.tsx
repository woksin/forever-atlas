import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Button, Checkbox } from '@cratis/components/Common';
import { Money, Panel } from '../../../Design/Planning';
import { QueryState } from '../../../Design/QueryState';
import { ExportAudience, ExportNotice } from '../../../Exporting/ExportNotice';
import { addonWaypointLimit } from '../../../Farming/GatherMate/Waypoints/waypointRoute';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import type { ItemNames } from '../../ItemCatalog/Listing/ItemLabel';
import { SubstitutionNeeds, confirmedReplacement, needKey, type ReplacementChoices } from '../Substitutions/SubstitutionNeeds';
import { VendorRunForCharacter, type VendorRun } from './VendorRun';
import { vendorRunText } from './vendorRunText';
import '../../inventory.css';

type Stop = VendorRun['stops'][number];

const routeLabel = (name: string, number: number) => {
    const safe = name.normalize('NFKD').replace(/[^\x20-\x7E]|\|/g, '').trim();
    return `${number}. ${safe}`.trim().slice(0, 96);
};

const RouteExport = ({ workspaceId, stops }: { workspaceId: Guid; stops: Stop[] }) => {
    const text = useTranslation(vendorRunText);
    const format = useMessageFormat();
    const waypoints = stops.flatMap(({ position, vendor }, index) => position ? [{
        mapId: position.mapId, x: position.x, y: position.y, label: routeLabel(vendor, index + 1),
    }] : []);
    if (waypoints.length === 0) return null;
    if (waypoints.length > addonWaypointLimit) {
        return <p className='inventory-secondary'>{format.fill(text.exportLimit, { limit: addonWaypointLimit })}</p>;
    }

    const download = () => {
        const generatedAt = Math.floor(Date.now() / 1000);
        const route = { schema: 1, generatedAt, expiresAt: generatedAt + 86_400, scope: { workspaceId: workspaceId.toString() }, waypoints };
        const url = URL.createObjectURL(new Blob([JSON.stringify(route)], { type: 'application/json' }));
        const link = document.createElement('a');
        link.href = url;
        link.download = 'forever-atlas-route.json';
        try {
            document.body.append(link);
            link.click();
        } finally {
            link.remove();
            setTimeout(() => URL.revokeObjectURL(url), 1000);
        }
    };

    return <div className='inventory-stack inventory-stack--tight inventory-stack--start'>
        <ExportNotice audience={ExportAudience.Private} />
        <Button variant='outline' onClick={download}>{text.export}</Button>
        <span className='inventory-caption'>{text.exportHelp}</span>
    </div>;
};

const stopKey = (stop: Stop) => JSON.stringify([stop.vendor, stop.zone]);

const CheckableStop = ({ stop, index, checked, toggle }: { stop: Stop; index: number; checked: Set<string>; toggle: (key: string) => void }) => {
    const text = useTranslation(vendorRunText);
    const format = useMessageFormat();
    return <li className='inventory-stop'>
        <h3 className='inventory-subtitle'>{format.fill(text.stop, { number: index + 1, vendor: stop.vendor })}</h3>
        <p className='inventory-body inventory-secondary'>
            {stop.zone}{!stop.position && ` · ${text.locationUnknown}`} · {format.fill(text.seenAt, { time: format.dateTime(stop.observedAt) })}
        </p>
        <div className='inventory-stack'>
            {stop.items.map(item => {
                const key = JSON.stringify([stopKey(stop), item.itemId, item.restockQuantity, item.workshopQuantity, item.purchaseQuantity]);
                const name = item.name || format.fill(text.itemFallback, { id: item.itemId });
                return <Checkbox key={key} checked={checked.has(key)} onChange={() => toggle(key)} label={
                    <span>
                        <span>{format.fill(text.line, { quantity: format.number(item.purchaseQuantity), name })} · </span>
                        <Money copper={item.costCopper} unknown={text.costUnknown} />
                        <span className='inventory-body inventory-secondary inventory-caption--block'>{format.fill(text.needed, {
                            restock: format.number(item.restockQuantity), workshop: format.number(item.workshopQuantity),
                        })}</span>
                    </span>
                } />;
            })}
        </div>
    </li>;
};

const Checklist = ({ workspaceId, run }: { workspaceId: Guid; run: VendorRun }) => {
    const text = useTranslation(vendorRunText);
    const format = useMessageFormat();
    const [checked, setChecked] = useState(() => new Set<string>());
    const toggle = (key: string) => setChecked(previous => {
        const next = new Set(previous);
        if (!next.delete(key)) next.add(key);
        return next;
    });

    return <>
        {run.unroutedItemCount > 0 && <p className='inventory-secondary'>
            {format.fill(text.skipped, { count: format.number(run.unroutedItemCount) })}
        </p>}
        {run.stops.length === 0 ? (run.substitutions?.length ? null : <p role='status' className='inventory-secondary'>{text.empty}</p>) : <>
            <div>{text.total}: <Money copper={run.totalCopper} unknown={text.costUnknown} /></div>
            <ol className='inventory-list inventory-list--plain'>
                {run.stops.map((stop, index) => <CheckableStop key={stopKey(stop)} stop={stop} index={index} checked={checked} toggle={toggle} />)}
            </ol>
            {!run.isDemo && <RouteExport workspaceId={workspaceId} stops={run.stops} />}
        </>}
    </>;
};

type VendorRunProps = { workspaceId: Guid; characterId?: Guid; names?: ItemNames };

export const VendorRunSection = (props: VendorRunProps) =>
    <WorkspaceVendorRun key={`${props.workspaceId}:${props.characterId}`} {...props} />;

const WorkspaceVendorRun = ({ workspaceId, characterId, names }: VendorRunProps) => {
    const text = useTranslation(vendorRunText);
    const [choices, setChoices] = useState<ReplacementChoices>({});
    const [confirmed, setConfirmed] = useState('');
    const [result] = VendorRunForCharacter.when(!!characterId).use(characterId ? { workspaceId, characterId, confirmed } : undefined);
    const run = result.data?.[0];
    const options = run?.substitutions ?? [];
    const choose = (key: string, item?: number) => {
        const next = { ...choices };
        if (item === undefined) delete next[key];
        else next[key] = item;
        setChoices(next);
        setConfirmed(options.flatMap(({ need, routableItems }) => {
            const choice = confirmedReplacement(need, next);
            return choice && routableItems.includes(choice.itemId) ? [`${need.group.id}:${choice.itemId}:${choice.quantity}:${need.target}:${need.group.itemIds.join('.')}`] : [];
        }).join(','));
    };
    return <Panel title={text.title}>
        <p className='inventory-secondary'>{text.basis}</p>
        <p className='inventory-body inventory-secondary'>{text.heuristic}</p>
        {characterId ? <QueryState {...result} hasData={result.hasData} isEmpty={result.hasData && !run} emptyMessage={text.empty}>
            {options.length > 0 && <SubstitutionNeeds workspaceId={workspaceId} characterId={characterId} needs={options.map(option => option.need)} names={names}
                routable={new Map(options.map(option => [needKey(option.need), option.routableItems]))} choices={choices} onChoice={choose} />}
            {run && <Checklist key={run.characterId.toString()} workspaceId={workspaceId} run={run} />}
        </QueryState> : <p role='status' className='inventory-secondary'>{text.pickCharacter}</p>}
    </Panel>;
};
