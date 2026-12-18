// CardioLog browser boundary.
// Kept deliberately small: IndexedDB access, custom-scheme navigation, and one
// delegated input handler for fast numeric entry. Business logic stays in C#.
(function () {
    'use strict';

    const DB_NAME = 'cardiolog';
    const DB_VERSION = 1;
    const MEASUREMENTS_STORE = 'measurements';
    const SETTINGS_STORE = 'settings';
    const SETTINGS_KEY = 'app';

    let databasePromise = null;
    let autoAdvanceInstalled = false;
    let persistenceStatus = { supported: false, persisted: false };
    let serviceWorkerRegistration = null;
    let updateListener = null;
    let updatePending = false;
    let reloadRequested = false;
    let reloading = false;
    const chartInstances = new WeakMap();

    function requestToPromise(request) {
        return new Promise((resolve, reject) => {
            request.onsuccess = () => resolve(request.result);
            request.onerror = () => reject(request.error || new Error('IndexedDB request failed.'));
        });
    }

    function transactionToPromise(transaction) {
        return new Promise((resolve, reject) => {
            transaction.oncomplete = () => resolve();
            transaction.onerror = () => reject(transaction.error || new Error('IndexedDB transaction failed.'));
            transaction.onabort = () => reject(transaction.error || new Error('IndexedDB transaction aborted.'));
        });
    }

    function openDatabase() {
        if (databasePromise) {
            return databasePromise;
        }

        databasePromise = new Promise((resolve, reject) => {
            if (!('indexedDB' in window)) {
                reject(new Error('IndexedDB is not available in this browser.'));
                return;
            }

            const request = indexedDB.open(DB_NAME, DB_VERSION);

            request.onupgradeneeded = () => {
                const database = request.result;

                if (!database.objectStoreNames.contains(MEASUREMENTS_STORE)) {
                    const measurements = database.createObjectStore(MEASUREMENTS_STORE, { keyPath: 'id' });
                    measurements.createIndex('timestamp', 'timestamp', { unique: false });
                }

                if (!database.objectStoreNames.contains(SETTINGS_STORE)) {
                    database.createObjectStore(SETTINGS_STORE);
                }
            };

            request.onsuccess = () => {
                const database = request.result;
                database.onversionchange = () => database.close();
                resolve(database);
            };

            request.onerror = () => {
                databasePromise = null;
                reject(request.error || new Error('Could not open the CardioLog database.'));
            };

            request.onblocked = () => {
                databasePromise = null;
                reject(new Error('The database upgrade is blocked by another open CardioLog tab.'));
            };
        });

        return databasePromise;
    }

    async function initialize() {
        await openDatabase();

        let supported = false;
        let persisted = false;

        try {
            if (navigator.storage && typeof navigator.storage.persisted === 'function') {
                supported = true;
                persisted = await navigator.storage.persisted();

                if (!persisted && typeof navigator.storage.persist === 'function') {
                    persisted = await navigator.storage.persist();
                }
            }
        } catch (error) {
            // Best effort only. Safari may deny or omit this API; the app remains usable.
            console.warn('CardioLog: persistent storage request failed.', error);
        }

        persistenceStatus = { supported, persisted };
        return persistenceStatus;
    }

    function getPersistenceStatus() {
        return { supported: persistenceStatus.supported, persisted: persistenceStatus.persisted };
    }

    function isStandalone() {
        try {
            const matchesDisplayMode = typeof window.matchMedia === 'function'
                && window.matchMedia('(display-mode: standalone)').matches;
            const iosStandalone = window.navigator.standalone === true;
            return Boolean(matchesDisplayMode || iosStandalone);
        } catch (error) {
            return false;
        }
    }

    function notifyUpdateAvailable() {
        if (!updateListener) {
            return;
        }

        try {
            Promise.resolve(updateListener.invokeMethodAsync('OnUpdateAvailable'))
                .catch(() => {});
        } catch (error) {
            // The layout may be tearing down while the service worker updates.
        }
    }

    function markUpdateAvailable() {
        if (updatePending) {
            return;
        }

        updatePending = true;
        notifyUpdateAvailable();
    }

    function trackInstallingWorker(worker) {
        if (!worker) {
            return;
        }

        const checkInstalled = () => {
            if (worker.state === 'installed' && navigator.serviceWorker.controller) {
                markUpdateAvailable();
            }
        };

        checkInstalled();
        worker.addEventListener('statechange', checkInstalled);
    }

    function initServiceWorker() {
        if (!('serviceWorker' in navigator)) {
            return;
        }

        try {
            navigator.serviceWorker.addEventListener('controllerchange', () => {
                // Only the explicit Reload action may reload, and only once.
                if (!reloadRequested || reloading) {
                    return;
                }

                reloading = true;
                window.location.reload();
            });

            navigator.serviceWorker.register('service-worker.js', { updateViaCache: 'none' })
                .then((registration) => {
                    serviceWorkerRegistration = registration;

                    if (registration.waiting && navigator.serviceWorker.controller) {
                        markUpdateAvailable();
                    }

                    if (registration.installing) {
                        trackInstallingWorker(registration.installing);
                    }

                    registration.addEventListener('updatefound', () => {
                        trackInstallingWorker(registration.installing);
                    });
                })
                .catch((error) => {
                    console.warn('CardioLog: service worker registration failed.', error);
                });
        } catch (error) {
            console.warn('CardioLog: service worker is unavailable.', error);
        }
    }

    function registerUpdateListener(dotNetRef) {
        updateListener = dotNetRef || null;

        if (updatePending) {
            notifyUpdateAvailable();
        }
    }

    function unregisterUpdateListener(dotNetRef) {
        if (!dotNetRef || updateListener === dotNetRef) {
            updateListener = null;
        }
    }

    function applyUpdate() {
        reloadRequested = true;

        const waiting = serviceWorkerRegistration && serviceWorkerRegistration.waiting;
        if (waiting) {
            try {
                waiting.postMessage({ type: 'SKIP_WAITING' });
                window.setTimeout(() => {
                    if (!reloading) {
                        reloading = true;
                        window.location.reload();
                    }
                }, 3000);
                return true;
            } catch (error) {
                // Fall through to a single manual reload below.
            }
        }

        if (!reloading) {
            reloading = true;
            window.location.reload();
        }

        return true;
    }

    async function getAllMeasurements() {
        const database = await openDatabase();
        const transaction = database.transaction(MEASUREMENTS_STORE, 'readonly');
        const store = transaction.objectStore(MEASUREMENTS_STORE);
        const result = await requestToPromise(store.getAll());
        return result || [];
    }

    async function getMeasurement(id) {
        const database = await openDatabase();
        const transaction = database.transaction(MEASUREMENTS_STORE, 'readonly');
        const store = transaction.objectStore(MEASUREMENTS_STORE);
        const result = await requestToPromise(store.get(id));
        return result ?? null;
    }

    async function putMeasurement(entry) {
        if (!entry || !entry.id) {
            throw new Error('A measurement id is required.');
        }

        const database = await openDatabase();
        const transaction = database.transaction(MEASUREMENTS_STORE, 'readwrite');
        transaction.objectStore(MEASUREMENTS_STORE).put(entry);
        await transactionToPromise(transaction);
        return true;
    }

    async function deleteMeasurement(id) {
        const database = await openDatabase();

        return await new Promise((resolve, reject) => {
            const transaction = database.transaction(MEASUREMENTS_STORE, 'readwrite');
            const store = transaction.objectStore(MEASUREMENTS_STORE);
            const getRequest = store.get(id);
            let existed = false;

            getRequest.onsuccess = () => {
                existed = Boolean(getRequest.result);
                if (existed) {
                    store.delete(id);
                }
            };

            getRequest.onerror = () => reject(getRequest.error || new Error('Could not read the measurement.'));

            transaction.oncomplete = () => resolve(existed);
            transaction.onerror = () => reject(transaction.error || new Error('Delete transaction failed.'));
            transaction.onabort = () => reject(transaction.error || new Error('Delete transaction aborted.'));
        });
    }

    async function getSettings() {
        const database = await openDatabase();
        const transaction = database.transaction(SETTINGS_STORE, 'readonly');
        const store = transaction.objectStore(SETTINGS_STORE);
        const result = await requestToPromise(store.get(SETTINGS_KEY));
        return result ?? null;
    }

    async function putSettings(settings) {
        if (!settings) {
            throw new Error('Settings are required.');
        }

        const database = await openDatabase();
        const transaction = database.transaction(SETTINGS_STORE, 'readwrite');
        transaction.objectStore(SETTINGS_STORE).put(settings, SETTINGS_KEY);
        await transactionToPromise(transaction);
        return true;
    }

    async function mergeMeasurements(entries) {
        if (!Array.isArray(entries) || entries.length === 0) {
            return 0;
        }

        const database = await openDatabase();

        return await new Promise((resolve, reject) => {
            const transaction = database.transaction(MEASUREMENTS_STORE, 'readwrite');
            const store = transaction.objectStore(MEASUREMENTS_STORE);
            const keysRequest = store.getAllKeys();
            let added = 0;

            keysRequest.onsuccess = () => {
                const existingIds = new Set(keysRequest.result.map(String));

                for (const entry of entries) {
                    if (!entry || !entry.id) {
                        continue;
                    }

                    const key = String(entry.id);
                    if (existingIds.has(key)) {
                        continue;
                    }

                    store.put(entry);
                    existingIds.add(key);
                    added += 1;
                }
            };

            keysRequest.onerror = () => reject(keysRequest.error || new Error('Could not read existing measurements.'));

            transaction.oncomplete = () => resolve(added);
            transaction.onerror = () => reject(transaction.error || new Error('Import transaction failed.'));
            transaction.onabort = () => reject(transaction.error || new Error('Import transaction aborted.'));
        });
    }

    function resolveCanvas(target) {
        if (!target) {
            return null;
        }

        if (typeof target === 'string') {
            return document.getElementById(target);
        }

        if (target instanceof HTMLCanvasElement) {
            return target;
        }

        if (target instanceof Element) {
            return target.classList.contains('chart-canvas')
                ? target
                : target.querySelector('canvas');
        }

        return null;
    }

    function createOrUpdateChart(target, config) {
        const canvas = resolveCanvas(target);

        if (!canvas) {
            throw new Error('Chart canvas not found.');
        }

        if (typeof window.Chart === 'undefined') {
            throw new Error('Chart.js is not loaded.');
        }

        let chart = chartInstances.get(canvas);

        if (chart) {
            chart.data = config.data || { datasets: [] };
            chart.options = config.options || {};
            chart.update();
            return true;
        }

        chart = new window.Chart(canvas, config);
        chartInstances.set(canvas, chart);
        return true;
    }

    function disposeChart(target) {
        const canvas = resolveCanvas(target);

        if (!canvas) {
            return false;
        }

        const chart = chartInstances.get(canvas);
        if (!chart) {
            return false;
        }

        chart.destroy();
        chartInstances.delete(canvas);
        return true;
    }

    function chartToDataUrl(target, type) {
        const canvas = resolveCanvas(target);

        if (!canvas) {
            throw new Error('Chart canvas not found.');
        }

        return canvas.toDataURL(type || 'image/png');
    }

    // Renders a detached, light-themed copy of a chart so printable reports never
    // capture the live dark chart and the on-screen chart never flashes.
    function chartToLightDataUrl(target, config, type) {
        const canvas = resolveCanvas(target);

        if (!canvas) {
            throw new Error('Chart canvas not found.');
        }

        if (typeof window.Chart === 'undefined') {
            throw new Error('Chart.js is not loaded.');
        }

        const snapshotCanvas = document.createElement('canvas');
        snapshotCanvas.width = canvas.width || 900;
        snapshotCanvas.height = canvas.height || 480;

        const snapshotConfig = Object.assign({}, config, {
            options: Object.assign({}, config && config.options, {
                responsive: false,
                maintainAspectRatio: false,
                animation: false
            })
        });

        const chart = new window.Chart(snapshotCanvas, snapshotConfig);

        try {
            chart.update('none');
            return snapshotCanvas.toDataURL(type || 'image/png');
        } finally {
            chart.destroy();
            snapshotCanvas.width = 0;
            snapshotCanvas.height = 0;
        }
    }

    function launchShortcut(url) {
        try {
            window.location.href = url;
            return true;
        } catch (error) {
            console.warn('CardioLog: could not open the shortcut.', error);
            return false;
        }
    }

    function base64ToBytes(base64) {
        const binary = atob(base64 || '');
        const bytes = new Uint8Array(binary.length);

        for (let index = 0; index < binary.length; index += 1) {
            bytes[index] = binary.charCodeAt(index);
        }

        return bytes;
    }

    function createFileBlob(contentType, base64) {
        return new Blob([base64ToBytes(base64)], { type: contentType || 'application/octet-stream' });
    }

    function triggerDownload(fileName, blob) {
        const url = URL.createObjectURL(blob);
        const anchor = document.createElement('a');
        anchor.href = url;
        anchor.download = fileName;
        anchor.rel = 'noopener';
        anchor.style.display = 'none';
        document.body.appendChild(anchor);
        anchor.click();
        anchor.remove();

        // Keep the object URL alive briefly so WebKit can start the download,
        // then release the blob cleanly.
        window.setTimeout(() => URL.revokeObjectURL(url), 1500);
    }

    async function shareOrDownloadFile(fileName, contentType, base64) {
        const blob = createFileBlob(contentType, base64);

        try {
            if (typeof File === 'function'
                && typeof navigator.share === 'function'
                && typeof navigator.canShare === 'function') {
                const file = new File([blob], fileName, {
                    type: contentType || 'application/octet-stream'
                });

                if (navigator.canShare({ files: [file] })) {
                    try {
                        await navigator.share({ files: [file], title: fileName });
                        return true;
                    } catch (error) {
                        if (error && error.name === 'AbortError') {
                            return true;
                        }

                        console.warn('CardioLog: native file share failed; downloading instead.', error);
                    }
                }
            }
        } catch (error) {
            console.warn('CardioLog: native file share unavailable; downloading instead.', error);
        }

        triggerDownload(fileName, blob);
        return true;
    }

    function downloadFile(fileName, contentType, base64) {
        triggerDownload(fileName, createFileBlob(contentType, base64));
        return true;
    }

    function printPage() {
        window.print();
        return true;
    }

    function focusElement(id) {
        if (!id) {
            return false;
        }

        const element = document.getElementById(id);
        if (!(element instanceof HTMLElement)) {
            return false;
        }

        element.focus();

        if (element instanceof HTMLInputElement
            && element.type !== 'datetime-local'
            && element.type !== 'date'
            && element.type !== 'time'
            && typeof element.select === 'function') {
            element.select();
        }

        return true;
    }

    function installNumericAutoAdvance() {
        if (autoAdvanceInstalled) {
            return;
        }

        autoAdvanceInstalled = true;

        document.addEventListener('input', (event) => {
            const input = event.target;

            if (!(input instanceof HTMLInputElement) || !input.matches('[data-auto-advance]')) {
                return;
            }

            const advanceLength = Number(input.getAttribute('data-advance-length') || 3);
            if (!Number.isFinite(advanceLength) || input.value.length < advanceLength) {
                return;
            }

            const group = input.closest('[data-auto-advance-group]') || document;
            const fields = Array.from(group.querySelectorAll('[data-auto-advance]'));
            const index = fields.indexOf(input);

            if (index < 0 || index >= fields.length - 1) {
                return;
            }

            const next = fields[index + 1];
            if (next && !next.disabled) {
                next.focus();
                if (typeof next.select === 'function') {
                    next.select();
                }
            }
        }, true);
    }

    installNumericAutoAdvance();

    // Theme ---------------------------------------------------------------
    const themeState = {
        preference: 'auto',
        media: null,
        subscribers: new Set()
    };

    const themeColors = {
        light: '#0f766e',
        dark: '#0b1220'
    };

    function systemPrefersDark() {
        try {
            return typeof window.matchMedia === 'function'
                && window.matchMedia('(prefers-color-scheme: dark)').matches;
        } catch (error) {
            return false;
        }
    }

    function resolveEffectiveTheme(preference) {
        if (preference === 'light' || preference === 'dark') {
            return preference;
        }

        return systemPrefersDark() ? 'dark' : 'light';
    }

    function updateThemeMetadata(effective) {
        document.documentElement.setAttribute('data-theme', themeState.preference);

        const themeColor = document.querySelector('meta[name="theme-color"]');
        if (themeColor) {
            themeColor.setAttribute(
                'content',
                effective === 'dark' ? themeColors.dark : themeColors.light);
        }

        const colorScheme = document.querySelector('meta[name="color-scheme"]');
        if (colorScheme) {
            colorScheme.setAttribute('content', effective === 'dark' ? 'dark light' : 'light dark');
        }
    }

    function notifyThemeSubscribers(effective) {
        themeState.subscribers.forEach((subscriber) => {
            try {
                subscriber.invokeMethodAsync('OnThemeChanged', effective);
            } catch (error) {
                themeState.subscribers.delete(subscriber);
            }
        });
    }

    function handleSystemThemeChange() {
        if (themeState.preference !== 'auto') {
            return;
        }

        const effective = resolveEffectiveTheme('auto');
        updateThemeMetadata(effective);
        notifyThemeSubscribers(effective);
    }

    function syncSystemThemeListener() {
        if (typeof window.matchMedia !== 'function') {
            return;
        }

        if (themeState.preference === 'auto') {
            if (!themeState.media) {
                themeState.media = window.matchMedia('(prefers-color-scheme: dark)');
                themeState.media.addEventListener('change', handleSystemThemeChange);
            }
        } else if (themeState.media) {
            themeState.media.removeEventListener('change', handleSystemThemeChange);
            themeState.media = null;
        }
    }

    function applyTheme(preference) {
        themeState.preference = preference === 'light' || preference === 'dark'
            ? preference
            : 'auto';
        syncSystemThemeListener();

        const effective = resolveEffectiveTheme(themeState.preference);
        updateThemeMetadata(effective);
        notifyThemeSubscribers(effective);
        return effective;
    }

    function getEffectiveTheme() {
        return resolveEffectiveTheme(themeState.preference);
    }

    function registerThemeSubscriber(dotNetRef) {
        if (dotNetRef) {
            themeState.subscribers.add(dotNetRef);
        }

        return getEffectiveTheme();
    }

    function unregisterThemeSubscriber(dotNetRef) {
        themeState.subscribers.delete(dotNetRef);
    }

    // Keep the applied theme in sync with the initial document state.
    syncSystemThemeListener();
    updateThemeMetadata(resolveEffectiveTheme(themeState.preference));

    window.cardioLog = {
        storage: {
            initialize,
            getAllMeasurements,
            getMeasurement,
            putMeasurement,
            deleteMeasurement,
            getSettings,
            putSettings,
            mergeMeasurements,
            getPersistenceStatus
        },
        pwa: {
            isStandalone,
            initServiceWorker,
            registerUpdateListener,
            unregisterUpdateListener,
            applyUpdate
        },
        shortcuts: {
            launch: launchShortcut
        },
        localization: {
            getBrowserLanguage() {
                try {
                    if (Array.isArray(navigator.languages) && navigator.languages.length > 0) {
                        return navigator.languages[0] || navigator.language || 'en';
                    }

                    return navigator.language || 'en';
                } catch (error) {
                    return 'en';
                }
            },
            setDocumentLanguage(language) {
                if (language === 'en' || language === 'ru') {
                    document.documentElement.lang = language;
                }
            }
        },
        charts: {
            createOrUpdate: createOrUpdateChart,
            dispose: disposeChart,
            toDataUrl: chartToDataUrl,
            toLightDataUrl: chartToLightDataUrl
        },
        theme: {
            apply: applyTheme,
            getEffective: getEffectiveTheme,
            register: registerThemeSubscriber,
            unregister: unregisterThemeSubscriber
        },
        files: {
            shareOrDownload: shareOrDownloadFile,
            download: downloadFile
        },
        ui: {
            installNumericAutoAdvance,
            focusElement,
            print: printPage
        }
    };
})();
