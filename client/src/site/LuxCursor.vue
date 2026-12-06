<script setup>
import { onBeforeUnmount, onMounted, ref } from 'vue'
import { reducedMotion } from './motion'

// Vòng tròn vàng đi theo con trỏ (chỉ trên máy có chuột). Con trỏ thật vẫn giữ nguyên.
// Rê lên liên kết/nút thì vòng nở ra; phần tử có data-cursor="Xem" thì vòng thành nhãn chữ.
const enabled = !reducedMotion && typeof window !== 'undefined' && window.matchMedia('(hover: hover) and (pointer: fine)').matches
const ring = ref()
const state = ref('')
const label = ref('')
const visible = ref(false)

let x = -100, y = -100, cx = -100, cy = -100, frame = 0

function loop() {
  cx += (x - cx) * 0.2
  cy += (y - cy) * 0.2
  if (ring.value) ring.value.style.transform = `translate3d(${cx}px, ${cy}px, 0)`
  frame = requestAnimationFrame(loop)
}

function onMove(e) {
  x = e.clientX
  y = e.clientY
  if (!visible.value) {
    cx = x
    cy = y
    visible.value = true
  }
}

function onOver(e) {
  const target = e.target instanceof Element ? e.target : null
  const tagged = target?.closest('[data-cursor]')
  if (tagged) {
    state.value = 'label'
    label.value = tagged.dataset.cursor
    return
  }
  label.value = ''
  state.value = target?.closest('a, button, summary, [role="combobox"], [role="option"], input, textarea, select, label') ? 'hover' : ''
}

const onLeave = () => (visible.value = false)
const onDown = () => ring.value?.classList.add('is-down')
const onUp = () => ring.value?.classList.remove('is-down')

onMounted(() => {
  if (!enabled) return
  window.addEventListener('pointermove', onMove, { passive: true })
  document.addEventListener('pointerover', onOver, { passive: true })
  document.documentElement.addEventListener('pointerleave', onLeave)
  window.addEventListener('pointerdown', onDown)
  window.addEventListener('pointerup', onUp)
  frame = requestAnimationFrame(loop)
})

onBeforeUnmount(() => {
  if (!enabled) return
  cancelAnimationFrame(frame)
  window.removeEventListener('pointermove', onMove)
  document.removeEventListener('pointerover', onOver)
  document.documentElement.removeEventListener('pointerleave', onLeave)
  window.removeEventListener('pointerdown', onDown)
  window.removeEventListener('pointerup', onUp)
})
</script>

<template>
  <div v-if="enabled" ref="ring" class="lux-cursor" :class="[state && `is-${state}`, { 'is-visible': visible }]" aria-hidden="true">
    <span class="lux-cursor__ring"><span class="lux-cursor__label">{{ label }}</span></span>
  </div>
</template>

<style scoped>
.lux-cursor { position: fixed; left: 0; top: 0; z-index: 300; pointer-events: none; opacity: 0; transition: opacity .3s ease; }
.lux-cursor.is-visible { opacity: 1; }
.lux-cursor__ring {
  position: absolute; left: 0; top: 0; width: 36px; height: 36px; margin: -18px 0 0 -18px;
  display: flex; align-items: center; justify-content: center;
  border: 1px solid rgba(201, 169, 110, .75); border-radius: 50%;
  transition: width .45s cubic-bezier(.22, 1, .36, 1), height .45s cubic-bezier(.22, 1, .36, 1), margin .45s cubic-bezier(.22, 1, .36, 1),
    background-color .35s ease, border-color .35s ease, scale .2s ease;
}
.lux-cursor.is-down .lux-cursor__ring { scale: .85; }
.is-hover .lux-cursor__ring { width: 58px; height: 58px; margin: -29px 0 0 -29px; background: rgba(201, 169, 110, .1); border-color: rgba(201, 169, 110, .9); }
.is-label .lux-cursor__ring {
  width: 92px; height: 92px; margin: -46px 0 0 -46px;
  background: rgba(201, 169, 110, .94); border-color: transparent;
  -webkit-backdrop-filter: blur(4px); backdrop-filter: blur(4px);
}
.lux-cursor__label {
  font-family: 'Be Vietnam Pro', sans-serif; font-size: 11px; font-weight: 600; letter-spacing: .16em; text-transform: uppercase;
  color: #1E0B02; opacity: 0; transition: opacity .25s ease;
}
.is-label .lux-cursor__label { opacity: 1; transition-delay: .12s; }
</style>
