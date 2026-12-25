import puppeteer from 'puppeteer-core';
const base = 'http://localhost:4183';
const browser = await puppeteer.launch({
  executablePath: '/usr/bin/google-chrome',
  headless: 'new',
  args: ['--no-sandbox', '--disable-gpu', '--force-device-scale-factor=1.5'],
  defaultViewport: { width: 1440, height: 1000, deviceScaleFactor: 1.5 },
});
const page = await browser.newPage();
await page.goto(`${base}/#/chat`, { waitUntil: 'networkidle2' });
await new Promise((r) => setTimeout(r, 800));
await page.screenshot({ path: '/tmp/n-bell.png' });

// open the notification panel
const buttons = await page.$$('button');
for (const button of buttons) {
  const label = await page.evaluate((el) => el.getAttribute('aria-label') ?? '', button);
  if (label === 'الإشعارات') {
    await button.click();
    break;
  }
}
await new Promise((r) => setTimeout(r, 600));
await page.screenshot({ path: '/tmp/n-panel.png' });

await page.goto(`${base}/#/memories`, { waitUntil: 'networkidle2' });
await new Promise((r) => setTimeout(r, 800));
await page.screenshot({ path: '/tmp/n-memories.png' });
await browser.close();
console.log('done');
