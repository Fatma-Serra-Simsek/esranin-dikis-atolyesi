// Prototiplerden 1x PNG alır (g7-15). Tasarım aracıdır, uygulamaya girmez.
//
// Bir kez, frontend klasöründe:
//   npm i --no-save playwright
//   npx playwright install chromium
// Sonra yine frontend klasöründe:
//   node ../docs/design/png-al.mjs            (bütün listedeki ekranlar)
//   node ../docs/design/png-al.mjs 13 17b     (adı bu öneklerle başlayanlar)
//
// PNG'ler docs/design/ klasörüne, README'deki adlarla yazılır; aynı adlı dosyanın üzerine yazar.
import { createRequire } from 'node:module';
import { dirname, join } from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';

const { chromium } = createRequire(join(process.cwd(), '/'))('playwright');
const dir = dirname(fileURLToPath(import.meta.url));

const DESKTOP = ['Masaustu', 1440, 900];
const MOBILE = ['Mobil', 360, 800];
const PANEL = ['1024', 1024, 768];

// [dosya, adres, PNG adı, boyutlar, tam sayfa mı]
const G8 = 'g8-prototip.html';
const G7 = 'g7-prototip.html';
const SHOTS = [
  [G8, '13-dugme', '13-Sohbet-dugmesi', [DESKTOP, MOBILE], false],
  [G8, '13-karsilama', '13-Sohbet-penceresi-karsilama', [DESKTOP, MOBILE], false],
  [G8, '13', '13-Sohbet-penceresi', [DESKTOP, MOBILE], false],
  [G8, '13-yaziyor', '13-Sohbet-penceresi-yaziyor', [DESKTOP, MOBILE], false],
  [G8, '13-akis', '13-Sohbet-penceresi-akis', [DESKTOP, MOBILE], false],
  [G8, '13-yedek', '13-Sohbet-penceresi-yedek-mesaj', [DESKTOP, MOBILE], false],
  [G8, '13-hata', '13-Sohbet-penceresi-gonderilemedi', [DESKTOP, MOBILE], false],
  [G8, '13-sinir', '13-Sohbet-penceresi-mesaj-siniri', [DESKTOP, MOBILE], false],
  [G8, '13-uzun', '13-Sohbet-penceresi-uzun-mesaj', [DESKTOP, MOBILE], false],
  [G8, '13-kapali', '13-Sohbet-penceresi-asistan-kapali', [DESKTOP, MOBILE], false],
  [G7, '05', '05-Sepet', [DESKTOP, MOBILE], true],
  [G7, '06b', '06b-Odeme-ozet-ve-onay', [DESKTOP, MOBILE], true],
  [G7, '08b-suresi-doldu', '08b-Ozel-siparis-suresi-doldu', [DESKTOP, MOBILE], true],
  [G7, '14', '14-Panel-ozeti', [DESKTOP, PANEL, MOBILE], true],
  [G7, '17a', '17a-Teklif-talepleri', [DESKTOP, PANEL], true],
  [G7, '17a-verilen', '17a-Teklif-talepleri-verilen', [DESKTOP, PANEL], true],
  [G7, '17b', '17b-Talep-detayi', [DESKTOP, PANEL], true],
  [G7, '17b-yenile', '17b-Teklifi-yenile', [DESKTOP, PANEL], true],
  [G7, '17b-odendi', '17b-Ozel-siparis-odendi', [DESKTOP, PANEL], true],
  [G7, '18', '18-Siparisler', [DESKTOP, PANEL], true],
  [G7, '18-ozel', '18-Siparisler-ozel-dikim', [DESKTOP, PANEL], true],
  [G7, '18-iptal', '18-Siparisler-iptal', [DESKTOP, PANEL], false],
  [G7, '18-ayrinti', '18-Siparis-ayrintisi', [DESKTOP, PANEL], false],
];

const only = process.argv.slice(2);
const browser = await chromium.launch();
let n = 0;
for (const [file, hash, name, sizes, full] of SHOTS) {
  if (only.length && !only.some((p) => hash === p || hash.startsWith(`${p}-`))) continue;
  for (const [suffix, width, height] of sizes) {
    const page = await browser.newPage({ viewport: { width, height }, deviceScaleFactor: 1 });
    await page.goto(`${pathToFileURL(join(dir, file)).href}#${hash}`);
    await page.evaluate(() => document.fonts.ready);
    // Hareketli öğeler (yazıyor noktaları, imleç) her çekimde aynı görünsün.
    await page.addStyleTag({ content: '*,*::before,*::after{animation:none!important;transition:none!important}' });
    // Açılışta odaklanan alanın çerçevesi PNG'de görünmesin.
    await page.evaluate(() => document.activeElement?.blur());
    const out = join(dir, `${name}-${suffix}.png`);
    await page.screenshot({ path: out, fullPage: full });
    await page.close();
    n += 1;
    console.log(`${name}-${suffix}.png`);
  }
}
await browser.close();
console.log(`${n} PNG yazıldı.`);
