const confirmation = document.querySelector(".confirm-dialog");
for (const form of document.querySelectorAll("[data-attendance-form]")) {
    const fill = form.querySelector("[data-mark-unset-present]");
    if (!fill) continue;
    fill.hidden = false;
    fill.addEventListener("click", () => {
        for (const select of form.querySelectorAll("[data-attendance-status]"))
            if (!select.value) select.value = "Present";
    });
}
const filterPanels = document.querySelectorAll("[data-responsive-filters]");
if (filterPanels.length) {
    const compact = window.matchMedia("(max-width: 43rem)");
    const updateFilters = () => {
        for (const panel of filterPanels)
            panel.open = !compact.matches;
    };
    updateFilters();
    compact.addEventListener("change", updateFilters);
}

if (confirmation?.showModal) {
    let pendingForm;
    let submitter;
    document.addEventListener("submit", event => {
        const form = event.target;
        if (!(form instanceof HTMLFormElement) || !form.dataset.confirm || form === pendingForm)
            return;

        event.preventDefault();
        pendingForm = form;
        submitter = event.submitter;
        confirmation.querySelector("[data-confirm-message]").textContent = form.dataset.confirm;
        confirmation.querySelector("[data-confirm-button]").textContent = form.dataset.confirmLabel || "Remove";
        confirmation.returnValue = "";
        confirmation.showModal();
    });
    confirmation.addEventListener("close", () => {
        if (confirmation.returnValue === "confirm")
            pendingForm?.requestSubmit(submitter ?? undefined);
        else
            submitter?.focus();
        pendingForm = undefined;
        submitter = undefined;
    });
}

for (const toggle of document.querySelectorAll(".password-toggle")) {
    const input = document.getElementById(toggle.getAttribute("aria-controls"));
    if (!(input instanceof HTMLInputElement))
        continue;

    const label = toggle.dataset.passwordLabel;
    const setVisible = visible => {
        const action = visible ? "Hide" : "Show";
        input.type = visible ? "text" : "password";
        toggle.textContent = action;
        toggle.setAttribute("aria-label", `${action} ${label}`);
    };

    toggle.hidden = false;
    toggle.addEventListener("click", () => setVisible(input.type === "password"));
    input.form?.addEventListener("submit", () => setVisible(false));
    window.addEventListener("pageshow", () => setVisible(false));
}

for (const filter of document.querySelectorAll("[data-term-class-filter]")) {
    filter.elements.namedItem("term")?.addEventListener("change", () => {
        filter.elements.namedItem("classId").value = "";
        const section = filter.elements.namedItem("sectionId");
        if (section) section.value = "";
        const course = filter.elements.namedItem("course");
        if (course) course.value = "";
        filter.requestSubmit();
    });
    filter.elements.namedItem("classId")?.addEventListener("change", () => {
        const section = filter.elements.namedItem("sectionId");
        if (section) section.value = "";
        const course = filter.elements.namedItem("course");
        if (course) course.value = "";
        filter.requestSubmit();
    });
}

for (const subject of document.querySelectorAll("[data-subject-choice]")) {
    const selected = subject.querySelector("[data-subject-selected]");
    const fields = subject.querySelectorAll("[data-subject-field]");
    const update = () => {
        for (const field of fields) {
            field.disabled = !selected.checked;
            field.required = selected.checked;
        }
    };
    selected.addEventListener("change", update);
    update();
}

for (const form of document.querySelectorAll("[data-schedule-options]")) {
    const term = form.elements.namedItem("TermCode");
    const group = form.elements.namedItem("ClassId");
    const section = form.elements.namedItem("SectionId");
    const rooms = form.querySelector("[data-schedule-rooms]");
    const course = form.querySelector("[data-schedule-course]");
    const faculty = form.querySelector("[data-schedule-faculty]");
    const guidance = form.querySelector("[data-schedule-guidance]");
    const refresh = form.querySelector("[data-schedule-refresh]");
    const save = form.querySelector("[data-schedule-save]");
    let activeRequest;

    function populate(select, label, options, value) {
        if (!(select instanceof HTMLSelectElement)) return;
        select.replaceChildren(new Option(label, ""));
        for (const item of options) select.add(new Option(item.label, item.value));
        select.value = options.some(item => item.value === value) ? value : "";
    }

    function updateLink(selector, fields) {
        const link = form.querySelector(selector);
        if (!link) return;
        const url = new URL(link.href);
        for (const [key, value] of Object.entries(fields)) {
            if (value) url.searchParams.set(key, value);
            else url.searchParams.delete(key);
        }
        link.href = url;
    }

    async function load(changed) {
        activeRequest?.abort();
        if (changed === term) populate(group, "Select a class", [], "");
        if (changed !== section) populate(section, "Select a subject", [], "");
        const room = rooms.value;
        const selectedClass = group.value;
        const selectedSection = section.value;
        save.disabled = true;
        refresh.hidden = true;
        course.textContent = faculty.textContent = "—";
        guidance.textContent = "Loading choices…";
        const request = new AbortController();
        activeRequest = request;
        const url = new URL(form.dataset.scheduleOptions, location.href);
        url.search = new URLSearchParams({term: term.value, classId: selectedClass, sectionId: selectedSection});
        try {
            const response = await fetch(url, {signal: request.signal});
            if (!response.ok) throw new Error("Could not load schedule choices.");
            const data = await response.json();
            if (activeRequest !== request) return;
            populate(group, "Select a class", data.classes, selectedClass);
            populate(section, "Select a subject", data.sections, selectedSection);
            populate(rooms, "Select a room", data.rooms.map(value => ({value, label: value})), room);
            course.textContent = data.course ?? "—";
            faculty.textContent = data.faculty ?? "—";
            guidance.textContent = data.guidance;
            save.disabled = !section.value;
            updateLink("[data-schedule-classes-link]", {term: term.value});
            updateLink("[data-schedule-sections-link]", {term: term.value, classId: group.value});
            updateLink("[data-schedule-cancel]", {term: term.value, classId: group.value, sectionId: section.value});
        } catch (error) {
            if (activeRequest !== request || error.name === "AbortError") return;
            guidance.textContent = "Could not load choices. Select Load choices to try again.";
            refresh.hidden = false;
        }
    }

    refresh.hidden = true;
    for (const control of [term, group, section]) control.addEventListener("change", () => load(control));
}

