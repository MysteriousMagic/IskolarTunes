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

    const updateReleaseType = () => {
        if (customRelease) customRelease.hidden = releaseType?.value !== 'Others';
    };

    const updateGenreState = () => {
        const selected = genreChoices.filter(choice => choice.checked);
        if (genreCount) genreCount.textContent = String(selected.length);
        if (customGenre) customGenre.hidden = !selected.some(choice => choice.dataset.otherGenre === 'true');
    };

    const updateAudioMeta = async file => {
        if (!audioMeta || !file) return;
        const extension = file.name.includes('.') ? file.name.split('.').pop().toUpperCase() : 'Unknown';
        audioMeta.textContent = `Format: ${extension} · Length: Reading...`;
        if (objectUrl) URL.revokeObjectURL(objectUrl);
        objectUrl = URL.createObjectURL(file);
        const audio = new Audio();
        audio.preload = 'metadata';
        audio.src = objectUrl;
        audio.addEventListener('loadedmetadata', () => {
            const duration = Number.isFinite(audio.duration) ? Math.floor(audio.duration) : 0;
            const minutes = Math.floor(duration / 60);
            const seconds = String(duration % 60).padStart(2, '0');
            audioMeta.textContent = `Format: ${extension} · Length: ${duration > 0 ? `${minutes}:${seconds}` : 'Unknown'}`;
            URL.revokeObjectURL(objectUrl);
            objectUrl = undefined;
        }, { once: true });
        audio.addEventListener('error', () => {
            audioMeta.textContent = `Format: ${extension} · Length: Unknown`;
            URL.revokeObjectURL(objectUrl);
            objectUrl = undefined;
        }, { once: true });
    };

    audioInput?.addEventListener('change', () => {
        const file = audioInput.files?.[0];
        if (!file) return;
        if (titleInput && !titleInput.value.trim()) {
            titleInput.value = file.name.replace(/\.[^.]+$/, '');
        }
        updateAudioMeta(file);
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
    visibilityChoices.forEach(choice => choice.addEventListener('change', updateSubmitLabel));
    form.addEventListener('submit', () => {
        if (submitButton) submitButton.disabled = true;
        if (progress) progress.hidden = false;
    });

    updateReleaseType();
    updateGenreState();
    updateSubmitLabel();
})();
