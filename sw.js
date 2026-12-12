// Keeps the game on the device, so the second visit starts fast and also works without internet.
const GAME = 'flag-wars-game-1.1', PAGE = 'flag-wars-page';
self.addEventListener('install', () => self.skipWaiting());
self.addEventListener('activate', e => e.waitUntil((async () => {
  for (const k of await caches.keys()) if (k.startsWith('flag-wars-') && k !== GAME && k !== PAGE) await caches.delete(k);
  await self.clients.claim();
})()));
self.addEventListener('fetch', e => {
  const url = new URL(e.request.url);
  if (e.request.method !== 'GET' || url.origin !== location.origin) return;
  if (url.pathname.includes('/game-1.1/')) e.respondWith((async () => { // these files never change
    const cache = await caches.open(GAME), kept = await cache.match(e.request);
    if (kept) return kept;
    const got = await fetch(e.request);
    if (got.status === 200) e.waitUntil(cache.put(e.request, got.clone()).catch(() => {}));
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
