<script setup>
import { ref } from 'vue'

// Một ô ảnh CCCD (một mặt): bấm để chọn hoặc chụp ảnh, có xem trước, đổi ảnh, xóa.
// Dùng ở cả trang quản trị và trang khách; màu lấy theo biến CSS của từng khu vực.
defineProps({
  label: { type: String, required: true },
  src: { type: String, default: null },
  busy: { type: Boolean, default: false },
  disabled: { type: Boolean, default: false },
  // Dải ngang thấp thay cho ô tỉ lệ thẻ: dùng ở form cần vừa một màn hình (trang đăng ký).
  compact: { type: Boolean, default: false }
})
const emit = defineEmits(['pick', 'remove'])
const input = ref(null)

function onChange(event) {
  const file = event.target.files?.[0]
  if (file) emit('pick', file)
  event.target.value = ''
}

const choose = () => input.value?.click()
</script>

<template>
  <div v-if="compact" class="idcard idcard--compact" :class="{ 'has-image': src }">
    <a v-if="src" :href="src" target="_blank" rel="noopener" class="idcard__thumb" :aria-label="`Xem ảnh ${label} cỡ lớn`"><img :src="src" :alt="`Ảnh CCCD ${label}`"></a>
    <svg v-else class="idcard__icon" viewBox="0 0 24 24" aria-hidden="true"><path d="M3 7h3l2-3h8l2 3h3v13H3zM12 17a4 4 0 1 0 0-8 4 4 0 0 0 0 8" /></svg>
    <span class="idcard__text">{{ label }}<small>{{ busy ? 'Đang xử lý...' : src ? 'Đã chọn ảnh' : 'Chưa có ảnh' }}</small></span>
    <button type="button" class="idcard__mini" :disabled="disabled || busy" @click="choose">{{ src ? 'Đổi' : 'Chọn ảnh' }}</button>
    <button v-if="src" type="button" class="idcard__mini danger" :disabled="disabled || busy" :aria-label="`Xóa ảnh ${label}`" @click="emit('remove')">Xóa</button>
    <input ref="input" type="file" accept="image/jpeg,image/png,image/webp" hidden @change="onChange">
  </div>
  <div v-else class="idcard" :class="{ 'has-image': src, 'is-busy': busy }">
    <span class="idcard__label">{{ label }}</span>
    <button v-if="!src" type="button" class="idcard__drop" :disabled="disabled || busy" @click="choose">
      <svg viewBox="0 0 24 24" aria-hidden="true"><path d="M3 7h3l2-3h8l2 3h3v13H3zM12 17a4 4 0 1 0 0-8 4 4 0 0 0 0 8" /></svg>
      <span>{{ busy ? 'Đang tải lên...' : 'Chọn hoặc chụp ảnh' }}</span>
      <small>JPEG, PNG, WebP</small>
    </button>
    <div v-else class="idcard__preview">
      <a :href="src" target="_blank" rel="noopener" :aria-label="`Xem ảnh ${label} cỡ lớn`">
        <img :src="src" :alt="`Ảnh CCCD ${label}`">
      </a>
      <div class="idcard__actions">
        <button type="button" :disabled="disabled || busy" @click="choose">Đổi ảnh</button>
        <button type="button" class="danger" :disabled="disabled || busy" @click="emit('remove')">Xóa</button>
      </div>
      <span v-if="busy" class="idcard__busy">Đang xử lý...</span>
    </div>
    <input ref="input" type="file" accept="image/jpeg,image/png,image/webp" hidden @change="onChange">
  </div>
</template>

<style scoped>
.idcard { display: flex; flex-direction: column; gap: 6px; min-width: 0; }
.idcard__label { font-size: 12px; font-weight: 500; color: var(--muted); }
.idcard__drop, .idcard__preview {
  position: relative; aspect-ratio: 1.586; width: 100%; overflow: hidden;
  border-radius: var(--radius-sm, 8px); border: 1px dashed var(--line-strong, var(--border-strong, #ccc));
}
.idcard__drop {
  display: flex; flex-direction: column; align-items: center; justify-content: center; gap: 6px;
  background: transparent; color: var(--muted); font: inherit; font-size: 13px; cursor: pointer;
  transition: border-color .15s ease, background-color .15s ease;
}
.idcard__drop:hover:not(:disabled) { border-color: var(--accent, var(--gold, #b08d57)); background: rgba(176, 141, 87, .06); }
.idcard__drop:disabled { cursor: progress; opacity: .7; }
.idcard__drop svg { width: 26px; height: 26px; fill: none; stroke: currentColor; stroke-width: 1.4; stroke-linejoin: round; }
.idcard__drop small { font-size: 11px; opacity: .75; }
.idcard__preview { border-style: solid; background: #111; }
.idcard__preview a { display: block; width: 100%; height: 100%; }
.idcard__preview img { width: 100%; height: 100%; object-fit: cover; }
.idcard__actions { position: absolute; right: 8px; bottom: 8px; display: flex; gap: 6px; }
.idcard__actions button {
  padding: 5px 10px; border: 0; border-radius: 6px; background: rgba(20, 8, 2, .72); color: #f6efe4;
  font: inherit; font-size: 12px; cursor: pointer; backdrop-filter: blur(4px);
}
.idcard__actions button:hover:not(:disabled) { background: rgba(20, 8, 2, .9); }
.idcard__actions .danger:hover:not(:disabled) { background: #8a3b2a; }
.idcard__busy { position: absolute; inset: 0; display: grid; place-items: center; background: rgba(20, 8, 2, .5); color: #fff; font-size: 13px; }
/* Kiểu gọn */
.idcard--compact {
  flex-direction: row; align-items: center; gap: 10px; min-height: 52px; padding: 6px 8px 6px 10px;
  border: 1px dashed var(--line-strong, var(--border-strong, #ccc)); border-radius: var(--radius-sm, 8px);
}
.idcard--compact.has-image { border-style: solid; }
.idcard__icon { width: 22px; height: 22px; flex: none; fill: none; stroke: var(--muted); stroke-width: 1.4; stroke-linejoin: round; }
.idcard__thumb { flex: none; width: 54px; height: 34px; border-radius: 4px; overflow: hidden; background: #111; }
.idcard__thumb img { width: 100%; height: 100%; object-fit: cover; }
.idcard__text { flex: 1; min-width: 0; display: flex; flex-direction: column; font-size: 13px; line-height: 1.3; color: var(--ink, var(--text)); }
.idcard__text small { font-size: 11px; color: var(--faint, var(--muted)); }
.idcard__mini {
  flex: none; padding: 5px 9px; border: 1px solid var(--line-strong, var(--border-strong, #ccc)); border-radius: 6px;
  background: transparent; color: var(--text); font: inherit; font-size: 12px; cursor: pointer;
}
.idcard__mini:hover:not(:disabled) { border-color: var(--accent, var(--gold, #b08d57)); }
.idcard__mini.danger:hover:not(:disabled) { border-color: var(--danger, #b03a26); color: var(--danger, #b03a26); }
.idcard__mini:disabled { opacity: .5; cursor: not-allowed; }
@media (prefers-reduced-motion: reduce) { .idcard__drop { transition: none; } }
</style>
