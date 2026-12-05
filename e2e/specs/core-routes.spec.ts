import AxeBuilder from '@axe-core/playwright';
import { expect, test, type Locator, type Page } from '@playwright/test';
import { readFile } from 'node:fs/promises';

type Mode = 'demo' | 'real';
type Workspace = { id: string; name: string };
type Route = {
    path: string;
    title: string;
    action: (main: Locator, mode: Mode) => Locator;
    ready?: (main: Locator, mode: Mode) => Locator;
};

const link = (main: Locator, name: string) => main.getByRole('link', { name, exact: true });
const textbox = (main: Locator, name: string) => main.getByRole('textbox', { name, exact: true });
const routes: Route[] = [
    {
        path: '/today', title: 'Your command center',
        action: (main, mode) => link(main, mode === 'demo' ? 'Data coverage' : 'Import SavedVariables'),
    },
    {
        path: '/agenda', title: 'Agenda',
        action: main => link(main, 'See the next seven days'),
        ready: (main, mode) => mode === 'demo' ? main.getByText('Sample supply cache', { exact: true }) : main.getByText(/^Nothing tracked yet\./),
    },
    {
        path: '/inventory', title: 'Inventory',
        action: (main, mode) => mode === 'demo' ? textbox(main, 'Search item name, item ID or character') : link(main, 'Import SavedVariables'),
    },
    {
        path: '/market', title: 'Market',
        action: (main, mode) => mode === 'demo'
            ? textbox(main, 'Search by name or item id')
            : main.getByRole('tab', { name: 'Screener', exact: true }),
        ready: (main, mode) => {
            const prices = main.getByRole('table', { name: 'Market prices' });
            return mode === 'demo' ? prices : prices.or(main.getByText(/^No market data has been loaded\./)).first();
        },
    },
    {
        path: '/workshop', title: 'Workshop',
        action: (main, mode) => mode === 'demo' ? textbox(main, 'Find a recipe or output') : link(main, 'Import SavedVariables'),
    },
    {
        path: '/progression', title: 'Progression',
        action: (main, mode) => mode === 'demo'
            ? main.getByRole('button', { name: 'Gear', exact: true }).first()
            : main.getByRole('tab', { name: 'Overview', exact: true }),
        ready: (main, mode) => mode === 'demo' ? main.getByRole('heading', { name: 'Demo Aster', exact: true }) : main.getByText(/^No characters yet\./),
    },
    {
        path: '/ledger', title: 'Ledger',
        action: main => textbox(main.getByRole('region', { name: 'Record a cash flow' }), 'Amount (g)'),
        ready: (main, mode) => mode === 'demo' ? main.getByText('Sample data', { exact: true }).first() : main.getByText(/^Nothing recorded yet\./),
    },
    {
        path: '/settings', title: 'Settings',
        action: main => link(main, 'Open setup wizard'),
        ready: (main, mode) => mode === 'demo'
            ? main.getByRole('table', { name: 'Import history' }).getByText('DEMO DATA', { exact: true })
            : main.getByText(/^No imports yet\./),
    },
    {
        path: '/welcome', title: 'Welcome to Forever Atlas',
        action: main => main.getByRole('button', { name: 'Next', exact: true }),
    },
];

// Provenance chips driven by the workspace, import, character, market and ledger flags.
const demoMarker = /^(demo data|sample data|fixture data|demo workspace)$/i;
// Distinctive values from LoadDemoWorkspace, not wording in the app's seed/import prompts.
const demoValue = /Demo (Aster|Ember|Quill)|Sample Token|Sample supply cache|Sample: check expedition supplies|Sample bolts for the expedition|EU · Demo · (Alliance|Horde)/;

const reachByTab = async (page: Page, action: Locator) => {
    await expect(action).toBeVisible();
    for (let attempt = 0; attempt < 120; attempt++) {
        await page.keyboard.press('Tab');
        if (await action.evaluate(element => element === document.activeElement)) return;
    }
    await expect(action, 'Primary action should be reachable by Tab from main content').toBeFocused();
};

const modes: Mode[] = ['demo', 'real'];
for (const mode of modes) {
    for (const route of routes) {
        test(`${mode}: ${route.title}`, async ({ page, colorScheme }, testInfo) => {
            const workspaces: Record<Mode, Workspace> = JSON.parse(await readFile('.playwright/workspaces.json', 'utf8'));
            const workspace = workspaces[mode];
            const errors: string[] = [];
            page.on('console', message => { if (message.type() === 'error') errors.push(message.text()); });
            page.on('pageerror', error => errors.push(error.message));

            // Exercise the app theme, not just the browser's preferred colour scheme.
            await page.addInitScript(theme => {
                localStorage.setItem('forever-atlas.theme-mode', theme);
                localStorage.setItem('forever-atlas.tour', JSON.stringify({ offered: true, dismissed: true }));
            }, colorScheme === 'light' ? 'light' : 'dark');

            const params = new URLSearchParams({ workspace: workspace.id });
            await page.goto(`${route.path}?${params}`);

            const main = page.getByRole('main');
            await expect(page.getByRole('combobox', { name: 'Workspace', exact: true })).toHaveText(workspace.name);
            await expect(main.getByRole('heading', { level: 1, name: route.title, exact: true })).toBeVisible();
            await expect(page.getByRole('button', { name: `Switch to ${colorScheme === 'light' ? 'dark' : 'light'} theme` })).toBeVisible();
            const action = route.action(main, mode);
            await expect(route.ready?.(main, mode) ?? action).toBeVisible();
            await expect(main.getByRole('progressbar', { name: 'Loading', exact: true })).toHaveCount(0);

            if (mode === 'demo') {
                await expect.soft(page.getByRole('banner').getByText('DEMO DATA', { exact: true })).toBeVisible();
            } else {
                expect.soft(await page.getByText(demoMarker).allTextContents(), 'Demo provenance in a real workspace').toEqual([]);
                expect.soft(await page.getByText(demoValue).allTextContents(), 'Demo values in a real workspace').toEqual([]);
                if (route.path === '/market') {
                    // This run has no live market source. Any prices are from the seeded fixture.
                    expect.soft(await main.getByRole('table', { name: 'Market prices' }).count(), 'Fixture prices in a real workspace').toBe(0);
                }
            }
            if (testInfo.project.use.viewport?.width === 390) {
                const overflow = await page.evaluate(() => document.documentElement.scrollWidth - document.documentElement.clientWidth);
                expect.soft(overflow, 'Page should not scroll horizontally; contained tables may scroll').toBeLessThanOrEqual(0);
            }

            const skip = page.getByRole('link', { name: 'Skip to content' });
            await page.keyboard.press('Tab');
            await expect(skip).toBeFocused();
            await page.keyboard.press('Enter');
            await expect(main).toBeFocused();
            await reachByTab(page, action);

            const { violations } = await new AxeBuilder({ page })
                .withTags(['wcag2a', 'wcag2aa', 'wcag21a', 'wcag21aa', 'wcag22a', 'wcag22aa'])
                .analyze();
            expect.soft(violations.map(({ id, nodes }) => ({ id, targets: nodes.map(node => node.target) })), 'axe violations').toEqual([]);
            expect(errors, 'Browser errors').toEqual([]);
        });
    }
}
