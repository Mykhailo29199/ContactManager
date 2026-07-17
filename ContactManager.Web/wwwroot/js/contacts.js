(function () {
    "use strict";

    const CONTACTS_LIST_URL = "/Contacts/List";
    const UPLOAD_URL = "/Contacts/Upload";
    const EDIT_URL = "/Contacts/Edit";
    const DELETE_URL = "/Contacts/Delete";

    // ---------------------------------------------------------------------
    // Helpers
    // ---------------------------------------------------------------------

    function getRoot() {
        return document.getElementById("contact-list-root");
    }

    function currentState() {
        const root = getRoot();
        if (!root) {
            return { page: 1, pageSize: 10, sortColumn: "Name", sortDirection: "ASC", search: "" };
        }
        return {
            page: parseInt(root.dataset.page || "1", 10),
            pageSize: parseInt(root.dataset.pageSize || "10", 10),
            sortColumn: root.dataset.sortColumn || "Name",
            sortDirection: root.dataset.sortDirection || "ASC",
            search: root.dataset.search || ""
        };
    }

    async function refreshList(overrides) {
        const state = Object.assign(currentState(), overrides || {});
        const params = new URLSearchParams({
            Page: state.page,
            PageSize: state.pageSize,
            SortColumn: state.sortColumn,
            SortDirection: state.sortDirection,
            Search: state.search || ""
        });

        const response = await fetch(`${CONTACTS_LIST_URL}?${params.toString()}`, {
            headers: { "X-Requested-With": "XMLHttpRequest" }
        });

        if (!response.ok) {
            console.error("Failed to refresh contact list", response.status);
            return;
        }

        const html = await response.text();
        const root = getRoot();
        if (root) {
            root.outerHTML = html;
        }
    }

    function debounce(fn, delayMs) {
        let timer = null;
        return function (...args) {
            clearTimeout(timer);
            timer = setTimeout(() => fn.apply(this, args), delayMs);
        };
    }

    // ---------------------------------------------------------------------
    // CSV upload
    // ---------------------------------------------------------------------

    function initUploadForm() {
        const form = document.getElementById("upload-form");
        if (!form) return;

        form.addEventListener("submit", async function (event) {
            event.preventDefault();

            const fileInput = document.getElementById("csv-file");
            const resultBox = document.getElementById("upload-result");
            const spinner = document.getElementById("upload-spinner");

            if (!fileInput.files || fileInput.files.length === 0) {
                return;
            }

            const formData = new FormData();
            formData.append("file", fileInput.files[0]);

            spinner.hidden = false;
            resultBox.hidden = true;

            try {
                const response = await fetch(UPLOAD_URL, { method: "POST", body: formData });
                const data = await response.json();

                resultBox.hidden = false;
                resultBox.className = "upload-result " + (response.ok ? "upload-result--success" : "upload-result--error");

                if (response.ok) {
                    let summary = `Imported ${data.successCount} of ${data.totalRows} row(s).`;
                    if (data.errorCount > 0) {
                        summary += ` ${data.errorCount} row(s) had errors:`;
                    }
                    resultBox.innerHTML = `<strong>${summary}</strong>` +
                        (data.rowErrors && data.rowErrors.length
                            ? `<ul>${data.rowErrors.map(e => `<li>${escapeHtml(e)}</li>`).join("")}</ul>`
                            : "");
                    fileInput.value = "";
                    await refreshList({ page: 1 });
                } else {
                    resultBox.innerHTML = `<strong>${escapeHtml(data.message || "Upload failed.")}</strong>`;
                }
            } catch (err) {
                resultBox.hidden = false;
                resultBox.className = "upload-result upload-result--error";
                resultBox.innerHTML = "<strong>Unexpected error while uploading the file.</strong>";
                console.error(err);
            } finally {
                spinner.hidden = true;
            }
        });
    }

    function escapeHtml(text) {
        const div = document.createElement("div");
        div.textContent = text;
        return div.innerHTML;
    }

    // ---------------------------------------------------------------------
    // Sorting, paging, filtering (event delegation - the table is replaced
    // wholesale on every refresh, so listeners live on document instead of
    // on elements that will be thrown away).
    // ---------------------------------------------------------------------

    function initListInteractions() {
        document.addEventListener("click", function (event) {
            const sortableHeader = event.target.closest("th.sortable");
            if (sortableHeader) {
                refreshList({
                    sortColumn: sortableHeader.dataset.sortColumn,
                    sortDirection: sortableHeader.dataset.nextDirection,
                    page: 1
                });
                return;
            }

            if (event.target.id === "prev-page") {
                const state = currentState();
                refreshList({ page: Math.max(1, state.page - 1) });
                return;
            }

            if (event.target.id === "next-page") {
                const state = currentState();
                refreshList({ page: state.page + 1 });
                return;
            }

            if (event.target.classList.contains("btn-edit")) {
                startEditingRow(event.target.closest("tr"));
                return;
            }

            if (event.target.classList.contains("btn-cancel-edit")) {
                cancelEditingRow(event.target.closest("tr"));
                return;
            }

            if (event.target.classList.contains("btn-save-edit")) {
                saveEditingRow(event.target.closest("tr"));
                return;
            }

            if (event.target.classList.contains("btn-delete")) {
                deleteRow(event.target.closest("tr"));
                return;
            }
        });

        document.addEventListener("change", function (event) {
            if (event.target.id === "page-size-select") {
                refreshList({ pageSize: parseInt(event.target.value, 10), page: 1 });
            }
        });

        document.addEventListener("input", debounce(function (event) {
            if (event.target.id === "search-box") {
                refreshList({ search: event.target.value, page: 1 });
            }
        }, 350));
    }

    // ---------------------------------------------------------------------
    // Inline editing
    // ---------------------------------------------------------------------

    const EDITABLE_FIELDS = ["Name", "DateOfBirth", "Married", "Phone", "Salary"];

    function startEditingRow(row) {
        if (!row || row.classList.contains("is-editing")) return;
        row.classList.add("is-editing");

        EDITABLE_FIELDS.forEach(field => {
            const cell = row.querySelector(`td[data-field="${field}"]`);
            if (!cell) return;
            const currentValue = cell.dataset.value;
            cell.dataset.displayValue = cell.innerHTML;
            cell.classList.add("editing");

            if (field === "Married") {
                cell.innerHTML = `
                    <select>
                        <option value="true" ${currentValue === "true" ? "selected" : ""}>Yes</option>
                        <option value="false" ${currentValue === "false" ? "selected" : ""}>No</option>
                    </select>`;
            } else {
                const inputType = field === "DateOfBirth" ? "date" : (field === "Salary" ? "number" : "text");
                cell.innerHTML = `<input type="${inputType}" value="${escapeHtml(currentValue)}" ${field === "Salary" ? 'step="0.01"' : ""} />`;
            }
        });

        const actionsCell = row.querySelector(".actions-cell");
        actionsCell.dataset.displayValue = actionsCell.innerHTML;
        actionsCell.innerHTML = `
            <button type="button" class="btn btn--small btn--primary btn-save-edit">Save</button>
            <button type="button" class="btn btn--small btn-cancel-edit">Cancel</button>`;
    }

    function cancelEditingRow(row) {
        if (!row) return;
        row.classList.remove("is-editing");
        row.querySelectorAll("td[data-field]").forEach(cell => {
            cell.classList.remove("editing");
            cell.innerHTML = cell.dataset.displayValue;
        });
        const actionsCell = row.querySelector(".actions-cell");
        actionsCell.innerHTML = actionsCell.dataset.displayValue;
    }

    async function saveEditingRow(row) {
        if (!row) return;
        const id = parseInt(row.dataset.id, 10);

        const dto = {
            id: id,
            name: row.querySelector('td[data-field="Name"] input').value,
            dateOfBirth: row.querySelector('td[data-field="DateOfBirth"] input').value,
            married: row.querySelector('td[data-field="Married"] select').value === "true",
            phone: row.querySelector('td[data-field="Phone"] input').value,
            salary: row.querySelector('td[data-field="Salary"] input').value
        };

        clearRowError(row);

        try {
            const response = await fetch(EDIT_URL, {
                method: "POST",
                headers: { "Content-Type": "application/json" },
                body: JSON.stringify(dto)
            });

            const data = await response.json();

            if (!response.ok) {
                showRowError(row, data.message || "Could not save changes.");
                return;
            }

            row.classList.remove("is-editing");
            row.querySelector('td[data-field="Name"]').outerHTML = cellHtml("Name", data.name, data.name);
            row.querySelector('td[data-field="DateOfBirth"]').outerHTML = cellHtml("DateOfBirth", formatDate(data.dateOfBirth), formatDate(data.dateOfBirth));
            row.querySelector('td[data-field="Married"]').outerHTML = cellHtml("Married", data.married ? "true" : "false", data.married ? "Yes" : "No");
            row.querySelector('td[data-field="Phone"]').outerHTML = cellHtml("Phone", data.phone, data.phone);
            row.querySelector('td[data-field="Salary"]').outerHTML = cellHtml("Salary", data.salary, Number(data.salary).toFixed(2));

            const actionsCell = row.querySelector(".actions-cell");
            actionsCell.innerHTML = `
                <button type="button" class="btn btn--small btn-edit">Edit</button>
                <button type="button" class="btn btn--small btn--danger btn-delete">Delete</button>`;
        } catch (err) {
            showRowError(row, "Unexpected error while saving.");
            console.error(err);
        }
    }

    function cellHtml(field, value, display) {
        return `<td data-field="${field}" data-value="${escapeHtml(String(value))}">${escapeHtml(String(display))}</td>`;
    }

    function formatDate(isoDateTime) {
        return (isoDateTime || "").substring(0, 10);
    }

    function showRowError(row, message) {
        clearRowError(row);
        const errorEl = document.createElement("span");
        errorEl.className = "row-error";
        errorEl.textContent = message;
        row.querySelector(".actions-cell").appendChild(errorEl);
    }

    function clearRowError(row) {
        const existing = row.querySelector(".row-error");
        if (existing) existing.remove();
    }

    // ---------------------------------------------------------------------
    // Delete
    // ---------------------------------------------------------------------

    async function deleteRow(row) {
        if (!row) return;
        if (!confirm("Delete this contact? This cannot be undone.")) return;

        const id = row.dataset.id;
        const formData = new URLSearchParams();
        formData.append("id", id);

        try {
            const response = await fetch(DELETE_URL, { method: "POST", body: formData });
            if (!response.ok) {
                const data = await response.json();
                alert(data.message || "Could not delete this contact.");
                return;
            }
            await refreshList({});
        } catch (err) {
            alert("Unexpected error while deleting.");
            console.error(err);
        }
    }

    // ---------------------------------------------------------------------
    // Init
    // ---------------------------------------------------------------------

    document.addEventListener("DOMContentLoaded", function () {
        initUploadForm();
        initListInteractions();
    });
})();
