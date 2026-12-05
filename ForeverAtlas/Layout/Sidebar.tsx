// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Box, Chip, List, ListItemButton, ListItemIcon, ListItemText, ListSubheader, Typography } from '@mui/material';
import { NavLink, useMatch } from 'react-router-dom';
import { useTranslation } from '@cratis/arc.react';
import { useMessageFormat } from '../Localization/useMessageFormat';
import { dataQualityPath, useDataQuality } from '../Settings/DataQuality/DataQualityContext';
import { dataQualityText } from '../Settings/DataQuality/dataQualityText';
import { AtlasMark } from './AtlasMark';
import { navigationGroups, useNavigation } from './navigation';
import { layoutText } from './layoutText';
import { SavedViewsNavigation } from './SavedViews/SavedViewsNavigation';

export interface SidebarProps {
    /** Called after a navigation link is activated (closes the drawer on small screens). */
    onNavigate?: () => void;
}

export const Sidebar = ({ onNavigate }: SidebarProps) => {
    const { shell, navGroup } = useTranslation(layoutText);
    const { navigationItems } = useNavigation();
    const dataQualityActive = !!useMatch(dataQualityPath);
    const { issues } = useDataQuality();
    const { title, countOne, countOther } = useTranslation(dataQualityText);
    const { fill, number } = useMessageFormat();
    const count = issues.length;
    const qualityLabel = count ? fill(count === 1 ? countOne : countOther, { name: title, count }) : undefined;

    return (
        <Box component='nav' aria-label={shell.primaryNavigation} sx={{ display: 'flex', flexDirection: 'column', height: '100%', bgcolor: 'var(--atlas-navigation)', px: 1.5, pt: 2.5, pb: 2, overflowY: 'auto' }}>
            <Box sx={{ display: 'flex', alignItems: 'center', gap: 1.25, px: 1, pb: 2.5, color: 'primary.main' }}>
                <AtlasMark />
                <Box>
                    <Typography component='div' sx={{ fontSize: 17, fontWeight: 700, letterSpacing: '-0.03em', lineHeight: 1.2, color: 'text.primary' }}>{shell.brand}</Typography>
                    <Typography component='div' sx={{ fontSize: 10, textTransform: 'uppercase', letterSpacing: '0.14em', color: 'text.disabled' }}>{shell.tagline}</Typography>
                </Box>
            </Box>
            <SavedViewsNavigation onNavigate={onNavigate} />
            {navigationGroups.map(group => (
                <List key={group} dense disablePadding subheader={
                    <ListSubheader disableSticky sx={{ bgcolor: 'transparent', lineHeight: 1.5, px: 1.25, pt: 1.75, pb: 0.75, fontSize: 10, fontWeight: 700, letterSpacing: '0.14em', textTransform: 'uppercase', color: 'text.disabled' }}>{navGroup[group]}</ListSubheader>
                }>
                    {navigationItems.filter(item => item.group === group).map(item => (
                        <ListItemButton
                            key={item.path}
                            component={NavLink}
                            to={item.path}
                            end={item.end || (dataQualityActive && item.path === '/settings')}
                            onClick={onNavigate}
                            aria-label={item.path === dataQualityPath ? qualityLabel : undefined}
                            sx={{
                                gap: 1.25, borderRadius: '7px', border: '1px solid transparent', my: '1px', py: 1, color: 'text.secondary',
                                '&:hover': { bgcolor: 'var(--atlas-elevated)', color: 'text.primary' },
                                '&.active': { bgcolor: 'var(--atlas-soft)', color: 'primary.main', fontWeight: 700, borderColor: 'color-mix(in srgb, var(--atlas-primary) 24%, transparent)' },
                            }}
                        >
                            <ListItemIcon sx={{ minWidth: 0, color: 'inherit' }}><item.icon size={18} aria-hidden='true' /></ListItemIcon>
                            <ListItemText primary={item.label} slotProps={{ primary: { sx: { fontSize: 13, fontWeight: 'inherit' } } }} />
                            {item.path === dataQualityPath && count > 0 && <Chip aria-hidden='true' size='small' color='warning' label={number(count)} />}
                            {item.tag && <Typography component='span' sx={{ ml: 'auto', fontSize: 10, color: 'text.disabled' }}>{item.tag}</Typography>}
                        </ListItemButton>
                    ))}
                </List>
            ))}
            <Box sx={{ mt: 'auto', pt: 1.75, px: 1, borderTop: '1px solid var(--atlas-border)', display: 'flex', alignItems: 'center', gap: 1 }}>
                <Box aria-hidden='true' sx={{ width: 7, height: 7, borderRadius: '50%', bgcolor: 'success.main', flex: 'none' }} />
                <Box>
                    <Typography component='div' sx={{ fontSize: 12, fontWeight: 700 }}>{shell.localWorkspace}</Typography>
                    <Typography component='div' sx={{ fontSize: 12, color: 'text.disabled' }}>{shell.offline}</Typography>
                </Box>
            </Box>
        </Box>
    );
};
