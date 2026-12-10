/**
 * מעבר בין שדות עם Enter (בנוסף ל-Tab) בכל הטפסים במערכת.
 *
 * - Enter בשדה עובר לשדה הבא באותו טופס / חלונית / עמוד.
 * - בשדה האחרון:
 *     בתוך <form> - הטופס נשלח (כמו התנהגות רגילה של דפדפן);
 *     בחלונית בלי <form> - הפוקוס עובר לכפתור השמירה, ו-Enter נוסף שומר.
 * - Shift+Enter עובר לשדה הקודם.
 * - textarea לא מושפע (Enter שם מוסיף שורה), וגם לא אלמנט עם data-enter-native.
 */

const FIELD_SELECTOR = [
  "input:not([type=hidden]):not([type=button]):not([type=submit]):not([type=reset]):not([type=file])",
  "select",
  "textarea",
].join(",");

function isNavigable(el: Element): el is HTMLElement {
  if (!(el instanceof HTMLInputElement || el instanceof HTMLSelectElement || el instanceof HTMLTextAreaElement)) {
    return false;
  }
  if (el.disabled || el.tabIndex < 0) return false;
  if ("readOnly" in el && el.readOnly) return false;
  // שדה מוסתר (display:none) או בלשונית שלא מוצגת
  return el.getClientRects().length > 0;
}

function selectText(el: HTMLElement) {
  if (el instanceof HTMLInputElement) {
    try {
      el.select();
    } catch {
      // לא כל סוגי השדות תומכים בבחירת טקסט
    }
  }
}

function onKeyDown(event: KeyboardEvent) {
  if (event.key !== "Enter" || event.defaultPrevented || event.isComposing) return;
  if (event.ctrlKey || event.altKey || event.metaKey) return;

  const target = event.target;
  if (!(target instanceof HTMLInputElement || target instanceof HTMLSelectElement)) return;
  if (!target.matches(FIELD_SELECTOR)) return;
  if (target.closest("[data-enter-native]")) return;

  const form = target.form;
  const scope: ParentNode =
    form ?? target.closest(".modal") ?? target.closest("main") ?? document.body;

  const fields = Array.from(scope.querySelectorAll(FIELD_SELECTOR)).filter(isNavigable);
  const index = fields.indexOf(target);
  if (index === -1) return;

  const nextIndex = event.shiftKey ? index - 1 : index + 1;
  const next = fields[nextIndex];

  if (next) {
    event.preventDefault();
    next.focus();
    selectText(next);
    return;
  }

  if (event.shiftKey) {
    event.preventDefault();
    return;
  }

  // השדה האחרון
  if (form) {
    event.preventDefault();
    form.requestSubmit();
    return;
  }

  const container = target.closest(".modal") ?? target.closest("main") ?? document.body;
  const saveButton =
    container.querySelector<HTMLButtonElement>(".modal-footer .btn--primary:not(:disabled)") ??
    container.querySelector<HTMLButtonElement>(".btn--primary:not(:disabled)");

  if (saveButton) {
    event.preventDefault();
    saveButton.focus();
  }
}

let installed = false;

export function installEnterNavigation() {
  if (installed) return;
  installed = true;
  document.addEventListener("keydown", onKeyDown);
}
