<script setup>
import { onMounted, ref } from 'vue'
import { hotel } from './hotel'
import { introReady, reducedMotion } from './motion'

// Màn mở đầu: tên khách sạn hiện trên nền espresso rồi kéo lên như rèm.
// Chỉ chạy ở lần mở trang đầu tiên trong phiên; tổng cộng khoảng 2 giây, bấm vào thì bỏ qua.
const KEY = 'vt-intro-seen'
const show = ref(false)
const lifting = ref(false)
let timers = []

function finish() {
  timers.forEach(clearTimeout)
  lifting.value = true
  introReady.value = true
  timers = [setTimeout(() => (show.value = false), 1100)]
}

onMounted(() => {
  if (reducedMotion || sessionStorage.getItem(KEY)) {
    introReady.value = true
    return
  }
  sessionStorage.setItem(KEY, '1')
  show.value = true
  timers = [setTimeout(finish, 1900)]
})
</script>

<template>
  <div v-if="show" class="curtain" :class="{ 'is-lifting': lifting }" aria-hidden="true" @click="finish">
    <div class="curtain__inner">
      <svg class="curtain__crest" width="64" height="64" viewBox="0 0 64 64" fill="none">
        <path class="curtain__diamond" d="M32 4 60 32 32 60 4 32Z" stroke="currentColor" stroke-width=".8" />
        <path class="curtain__diamond curtain__diamond--inner" d="M32 14 50 32 32 50 14 32Z" stroke="currentColor" stroke-width=".6" />
      </svg>
      <span class="curtain__small">Khách sạn</span>
      <span class="curtain__name">{{ hotel.shortName }}</span>
      <span class="curtain__line"></span>
      <span class="curtain__small curtain__city">{{ hotel.city }}</span>
    </div>
  </div>
</template>

<style scoped>
.curtain {
  position: fixed; inset: 0; z-index: 400; display: flex; align-items: center; justify-content: center;
  background: radial-gradient(ellipse at 50% 40%, #3A1806 0%, #1E0B02 70%);
  color: #C9A96E; cursor: pointer;
  transition: transform 1.1s cubic-bezier(.77, 0, .18, 1);
}
.curtain.is-lifting { transform: translateY(-100%); }
.curtain__inner { display: flex; flex-direction: column; align-items: center; gap: 14px; transition: opacity .5s ease, translate .9s cubic-bezier(.77, 0, .18, 1); }
.is-lifting .curtain__inner { opacity: 0; translate: 0 -40px; }
.curtain__crest { margin-bottom: 10px; }
.curtain__diamond { stroke-dasharray: 160; stroke-dashoffset: 160; animation: draw 1.4s cubic-bezier(.65, 0, .35, 1) forwards; }
.curtain__diamond--inner { stroke-dasharray: 110; stroke-dashoffset: 110; animation-delay: .25s; }
.curtain__small {
  font-family: 'Be Vietnam Pro', sans-serif; font-size: 11px; font-weight: 500; letter-spacing: .42em; text-transform: uppercase;
  opacity: 0; animation: rise 1s cubic-bezier(.22, 1, .36, 1) .35s forwards;
}
.curtain__name {
  font-family: 'Noto Serif Display', Georgia, serif; font-weight: 300; font-size: clamp(44px, 7vw, 84px); line-height: 1; color: #F6EFE4;
  opacity: 0; animation: rise 1.2s cubic-bezier(.22, 1, .36, 1) .5s forwards;
}
.curtain__line { width: 0; height: 1px; background: linear-gradient(90deg, transparent, #C9A96E, transparent); animation: grow 1.2s cubic-bezier(.65, 0, .35, 1) .7s forwards; }
.curtain__city { letter-spacing: .3em; color: #B8A483; animation-delay: .9s; }

@keyframes draw { to { stroke-dashoffset: 0; } }
@keyframes rise { from { opacity: 0; translate: 0 18px; filter: blur(6px); } to { opacity: 1; translate: 0 0; filter: blur(0); } }
@keyframes grow { to { width: 220px; } }
</style>
