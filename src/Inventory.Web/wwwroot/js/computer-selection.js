(() => {
    const selectAll =
        document.getElementById("selectAllComputers");

    const button =
        document.getElementById("scanSelectedButton");

    const count =
        document.getElementById("selectedComputerCount");

    const items = Array.from(
        document.querySelectorAll(".computer-selection")
    );

    if (!selectAll || !button || !count) {
        return;
    }

    function updateSelection() {
        const selected = items.filter(
            item => item.checked
        ).length;

        button.disabled = selected === 0;

        count.textContent = `Выбрано: ${selected}`;

        selectAll.disabled = items.length === 0;

        selectAll.checked =
            items.length > 0 &&
            selected === items.length;

        selectAll.indeterminate =
            selected > 0 &&
            selected < items.length;
    }

    selectAll.addEventListener("change", () => {
        for (const item of items) {
            item.checked = selectAll.checked;
        }

        updateSelection();
    });

    for (const item of items) {
        item.addEventListener(
            "change",
            updateSelection
        );
    }

    updateSelection();
})();