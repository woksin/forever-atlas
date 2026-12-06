import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Box, Button, Checkbox, FormControlLabel, Stack, Typography } from '@mui/material';
import { Money, Panel } from '../../../Design/Planning';
import { QueryState } from '../../../Design/QueryState';
import { ExportAudience, ExportNotice } from '../../../Exporting/ExportNotice';
import { addonWaypointLimit } from '../../../Farming/GatherMate/Waypoints/waypointRoute';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { VendorRunForCharacter, type VendorRun } from './VendorRun';
import { vendorRunText } from './vendorRunText';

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
        return <Typography color='text.secondary'>{format.fill(text.exportLimit, { limit: addonWaypointLimit })}</Typography>;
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

    return <Stack spacing={0.5} alignItems='start'>
        <ExportNotice audience={ExportAudience.Private} />
        <Button variant='outlined' onClick={download}>{text.export}</Button>
        <Typography variant='caption' color='text.secondary'>{text.exportHelp}</Typography>
    </Stack>;
};

const stopKey = (stop: Stop) => JSON.stringify([stop.vendor, stop.zone]);

const CheckableStop = ({ stop, index, checked, toggle }: { stop: Stop; index: number; checked: Set<string>; toggle: (key: string) => void }) => {
    const text = useTranslation(vendorRunText);
    const format = useMessageFormat();
    return <Box component='li' sx={{ pb: 1.5 }}>
        <Typography variant='subtitle1' component='h3'>{format.fill(text.stop, { number: index + 1, vendor: stop.vendor })}</Typography>
        <Typography variant='body2' color='text.secondary'>
            {stop.zone}{!stop.position && ` · ${text.locationUnknown}`} · {format.fill(text.seenAt, { time: format.dateTime(stop.observedAt) })}
        </Typography>
        <Stack>
            {stop.items.map(item => {
                const key = JSON.stringify([stopKey(stop), item.itemId, item.restockQuantity, item.workshopQuantity, item.purchaseQuantity]);
                const name = item.name || format.fill(text.itemFallback, { id: item.itemId });
                return <FormControlLabel key={key} disableTypography control={<Checkbox checked={checked.has(key)} onChange={() => toggle(key)} />} label={
                    <Box>
                        <Typography component='span'>{format.fill(text.line, { quantity: format.number(item.purchaseQuantity), name })} · </Typography>
                        <Money copper={item.costCopper} unknown={text.costUnknown} />
                        <Typography variant='body2' color='text.secondary'>{format.fill(text.needed, {
                            restock: format.number(item.restockQuantity), workshop: format.number(item.workshopQuantity),
                        })}</Typography>
                    </Box>
                } />;
            })}
        </Stack>
    </Box>;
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
        {run.unroutedItemCount > 0 && <Typography color='text.secondary'>
            {format.fill(text.skipped, { count: format.number(run.unroutedItemCount) })}
        </Typography>}
        {run.stops.length === 0 ? <Typography role='status' color='text.secondary'>{text.empty}</Typography> : <>
            <Typography component='div'>{text.total}: <Money copper={run.totalCopper} unknown={text.costUnknown} /></Typography>
            <Box component='ol' sx={{ m: 0, p: 0, listStyle: 'none' }}>
                {run.stops.map((stop, index) => <CheckableStop key={stopKey(stop)} stop={stop} index={index} checked={checked} toggle={toggle} />)}
            </Box>
            {!run.isDemo && <RouteExport workspaceId={workspaceId} stops={run.stops} />}
        </>}
    </>;
};

export const VendorRunSection = ({ workspaceId, characterId }: { workspaceId: Guid; characterId?: Guid }) => {
    const text = useTranslation(vendorRunText);
    const [result] = VendorRunForCharacter.when(!!characterId).use(characterId ? { workspaceId, characterId } : undefined);
    const run = result.data?.[0];
    return <Panel title={text.title}>
        <Typography color='text.secondary'>{text.basis}</Typography>
        <Typography variant='body2' color='text.secondary'>{text.heuristic}</Typography>
        {characterId ? <QueryState {...result} isEmpty={result.hasData && !run} emptyMessage={text.empty}>
            {run && <Checklist key={run.characterId.toString()} workspaceId={workspaceId} run={run} />}
        </QueryState> : <Typography role='status' color='text.secondary'>{text.pickCharacter}</Typography>}
    </Panel>;
};
