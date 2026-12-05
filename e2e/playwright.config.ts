import { defineConfig } from '@playwright/test';

const widths = [1440, 1024, 390];
const themes = ['light', 'dark'] as const;

export default defineConfig({
    testDir: './specs',
    timeout: 60_000,
    expect: { timeout: 15_000 },
    fullyParallel: true,
    workers: 2,
    forbidOnly: !!process.env.CI,
    reporter: [['list'], ['html', { open: 'never' }]],
    use: {
        baseURL: process.env.ATLAS_E2E_URL ?? 'http://localhost:5000',
        browserName: 'chromium',
        locale: 'en-US',
        trace: 'retain-on-failure',
    },
    projects: [
        { name: 'setup', testMatch: /workspaces\.setup\.ts$/ },
        ...widths.flatMap(width => themes.map(colorScheme => ({
            name: `${width}-${colorScheme}`,
            dependencies: ['setup'],
            testMatch: /core-routes\.spec\.ts$/,
            use: { viewport: { width, height: width === 390 ? 844 : 900 }, colorScheme },
        }))),
    ],
});
