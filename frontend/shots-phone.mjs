import puppeteer from 'puppeteer-core';
const base = 'http://localhost:4197';
const browser = await puppeteer.launch({
  executablePath: '/usr/bin/google-chrome', headless: 'new',
  args: ['--no-sandbox', '--disable-gpu'],
  defaultViewport: { width: 390, height: 844, deviceScaleFactor: 2, isMobile: true, hasTouch: true },
});
const page = await browser.newPage();
await page.goto(`${base}/#/feed`, { waitUntil: 'networkidle2' });
await new Promise((r) => setTimeout(r, 1200));
const info = await page.evaluate(() => {
  const spine = document.querySelector('.spine');
  const left = document.querySelector('.page--left');
  const right = document.querySelector('.page--right');
  return {
    spineTop: spine ? Math.round(spine.getBoundingClientRect().top + window.scrollY) : null,
    rightBottom: right ? Math.round(right.getBoundingClientRect().bottom + window.scrollY) : null,
    leftTop: left ? Math.round(left.getBoundingClientRect().top + window.scrollY) : null,
    docHeight: document.documentElement.scrollHeight,
  };
});
console.log(JSON.stringify(info));
await page.screenshot({ path: '/tmp/phone-feed2.png', fullPage: true });
await browser.close();
