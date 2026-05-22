const tifyInstances = new Map();
let TifyConstructor = null;

function createUniqueId() {
    if (globalThis.crypto && typeof globalThis.crypto.randomUUID === 'function') {
        return globalThis.crypto.randomUUID();
    }

    return `${Date.now().toString(36)}-${Math.random().toString(36).slice(2)}`;
}

export async function initializeTifyViewer(wrapperSelector, manifestUrl, pageNumber = null) {
    const wrapper = document.querySelector(wrapperSelector);

    if (!wrapper) {
        console.warn(`Tify wrapper was not found: ${wrapperSelector}`);
        return;
    }

    const existingInstance = tifyInstances.get(wrapperSelector);

    if (existingInstance && typeof existingInstance.destroy === 'function') {
        existingInstance.destroy();
        tifyInstances.delete(wrapperSelector);
    }

    wrapper.innerHTML = '';

    const container = document.createElement('div');
    container.id = `tify-${createUniqueId()}`;
    container.style.height = '100%';
    wrapper.appendChild(container);

    if (!TifyConstructor) {
        const { default: Tify } = await import('https://cdn.jsdelivr.net/npm/tify@0.35.0/dist/tify.js');
        TifyConstructor = Tify;
    }

    const tifyInstance = new TifyConstructor({
        container: `#${container.id}`,
        manifestUrl: manifestUrl
    });

    tifyInstances.set(wrapperSelector, tifyInstance);

    await tifyInstance.ready;

    if (pageNumber !== null && pageNumber !== undefined) {
        tifyInstance.setPage(pageNumber);
    }

    console.log('Tify viewer initialized.', { wrapperSelector, manifestUrl, pageNumber });
}

export async function loadTifyManifest(wrapperSelector, manifestUrl, pageNumber = null) {
    await initializeTifyViewer(wrapperSelector, manifestUrl, pageNumber);
}

export async function setTifyPage(wrapperSelector, pageNumber) {
    const tifyInstance = tifyInstances.get(wrapperSelector);

    if (!tifyInstance) {
        console.warn(`Tify viewer has not been initialized yet: ${wrapperSelector}`);
        return;
    }

    await tifyInstance.ready;
    tifyInstance.setPage(pageNumber);
}