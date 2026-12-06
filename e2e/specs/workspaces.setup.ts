import { randomUUID } from 'node:crypto';
import { mkdir, writeFile } from 'node:fs/promises';
import { expect, test } from '@playwright/test';

test('prepare an empty workspace and seed the demo workspace', async ({ page }) => {
    await page.goto('/settings');
    const picker = page.getByRole('combobox', { name: 'Workspace', exact: true });
    await expect(picker).toBeVisible();

    // Use the normal CreateWorkspace command (IsDemo=false) with the browser's local session.
    const name = `Empty E2E ${randomUUID().slice(0, 8)}`;
    const result = await page.request.post('/api/workspaces/workspace/creation', {
        data: { name },
        headers: { Origin: new URL(page.url()).origin, 'X-Forever-Atlas-Request': '1' },
    });
    expect(result.ok()).toBeTruthy();
    await picker.click();
    await page.getByRole('option', { name, exact: true }).click();
    await expect(picker).toHaveText(name);
    const real = { id: new URL(page.url()).searchParams.get('workspace'), name };
    expect(real.id).toEqual(expect.any(String));

    const demoName = 'Demo workspace';
    // This runs LoadDemoWorkspace, including its real import path and sample events.
    await page.getByRole('main').getByRole('button', { name: 'Load demo workspace', exact: true }).click();
    await expect(picker).toHaveText(demoName);
    const demoId = new URL(page.url()).searchParams.get('workspace');
    expect(demoId).toEqual(expect.any(String));
    expect(demoId).not.toBe(real.id);

    await mkdir('.playwright', { recursive: true });
    await writeFile('.playwright/workspaces.json', JSON.stringify({ real, demo: { id: demoId, name: demoName } }));
});
