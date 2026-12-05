import { Alert, Box, Typography } from '@mui/material';
import { useTranslation } from '@cratis/arc.react';
import { formatInstant } from '../../../Content/labels';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { formatCopper } from '../../../Design/format';
import { ForecastEventAdjustment } from '../Viewing/ViewingClient';
import { scenarioText } from '../../scenarioText';
import { useForecastLabels } from '../../useForecastLabels';
import { ForecastScenarioView } from './Scenarios';

export const ForecastScenarios = ({ adjustment, scenarios }: { adjustment?: ForecastEventAdjustment; scenarios?: ForecastScenarioView }) => {
    const text = useTranslation(scenarioText);
    const format = useMessageFormat();
    const { percent } = useForecastLabels();
    const money = (copper: number) => formatCopper(copper, format.locale);
    const analog = scenarios?.analog;
    const calendar = scenarios?.calendar ?? [];
    return (
        <Box sx={{ display: 'grid', gap: 1 }}>
            {adjustment && <Alert severity='info'>
                <Typography variant='body2'>{adjustment.applied ? text.applied : text.notApplied}</Typography>
                <Typography variant='body2'>{format.fill(text.eventBand, {
                    low: money(adjustment.range.q10), high: money(adjustment.range.q90),
                    events: adjustment.events.map(event => [event.label, formatInstant(event.effectiveAt)].filter(Boolean).join(' · ')).join(', '),
                })}</Typography>
                <Typography variant='caption'>{format.fill(text.evidence, {
                    cutoffs: adjustment.evaluated, events: adjustment.historicalEvents,
                    adjusted: percent(adjustment.adjustedRelativeError), control: percent(adjustment.controlRelativeError),
                    adjustedCoverage: percent(adjustment.adjustedCoverage), controlCoverage: percent(adjustment.controlCoverage),
                })}</Typography>
            </Alert>}
            {scenarios?.isColdStart && <Alert severity='warning'>
                <Typography variant='body2'>{text.analog}</Typography>
                {analog ? format.fill(text.analogRange, { low: percent(analog.lowReturn), high: percent(analog.highReturn),
                    itemClass: analog.classId, subclass: analog.subclassId, from: analog.itemLevelFrom, to: analog.itemLevelTo, peers: analog.peers.join(', ') })
                    : text.noAnalogs}
            </Alert>}
            {calendar.length > 0 && <Alert severity='info'>
                <Typography variant='body2'>{text.calendar}</Typography>
                <Box component='ul' sx={{ m: 0, pl: 2 }}>
                    {calendar.map(row => <Typography key={`${row.kind}:${row.label}:${row.at}`} component='li' variant='body2'>
                        {format.fill(text.calendarRange, { event: row.kind === 'daily' ? text.daily : row.kind === 'weekly' ? text.weekly : row.label,
                            time: formatInstant(row.at), low: money(row.lowCopper), high: money(row.highCopper) })}
                    </Typography>)}
                </Box>
            </Alert>}
        </Box>
    );
};
