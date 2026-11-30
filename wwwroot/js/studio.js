(() => {
    document.querySelectorAll('[data-delete-confirm]').forEach(form => {
        form.addEventListener('submit', event => {
            if (!window.confirm(form.dataset.deleteConfirm || 'Delete this track?')) {
                event.preventDefault();
            }
        });
    });
})();
