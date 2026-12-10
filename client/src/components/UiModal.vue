<script setup>
import { nextTick, onBeforeUnmount, ref, watch } from 'vue'

/**
 * Hộp thoại nổi cho form thêm / sửa ở trang quản trị.
 * <UiModal v-model="open" title="Thêm phòng"> ...form... <template #footer>...nút...</template></UiModal>
 *
 * - Không dùng <dialog> gốc: nó nằm ở top layer nên che mất popup của UiSelect / UiDatePicker
 *   (Teleport ra body, z-index 90). Modal ở z-index 80, popup vẫn nổi trên.
 * - Đóng bằng nút ✕, nút Hủy (emit) hoặc Esc. Bấm ra nền tối không đóng, tránh mất dữ liệu đang nhập.
 * - Mở thì focus ô nhập đầu tiên, giữ Tab trong hộp thoại, khóa cuộn trang; đóng thì trả focus về nút đã mở.
 */
const props = defineProps({
  modelValue: { type: Boolean, default: false },
  title: { type: String, required: true },
  subtitle: { type: String, default: '' },
  size: { type: String, default: 'md' } // sm | md | lg
})
const emit = defineEmits(['update:modelValue'])

const panel = ref(null)
let opener = null
const titleId = `modal-${Math.random().toString(36).slice(2, 9)}`

const close = () => emit('update:modelValue', false)

const focusables = () =>
  [...(panel.value?.querySelectorAll('a[href], button:not([disabled]), input:not([disabled]):not([type="hidden"]), select:not([disabled]), textarea:not([disabled]), [tabindex]:not([tabindex="-1"])') ?? [])]
    .filter((el) => el.offsetParent !== null)

function onKeydown(event) {
  if (event.key === 'Escape') {
    // Đang mở popup chọn ngày / danh sách thì Esc chỉ đóng popup đó.
    if (event.defaultPrevented || document.querySelector('.ui-pop')) return
    event.preventDefault()
    close()
  } else if (event.key === 'Tab') {
    const items = focusables()
    if (!items.length) return
    const first = items[0]
    const last = items[items.length - 1]
    if (event.shiftKey && document.activeElement === first) { event.preventDefault(); last.focus() }
    else if (!event.shiftKey && document.activeElement === last) { event.preventDefault(); first.focus() }
  }
}

watch(() => props.modelValue, async (open) => {
  if (open) {
    opener = document.activeElement
    document.body.style.overflow = 'hidden'
    await nextTick()
    const field = panel.value?.querySelector('input:not([disabled]):not([type="hidden"]):not([type="checkbox"]), textarea, .ui-trigger')
    ;(field ?? panel.value)?.focus()
  } else {
    document.body.style.overflow = ''
    opener?.focus?.()
    opener = null
  }
})

onBeforeUnmount(() => { document.body.style.overflow = '' })
</script>

<template>
  <Teleport to="body">
    <Transition name="modal">
      <div v-if="modelValue" class="modal-overlay" @keydown="onKeydown">
        <div ref="panel" class="modal" :class="`modal--${size}`" role="dialog" aria-modal="true" :aria-labelledby="titleId" tabindex="-1">
          <header class="modal-head">
            <div>
              <h2 :id="titleId" class="modal-title">{{ title }}</h2>
              <p v-if="subtitle" class="modal-subtitle">{{ subtitle }}</p>
            </div>
            <button type="button" class="modal-close" aria-label="Đóng" @click="close">
              <svg viewBox="0 0 24 24" aria-hidden="true"><path d="M6 6l12 12M18 6L6 18" /></svg>
            </button>
          </header>
          <div class="modal-body">
            <slot />
          </div>
          <footer v-if="$slots.footer" class="modal-foot">
            <slot name="footer" />
          </footer>
        </div>
      </div>
    </Transition>
  </Teleport>
</template>

<style>
.modal-overlay {
  position: fixed; inset: 0; z-index: 80; display: flex; align-items: flex-start; justify-content: center;
  padding: 8vh 16px 24px; overflow-y: auto; background: rgba(30, 12, 3, .45); backdrop-filter: blur(2px);
}
.modal {
  width: 100%; max-width: 560px; display: flex; flex-direction: column; outline: 0;
  background: var(--surface, #fff); border: 1px solid var(--border, #e9e1d5); border-radius: 14px;
  box-shadow: 0 24px 64px rgba(43, 17, 3, .28);
}
.modal--sm { max-width: 420px; }
.modal--lg { max-width: 820px; }
.modal-head { display: flex; align-items: flex-start; gap: 16px; padding: 20px 24px 16px; border-bottom: 1px solid var(--border, #e9e1d5); }
.modal-head > div { flex: 1; min-width: 0; }
.modal-title { margin: 0; font-family: var(--serif, Georgia, serif); font-size: 22px; font-weight: 400; line-height: 1.25; }
.modal-subtitle { margin: 4px 0 0; font-size: 13px; color: var(--muted, #7a6656); }
.modal-close {
  display: grid; place-items: center; width: 34px; height: 34px; margin: -4px -8px 0 0; flex: none;
  border: 0; border-radius: 8px; background: transparent; color: var(--muted, #7a6656); cursor: pointer;
}
.modal-close:hover { background: var(--gray-soft, #eee8e0); color: var(--text, #2a1a10); }
.modal-close svg { width: 18px; height: 18px; fill: none; stroke: currentColor; stroke-width: 1.8; stroke-linecap: round; }
.modal-body { padding: 20px 24px; display: flex; flex-direction: column; gap: 16px; }
.modal-body .alert { margin: 0; }
.modal-foot { display: flex; flex-wrap: wrap; align-items: center; justify-content: flex-end; gap: 10px; padding: 14px 24px; border-top: 1px solid var(--border, #e9e1d5); background: var(--surface-2, #faf7f2); border-radius: 0 0 14px 14px; }
.modal-foot .spacer { flex: 1; }

/* Lưới ô nhập trong modal: hai cột trên màn hình rộng, một cột trên điện thoại. */
.form-grid { display: grid; grid-template-columns: repeat(2, minmax(0, 1fr)); gap: 14px 16px; }
.form-grid .span-2 { grid-column: 1 / -1; }
.form-grid label.field input, .form-grid label.field textarea { width: 100%; }
.form-hint { margin: 0; font-size: 13px; color: var(--muted, #7a6656); }

.modal-enter-active, .modal-leave-active { transition: opacity .18s ease; }
.modal-enter-active .modal, .modal-leave-active .modal { transition: transform .18s ease; }
.modal-enter-from, .modal-leave-to { opacity: 0; }
.modal-enter-from .modal, .modal-leave-to .modal { transform: translateY(12px) scale(.98); }

@media (max-width: 640px) {
  .modal-overlay { padding: 12px; align-items: flex-end; }
  .form-grid { grid-template-columns: 1fr; }
}
@media (prefers-reduced-motion: reduce) {
  .modal-enter-active, .modal-leave-active, .modal-enter-active .modal, .modal-leave-active .modal { transition: none; }
}
@media print { .modal-overlay { display: none !important; } }
</style>
