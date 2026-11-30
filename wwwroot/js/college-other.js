document.addEventListener('DOMContentLoaded', () => {
    document.querySelectorAll('[data-college-select]').forEach((college) => {
        const otherFieldId = college.getAttribute('aria-controls');
        const otherField = otherFieldId ? document.getElementById(otherFieldId) : null;
        const otherInput = otherField?.querySelector('input');

        if (!(college instanceof HTMLSelectElement) || !(otherField instanceof HTMLElement) || !(otherInput instanceof HTMLInputElement)) {
            return;
        }

        const updateCollegeOther = () => {
            const isOther = college.value === 'Other';
            otherField.hidden = !isOther;
            otherInput.required = isOther;
        };

        college.addEventListener('change', updateCollegeOther);
        updateCollegeOther();
    });
});