for (const picker of document.querySelectorAll("[data-student-picker]")) {
    const form = picker.closest("form");
    const program = form.elements.namedItem("ProgramCode");
    const term = form.elements.namedItem("TermCode");
    const search = picker.querySelector("input[type=search]");
    const status = picker.querySelector("[data-picker-status]");
    const choices = picker.querySelector("[data-picker-choices]");
    const selection = picker.querySelector("[data-picker-selection]");
    const previous = picker.querySelector("[data-picker-previous]");
    const next = picker.querySelector("[data-picker-next]");
    const selectVisible = picker.querySelector("[data-picker-select-visible]");
    const clear = picker.querySelector("[data-picker-clear]");
    const count = picker.querySelector("[data-picker-count]");
    const selected = new Map(Array.from(selection.querySelectorAll("label"), label => {
        const input = label.querySelector("input");
        return [input.value, label.dataset.label];
    }));
    let activeRequest;
    let page = 1;
    let visible = [];

    function renderSelection() {
        count.textContent = `${selected.size} selected`;
        clear.disabled = selected.size === 0;
        selectVisible.disabled = visible.every(student => selected.has(student.id));
        choices.querySelectorAll("input").forEach(choice => { choice.checked = selected.has(choice.value); });
        selection.replaceChildren();
        for (const [id, name] of selected) {
            const label = document.createElement("label");
            const input = document.createElement("input");
            input.type = "checkbox";
            input.name = "StudentIds";
            input.value = id;
            input.checked = true;
            input.addEventListener("change", () => {
                selected.delete(id);
                renderSelection();
                search.focus();
            });
            label.className = "check";
            label.append(input, ` ${id} · ${name}`);
            selection.append(label);
        }
    }

    async function load(number) {
        activeRequest?.abort();
        activeRequest = undefined;
        visible = [];
        selectVisible.disabled = true;
        previous.disabled = next.disabled = true;
        choices.replaceChildren();
        const programCode = program?.value || picker.dataset.program;
        const termCode = term?.value || picker.dataset.term;
        if (!programCode || !termCode) {
            status.textContent = "Select a program and term to see eligible students.";
            return;
        }
        const request = new AbortController();
        activeRequest = request;
        const url = new URL(picker.dataset.pickerUrl, location.href);
        url.search = new URLSearchParams({ program: programCode, term: termCode, q: search.value, page: number });
        status.textContent = "Loading students…";
        try {
            const response = await fetch(url, { signal: request.signal });
            if (!response.ok) throw new Error("Search failed");
            const data = await response.json();
            if (activeRequest !== request) return;
            visible = data.items;
            for (const student of visible) {
                const label = document.createElement("label");
                const input = document.createElement("input");
                input.type = "checkbox";
                input.value = student.id;
                input.checked = selected.has(student.id);
                input.addEventListener("change", () => {
                    if (input.checked) selected.set(student.id, student.name);
                    else selected.delete(student.id);
                    renderSelection();
                });
                label.className = "check";
                label.append(input, ` ${student.id} · ${student.name}`);
                choices.append(label);
            }
            page = data.number;
            previous.disabled = !data.hasPrevious;
            next.disabled = !data.hasNext;
            selectVisible.disabled = visible.every(student => selected.has(student.id));
            status.textContent = data.items.length ? `Page ${page}. Check boxes to select students.` : "No eligible students found.";
        } catch (error) {
            if (activeRequest === request && error.name !== "AbortError")
                status.textContent = "Could not load students. Try again.";
        }
    }

    picker.querySelector("[data-picker-search]").addEventListener("click", () => load(1));
    search.addEventListener("keydown", event => {
        if (event.key === "Enter") { event.preventDefault(); load(1); }
    });
    previous.addEventListener("click", () => load(page - 1));
    next.addEventListener("click", () => load(page + 1));
    selectVisible.addEventListener("click", () => {
        for (const student of visible) selected.set(student.id, student.name);
        renderSelection();
        clear.focus();
    });
    clear.addEventListener("click", () => {
        selected.clear();
        renderSelection();
        search.focus();
    });
    for (const control of [program, term]) control?.addEventListener("change", () => {
        selected.clear();
        renderSelection();
        load(1);
    });
    renderSelection();
    load(1);
}
