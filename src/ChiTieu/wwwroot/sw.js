// Service worker: nhận Web Push và mở đúng trang khi bấm vào thông báo.
self.addEventListener('install', () => self.skipWaiting());
self.addEventListener('activate', e => e.waitUntil(self.clients.claim()));

self.addEventListener('push', e => {
    let d = {};
    try { d = e.data ? e.data.json() : {}; } catch { d = { body: e.data && e.data.text() }; }
    e.waitUntil(self.registration.showNotification(d.title || 'Sổ chi tiêu', {
        body: d.body || '',
        icon: '/icons/icon-192.png',
        badge: '/icons/favicon-32.png',
        data: { url: d.url || '/' }
    }));
});

self.addEventListener('notificationclick', e => {
    e.notification.close();
    const url = new URL(e.notification.data?.url || '/', self.location.origin).href;
    e.waitUntil((async () => {
        const ds = await self.clients.matchAll({ type: 'window', includeUncontrolled: true });
        for (const c of ds) {
            if ('focus' in c) { await c.focus(); if ('navigate' in c) return c.navigate(url); return; }
        }
        return self.clients.openWindow(url);
    })());
});
