"use strict";
const richTags = new Set(["span", "div", "p", "br", "b", "strong", "i", "em", "u", "s", "strike", "ul", "ol", "li", "font"]);
function richFragment(json) {
    const fragment = document.createDocumentFragment();
    const nodes = JSON.parse(json);
    function append(parent, items, depth = 0) {
        if (!Array.isArray(items) || depth > 12) return;
        items.forEach(item => {
            if (!item || !richTags.has(item.Tag)) return;
            const element = document.createElement(item.Tag === "font" ? "span" : item.Tag);
            element.textContent = typeof item.Text === "string" ? item.Text : "";
            if (/^#[0-9a-f]{6}$/i.test(item.Color)) element.style.color = item.Color;
            const sizes = {1:"10px",2:"13px",3:"16px",4:"18px",5:"24px",6:"32px",7:"48px"};
            if (sizes[item.Size]) element.style.fontSize = sizes[item.Size];
            append(element, item.Children || [], depth + 1);
            parent.append(element);
        });
    }
    append(fragment, nodes);
    return fragment;
}
document.querySelectorAll("[data-rich-source]").forEach(source => {
    const target = source.parentElement.querySelector("[data-rich-view], [data-rich-editor]");
    if (!target) return;
    try { target.replaceChildren(richFragment(source.value)); }
    catch { target.textContent = "Не удалось загрузить текст."; }
});
document.querySelectorAll("[data-rich-form]").forEach(form => {
    const editor = form.querySelector("[data-rich-editor]");
    const source = form.querySelector("[data-rich-source]");
    const error = form.querySelector(".client-errors");
    let selectionRange = null;
    document.addEventListener("selectionchange", () => {
        const selection = window.getSelection();
        if (selection.rangeCount && editor.contains(selection.anchorNode) && editor.contains(selection.focusNode))
            selectionRange = selection.getRangeAt(0).cloneRange();
    });
    function command(name, value = null) {
        editor.focus();
        const selection = window.getSelection();
        if (selectionRange && editor.contains(selectionRange.commonAncestorContainer)) {
            selection.removeAllRanges();
            selection.addRange(selectionRange);
        }
        document.execCommand("styleWithCSS", false, false);
        document.execCommand(name, false, value);
        if (selection.rangeCount) selectionRange = selection.getRangeAt(0).cloneRange();
    }
    form.querySelectorAll("[data-command]").forEach(control => {
        if (control.tagName === "BUTTON") {
            control.addEventListener("mousedown", event => event.preventDefault());
            control.addEventListener("click", () => command(control.dataset.command, control.value || null));
        } else {
            control.addEventListener("change", () => {
                if (!control.value) return;
                command(control.dataset.command, control.value);
            });
        }
    });
    editor.addEventListener("beforeinput", event => {
        if (event.inputType === "formatUnderline" || event.inputType === "formatStrikeThrough")
            event.preventDefault();
    });
    editor.addEventListener("paste", event => {
        event.preventDefault();
        command("insertText", event.clipboardData.getData("text/plain"));
    });
    editor.addEventListener("drop", event => event.preventDefault());
    function hexColor(value) {
        if (/^#[0-9a-f]{6}$/i.test(value)) return value;
        const values = (value || "").match(/^rgb\(\s*(\d+),\s*(\d+),\s*(\d+)\s*\)$/);
        return values ? "#" + values.slice(1).map(n => Number(n).toString(16).padStart(2, "0")).join("") : "";
    }
    function serialize(parent, depth = 0) {
        if (depth > 12) throw new Error("Слишком много вложенных стилей. Сбросьте оформление.");
        return [...parent.childNodes].flatMap(node => {
            if (node.nodeType === Node.TEXT_NODE)
                return [{Tag:"span", Text:node.textContent, Color:"", Size:"", Children:[]}];
            if (node.nodeType !== Node.ELEMENT_NODE) return [];
            const tag = node.tagName.toLowerCase();
            return [{
                Tag: richTags.has(tag) ? tag : "span", Text:node.children.length ? "" : node.textContent,
                Color:hexColor(node.getAttribute("color") || node.style.color),
                Size:/^[1-7]$/.test(node.getAttribute("size")) ? node.getAttribute("size") : ({"10px":"1","13px":"2","16px":"3","18px":"4","24px":"5","32px":"6","48px":"7"}[node.style.fontSize] || ""),
                Children:node.children.length ? serialize(node, depth + 1) : []
            }];
        });
    }
    form.addEventListener("submit", event => {
        try {
            if (!editor.textContent.trim()) throw new Error("Введите текст правил.");
            const maxTextLength = Number(form.dataset.maxText);
            if (editor.textContent.length > maxTextLength)
                throw new Error("Текст правил должен занимать не больше " + maxTextLength + " символов.");
            const json = JSON.stringify(serialize(editor));

            source.value = json;
        } catch (problem) {
            event.preventDefault();
            event.stopImmediatePropagation();
            error.textContent = problem.message;
            editor.focus();
        }
    }, true);
});


const loginPattern = /^[a-zA-Z0-9_]{3,30}$/;
const emailPattern = /^[a-zA-Z0-9._%+\-]+@[a-zA-Z0-9.\-]+\.[a-zA-Z]{2,}$/;

document.querySelectorAll("form").forEach(form => {
    form.addEventListener("submit", event => {
        const fields = [...form.querySelectorAll("input:not([type=hidden]), textarea, select")];
        const error = form.querySelector(".client-errors");
        let invalid = null;
        fields.forEach(field => {
            field.setCustomValidity("");
            if (field.dataset.check === "login" && !loginPattern.test(field.value))
                field.setCustomValidity("Логин: 3–30 латинских букв, цифр или _.");
            if (field.dataset.check === "email" && !emailPattern.test(field.value))
                field.setCustomValidity("Введите корректный email, например name@example.com.");
            if (field.required && field.type !== "password" && field.type !== "checkbox" && !field.value.trim())
                field.setCustomValidity("Заполните это поле.");
            if (field.minLength > 0 && field.value.length < field.minLength)
                field.setCustomValidity("Минимум " + field.minLength + " символов.");
            if (field.dataset.match && field.value !== form.elements.namedItem(field.dataset.match).value)
                field.setCustomValidity("Пароли не совпадают.");
            if (!field.checkValidity() && !invalid) invalid = field;
        });
        if (invalid) {
            event.preventDefault();
            if (error) error.textContent = invalid.validationMessage;
            invalid.reportValidity();
            invalid.focus();
        } else if (form.dataset.confirm && !window.confirm(form.dataset.confirm)) {
            event.preventDefault();
        }
    });
    form.addEventListener("input", event => {
        if (event.target.setCustomValidity) event.target.setCustomValidity("");
        const error = form.querySelector(".client-errors");
        if (error) error.textContent = "";
    });
});

document.querySelectorAll("[data-counter]").forEach(textarea => {
    const counter = document.createElement("small");
    counter.setAttribute("aria-live", "polite");
    textarea.after(counter);
    const update = () => { counter.textContent = textarea.value.length + " / " + textarea.maxLength; };
    textarea.addEventListener("input", update);
    update();
});

const catalog = document.getElementById("catalog");
if (catalog) {
    const search = document.getElementById("cardSearch");
    const color = document.getElementById("colorFilter");
    const type = document.getElementById("typeFilter");
    const list = document.getElementById("cardsList");
    const status = document.getElementById("searchStatus");
    let timer, controller;

    async function loadCards() {
        if (controller) controller.abort();
        controller = new AbortController();
        status.textContent = "Поиск…";
        const params = new URLSearchParams({ q: search.value, color: color.value, type: type.value });
        try {
            const response = await fetch(catalog.dataset.base + "/cards/search?" + params, { signal: controller.signal });
            if (!response.ok) throw new Error("Ошибка поиска");
            const cards = await response.json();
            const fragment = document.createDocumentFragment();
            cards.forEach(card => {
                const link = document.createElement("a");
                link.className = "card";
                link.dataset.color = card.color;
                link.href = catalog.dataset.base + "/cards/details?id=" + card.id;
                const visual = document.createElement("div");
                visual.className = "card-visual";
                const img = document.createElement("img");
                img.src = catalog.dataset.base + "/" + card.imagePath;
                img.alt = card.name;
                img.loading = "lazy";
                visual.append(img);
                link.append(visual);
                [["h2", card.name], ["p", card.color], ["p", card.description],
                    ["span", card.isAction ? "Карта действия" : "Значение: " + card.value]].forEach(([tag, text]) => {
                    const element = document.createElement(tag);
                    element.textContent = text;
                    if (tag === "span") element.className = "card-label";
                    link.append(element);
                });
                fragment.append(link);
            });
            list.replaceChildren(fragment);
            status.textContent = cards.length ? "Найдено карт: " + cards.length : "Карты не найдены.";
        } catch (error) {
            if (error.name !== "AbortError") status.textContent = "Не удалось загрузить карты. Попробуйте ещё раз.";
        }
    }
    search.addEventListener("input", () => {
        if (controller) controller.abort();
        clearTimeout(timer);
        timer = setTimeout(loadCards, 250);
    });
    [color, type].forEach(field => field.addEventListener("change", () => { clearTimeout(timer); loadCards(); }));
}
