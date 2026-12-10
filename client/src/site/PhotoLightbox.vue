<script setup>
import { computed, ref } from 'vue'

/**
 * Trình xem ảnh cỡ lớn dùng chung trên trang khách (thư viện ảnh, bộ ảnh hạng phòng).
 * const viewer = ref(); viewer.value.open([{ src, alt }], index)
 * Phím mũi tên chuyển ảnh, Esc đóng (dialog gốc), bấm ra nền tối cũng đóng.
 */
const dialog = ref(null)
const photos = ref([])
const index = ref(0)
const current = computed(() => photos.value[index.value] ?? null)
const pad2 = (n) => String(n).padStart(2, '0')

function open(list, start = 0) {
  if (!list?.length) return
  photos.value = list
  index.value = start
  dialog.value?.showModal()
}
const close = () => dialog.value?.close()
const step = (delta) => (index.value = (index.value + delta + photos.value.length) % photos.value.length)
function onKey(e) {
  if (e.key === 'ArrowRight') step(1)
  else if (e.key === 'ArrowLeft') step(-1)
}

defineExpose({ open, close })
</script>

<template>
  <dialog ref="dialog" class="lightbox" aria-label="Xem ảnh" @click.self="close" @keydown="onKey">
    <figure v-if="current" style="margin: 0">
      <Transition name="lightbox-swap" mode="out-in">
        <img :key="current.src" :src="current.src" :alt="current.alt">
      </Transition>
      <figcaption><em>{{ current.alt }}</em><span>{{ pad2(index + 1) }} / {{ pad2(photos.length) }}</span></figcaption>
    </figure>
    <template v-if="photos.length > 1">
      <button type="button" class="lightbox__nav lightbox__nav--prev" aria-label="Ảnh trước" @click="step(-1)">
        <svg width="22" height="22" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.2"><path d="M15 5l-7 7 7 7" /></svg>
      </button>
      <button type="button" class="lightbox__nav lightbox__nav--next" aria-label="Ảnh sau" @click="step(1)">
        <svg width="22" height="22" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.2"><path d="M9 5l7 7-7 7" /></svg>
      </button>
    </template>
    <button type="button" class="vt-icon-btn lightbox__close" aria-label="Đóng ảnh" @click="close">
      <svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.2"><path d="M5 5l14 14M19 5L5 19" /></svg>
    </button>
  </dialog>
</template>

<style scoped>
.lightbox { padding: 0; border: 0; background: transparent; max-width: min(1180px, 88vw); max-height: 92vh; overflow: visible; color: #DCC69C; }
.lightbox[open] { animation: lightbox-in .7s var(--ease-lux); }
.lightbox::backdrop { background: rgba(16, 6, 1, .92); -webkit-backdrop-filter: blur(10px); backdrop-filter: blur(10px); animation: lightbox-fade .5s ease; }
@keyframes lightbox-in { from { opacity: 0; scale: .96; } }
@keyframes lightbox-fade { from { opacity: 0; } }
.lightbox img { max-width: 100%; max-height: 80vh; object-fit: contain; box-shadow: 0 50px 100px rgba(0, 0, 0, .6); }
.lightbox figcaption { display: flex; justify-content: space-between; gap: 24px; padding-top: 18px; font-size: 11px; letter-spacing: .24em; }
.lightbox figcaption em { font-family: var(--serif); font-size: 20px; letter-spacing: 0; font-weight: 300; color: #F1E4CB; }
.lightbox__close { position: absolute; top: -56px; right: -10px; color: #DCC69C; }
.lightbox__nav {
  position: absolute; top: 40%; width: 56px; height: 56px; display: flex; align-items: center; justify-content: center;
  border: 1px solid rgba(201, 169, 110, .45); border-radius: 50%; background: rgba(30, 11, 2, .4); color: #E6CC94; cursor: pointer;
  transition: background-color .4s ease, border-color .4s ease;
}
.lightbox__nav:hover { background: rgba(201, 169, 110, .18); border-color: #E6CC94; }
.lightbox__nav--prev { left: -84px; }
.lightbox__nav--next { right: -84px; }
.lightbox-swap-enter-active, .lightbox-swap-leave-active { transition: opacity .35s ease, scale .5s var(--ease-lux); }
.lightbox-swap-enter-from { opacity: 0; scale: .98; }
.lightbox-swap-leave-to { opacity: 0; }
@media (max-width: 900px) {
  .lightbox__nav { top: auto; bottom: -76px; }
  .lightbox__nav--prev { left: calc(50% - 68px); }
  .lightbox__nav--next { right: calc(50% - 68px); }
}
@media (prefers-reduced-motion: reduce) {
  .lightbox[open], .lightbox::backdrop, .lightbox-swap-enter-active, .lightbox-swap-leave-active { animation: none; transition: none; }
}
</style>
