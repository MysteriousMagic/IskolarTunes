(() => {
    const form = document.querySelector('[data-upload-form]');
    if (!form) return;

    const audioInput = form.querySelector('[data-audio-file]');
    const audioMeta = form.querySelector('[data-audio-meta]');
    const titleInput = form.querySelector('[data-track-title]');
    const submitButton = form.querySelector('[data-upload-submit]');
    const progress = form.querySelector('[data-upload-progress]');
    const releaseType = form.querySelector('[data-release-type]');
    const customRelease = form.querySelector('[data-custom-release]');
    const useExistingRelease = form.querySelector('[data-use-existing-release]');
    const existingRelease = form.querySelector('[data-existing-release]');
    const releaseTitle = form.querySelector('[data-release-title]');
    const audioPreview = form.querySelector('[data-audio-preview]');
    const customGenre = form.querySelector('[data-custom-genre]');
    const genreCount = form.querySelector('[data-genre-count]');
    const genreLimit = form.querySelector('[data-genre-limit]');
    const genreChoices = [...form.querySelectorAll('[data-genre-choice]')];
    const visibilityChoices = [...form.querySelectorAll('[data-visibility]')];
    let objectUrl;

    const updateSubmitLabel = () => {
        const selected = visibilityChoices.find(choice => choice.checked);
        if (!selected || !submitButton) return;
        submitButton.textContent = selected.value === 'Public'
            ? 'Publish track'
            : selected.value === 'Unlisted' ? 'Save as unlisted' : 'Save draft';
    };

    const updateExistingReleases = () => {
        if (!existingRelease) return;
        const options = [...existingRelease.options].filter(option => option.value);
        options.forEach(option => {
            option.hidden = option.dataset.releaseType !== releaseType?.value;
        });
        const selected = existingRelease.selectedOptions[0];
        if (selected?.hidden) existingRelease.value = '';
        if (useExistingRelease?.checked && releaseTitle) {
            const current = existingRelease.selectedOptions[0];
            releaseTitle.value = current?.dataset.releaseTitle || current?.textContent.trim() || '';
        }
    };

    const updateReleaseType = () => {
        if (customRelease) customRelease.hidden = releaseType?.value !== 'Others';
        updateExistingReleases();
    };

    const updateExistingReleaseState = () => {
        const enabled = useExistingRelease?.checked === true;
        if (existingRelease) {
            existingRelease.hidden = !enabled;
            existingRelease.disabled = !enabled;
        }
        if (releaseTitle) releaseTitle.readOnly = enabled;
        updateExistingReleases();
    };

    const updateGenreState = () => {
        const selected = genreChoices.filter(choice => choice.checked);
        if (genreCount) genreCount.textContent = String(selected.length);
        if (customGenre) customGenre.hidden = !selected.some(choice => choice.dataset.otherGenre === 'true');
    };

    const updateAudioMeta = file => {
        if (!audioMeta || !file || !audioPreview) return;
        const extension = file.name.includes('.') ? file.name.split('.').pop().toUpperCase() : 'Unknown';
        const currentUrl = URL.createObjectURL(file);
        if (objectUrl) URL.revokeObjectURL(objectUrl);
        objectUrl = currentUrl;
        audioMeta.textContent = `${file.name} | Format: ${extension} | Length: Reading...`;
        audioPreview.hidden = false;
        audioPreview.src = currentUrl;
        audioPreview.addEventListener('loadedmetadata', () => {
            if (objectUrl !== currentUrl) return;
            const duration = Number.isFinite(audioPreview.duration) ? Math.ceil(audioPreview.duration) : 0;
            const minutes = Math.floor(duration / 60);
            const seconds = String(duration % 60).padStart(2, '0');
            audioMeta.textContent = `${file.name} | Format: ${extension} | Length: ${duration > 0 ? `${minutes}:${seconds}` : 'Unknown'}`;
        }, { once: true });
        audioPreview.addEventListener('error', () => {
            if (objectUrl === currentUrl) audioMeta.textContent = `${file.name} | Format: ${extension} | Length: Unknown`;
        }, { once: true });
        audioPreview.load();
    };

    audioInput?.addEventListener('change', () => {
        const file = audioInput.files?.[0];
        if (!file) return;
        if (titleInput && !titleInput.value.trim()) {
            titleInput.value = file.name.replace(/\.[^.]+$/, '').slice(0, 80);
        }
        updateAudioMeta(file);
    });
    window.addEventListener('beforeunload', () => {
        if (objectUrl) URL.revokeObjectURL(objectUrl);
    });

    const dropzone = form.querySelector('[data-dropzone]');
    dropzone?.addEventListener('dragover', event => {
        event.preventDefault();
        dropzone.classList.add('is-dragging');
    });
    dropzone?.addEventListener('dragleave', () => dropzone.classList.remove('is-dragging'));
    dropzone?.addEventListener('drop', event => {
        event.preventDefault();
        dropzone.classList.remove('is-dragging');
        const file = event.dataTransfer?.files?.[0];
        if (!file || !audioInput) return;
        const transfer = new DataTransfer();
        transfer.items.add(file);
        audioInput.files = transfer.files;
        audioInput.dispatchEvent(new Event('change', { bubbles: true }));
    });
    dropzone?.addEventListener('keydown', event => {
        if (event.key === 'Enter' || event.key === ' ') {
            event.preventDefault();
            audioInput?.click();
        }
    });

    genreChoices.forEach(choice => choice.addEventListener('change', () => {
        const selected = genreChoices.filter(item => item.checked);
        if (selected.length > 5) {
            choice.checked = false;
            if (genreLimit) {
                genreLimit.hidden = false;
                window.setTimeout(() => { genreLimit.hidden = true; }, 4000);
            }
        }
        updateGenreState();
    }));

    releaseType?.addEventListener('change', updateReleaseType);
    useExistingRelease?.addEventListener('change', updateExistingReleaseState);
    existingRelease?.addEventListener('change', updateExistingReleases);
    visibilityChoices.forEach(choice => choice.addEventListener('change', updateSubmitLabel));
    form.addEventListener('submit', () => {
        if (submitButton) submitButton.disabled = true;
        if (progress) progress.hidden = false;
    });

    window.addEventListener('pageshow', event => {
        if (!event.persisted) return;
        if (submitButton) submitButton.disabled = false;
        if (progress) progress.hidden = true;
    });

    updateReleaseType();
    updateExistingReleaseState();
    updateGenreState();
    updateSubmitLabel();
})();
