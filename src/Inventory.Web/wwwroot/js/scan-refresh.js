(() => {
    window.setInterval(() => {
        if (document.hidden) {
            return;
        }

        const hasOpenDetails = document.querySelector(
            ".scan-result-details[open]"
        );

        if (hasOpenDetails) {
            return;
        }

        window.location.reload();
    }, 5000);
})();