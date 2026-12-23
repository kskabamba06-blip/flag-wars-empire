// Keeps the game on the device, so the second visit starts fast and also works without internet.
const NOW = ["game-2.1", "game-3.2"], PAGE = 'flag-wars-page', FOLDER = /\/(game-[\d.]+)\//;
const START = ['./', 'manifest.webmanifest', 'war.jpg', 'legends.jpg', 'movie.jpg', 'zero.jpg', 'online.jpg', 'war3d.jpg', 'town3d.jpg', 'battle3d.jpg', 'visit3d.jpg', 'icons/icon-192.png', 'StreamingAssets/UnityServicesProjectConfiguration.json'];
self.addEventListener('install', e => { self.skipWaiting(); e.waitUntil(caches.open(PAGE).then(c => c.addAll(START))); });
self.addEventListener('activate', e => e.waitUntil((async () => { // older games are not needed any more
  for (const k of await caches.keys()) if (k.startsWith('flag-wars-') && !NOW.includes(k.slice(10)) && k !== PAGE) await caches.delete(k);
  const page = await caches.open(PAGE);
  for (const r of await page.keys()) if (FOLDER.test(r.url) && !NOW.some(v => r.url.includes('/' + v + '/'))) await page.delete(r);
  await self.clients.claim();
})()));
self.addEventListener('fetch', e => {
  const url = new URL(e.request.url), game = url.pathname.match(FOLDER);
  if (e.request.method !== 'GET' || url.origin !== location.origin) return;
  if (game) e.respondWith((async () => { // These files never change. Right after an update the previous sw.js may have kept them somewhere else, so look in every cache.
    const kept = await caches.match(e.request);
    if (kept) return kept;
    const got = await fetch(e.request);
    if (got.status === 200) { const copy = got.clone(); e.waitUntil(caches.open('flag-wars-' + game[1]).then(c => c.put(e.request, copy)).catch(() => {})); }
    return got;
  })());
  else e.respondWith((async () => { // the page itself: newest first
    const cache = await caches.open(PAGE);
    try {
      const got = await fetch(e.request);
      if (got.status === 200) e.waitUntil(cache.put(e.request, got.clone()).catch(() => {}));
      return got;
    } catch (err) {
      const kept = await cache.match(e.request, { ignoreSearch: true });
      if (kept) return kept;
      throw err;
    }
  })());
});
