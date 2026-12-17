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

        return { supported, persisted };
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

    function launchShortcut(url) {
        try {
            window.location.href = url;
            return true;
        } catch (error) {
            console.warn('CardioLog: could not open the shortcut.', error);
            return false;
        }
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

    window.cardioLog = {
        storage: {
            initialize,
            getAllMeasurements,
            getMeasurement,
            putMeasurement,
            deleteMeasurement,
            getSettings,
            putSettings,
            mergeMeasurements
        },
        shortcuts: {
            launch: launchShortcut
        },
        charts: {
            createOrUpdate: createOrUpdateChart,
            dispose: disposeChart,
            toDataUrl: chartToDataUrl
        },
        ui: {
            installNumericAutoAdvance
        }
    };
})();
