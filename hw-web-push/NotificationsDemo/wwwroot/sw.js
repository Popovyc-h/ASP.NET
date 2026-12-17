self.addEventListener('install', () => self.skipWaiting());
self.addEventListener('activate', event => event.waitUntil(clients.claim()));

self.addEventListener('push', event => {
    const data = event.data?.json() ?? {};

    if (data.reminderId != null) {
        event.waitUntil(
            self.registration.showNotification('Нагадування', {
                body: data.body,
                tag: `reminder-${data.reminderId}`,
                requireInteraction: true,
                actions: [
                    { action: 'snooze', title: 'Відкласти' },
                    { action: 'done', title: 'Готово' },
                ],
                data: { reminderId: data.reminderId },
            })
        );
        return;
    }

    event.waitUntil(
        self.registration.showNotification(data.title ?? 'Нотифікація', {
            body: data.body ?? '',
            icon: '/icon-192.png',
            tag: `notification-${data.id ?? 'default'}`,
            data: { url: data.url ?? '/' }
        })
    );
});

self.addEventListener('notificationclick', event => {
    event.notification.close();

    const reminderId = event.notification.data?.reminderId;

    if (reminderId != null && event.action === 'snooze') {
        event.waitUntil(fetch(`/reminders/${reminderId}/snooze`, { method: 'POST' }));
        return;
    }

    if (reminderId != null && event.action === 'done') {
        event.waitUntil(fetch(`/reminders/${reminderId}/done`, { method: 'POST' }));
        return;
    }

    const url = new URL(event.notification.data?.url ?? '/', self.location.origin).href;

    event.waitUntil((async () => {
        const windows = await clients.matchAll({ type: 'window' });
        const opened = windows.find(client => client.url === url);
        return opened ? opened.focus() : clients.openWindow(url);
    })());
});