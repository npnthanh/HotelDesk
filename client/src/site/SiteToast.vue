<script setup>
import { dismissNotice, notice, pauseNotice, resumeNotice } from './notice'

// Thông báo nổi: thẻ kính tối viền vàng, biểu tượng tự vẽ nét, thanh thời gian vàng chạy lùi.
// lowered: trang có header thì đặt thấp xuống để không che nút "Đặt phòng".
defineProps({ lowered: { type: Boolean, default: true } })
</script>

<template>
  <Transition name="lux-toast">
    <div
      v-if="notice.message"
      :key="notice.id"
      class="lux-toast"
      :class="[`lux-toast--${notice.type}`, { 'is-lowered': lowered, 'is-paused': notice.paused }]"
      :role="notice.type === 'error' ? 'alert' : 'status'"
      :aria-live="notice.type === 'error' ? 'assertive' : 'polite'"
      :style="{ '--toast-duration': `${notice.duration}ms` }"
      @mouseenter="pauseNotice"
      @mouseleave="resumeNotice"
      @focusin="pauseNotice"
      @focusout="resumeNotice"
    >
      <span class="lux-toast__icon" aria-hidden="true">
        <svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.3" stroke-linecap="round" stroke-linejoin="round">
          <path v-if="notice.type === 'success'" class="lux-toast__draw" d="M5 12.5l4.5 4.5L19 7.5" />
          <template v-else-if="notice.type === 'error'">
            <path class="lux-toast__draw" d="M12 6.5v7" />
            <path class="lux-toast__draw lux-toast__draw--late" d="M12 17.2v.3" />
          </template>
          <template v-else>
            <path class="lux-toast__draw lux-toast__draw--late" d="M12 6.8v.3" />
            <path class="lux-toast__draw" d="M12 10.5v7" />
          </template>
        </svg>
      </span>
      <div class="lux-toast__body">
        <strong class="lux-toast__title">{{ notice.title }}</strong>
        <span class="lux-toast__message">{{ notice.message }}</span>
      </div>
      <button type="button" class="lux-toast__close" aria-label="Đóng thông báo" @click="dismissNotice">
        <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.4" aria-hidden="true"><path d="M6 6l12 12M18 6L6 18" /></svg>
      </button>
      <span class="lux-toast__timer" aria-hidden="true"></span>
    </div>
  </Transition>
</template>

<style scoped>
.lux-toast {
  --tone: #C9A96E;
  --tone-soft: rgba(201, 169, 110, .14);
  position: fixed; top: 24px; right: 24px; z-index: 120; width: min(420px, calc(100vw - 32px));
  display: grid; grid-template-columns: auto 1fr auto; align-items: start; gap: 16px;
  padding: 20px 18px 22px 20px; overflow: hidden;
  background: linear-gradient(135deg, rgba(48, 21, 6, .94), rgba(26, 10, 2, .96));
  -webkit-backdrop-filter: blur(18px) saturate(1.2); backdrop-filter: blur(18px) saturate(1.2);
  border: 1px solid rgba(201, 169, 110, .32);
  box-shadow: 0 34px 70px -20px rgba(0, 0, 0, .7), 0 0 0 1px rgba(0, 0, 0, .25), inset 0 1px 0 rgba(244, 230, 191, .07);
  color: #F6EFE4; font-family: 'Be Vietnam Pro', system-ui, sans-serif;
}
.lux-toast.is-lowered { top: 104px; }
.lux-toast--error { --tone: #E3A69A; --tone-soft: rgba(227, 166, 154, .14); border-color: rgba(227, 166, 154, .4); }
.lux-toast--info { --tone: #DCC69C; --tone-soft: rgba(220, 198, 156, .12); }
/* Đường sáng mảnh ở mép trên theo màu loại thông báo. */
.lux-toast::before { content: ""; position: absolute; left: 0; right: 0; top: 0; height: 1px; background: linear-gradient(90deg, transparent, var(--tone), transparent); opacity: .8; }

.lux-toast__icon {
  width: 42px; height: 42px; flex: none; display: flex; align-items: center; justify-content: center;
  border: 1px solid var(--tone); border-radius: 50%; color: var(--tone); background: var(--tone-soft);
  box-shadow: 0 0 0 5px rgba(201, 169, 110, .05);
}
.lux-toast__draw { stroke-dasharray: 30; stroke-dashoffset: 30; animation: toast-draw .7s cubic-bezier(.65, 0, .35, 1) .25s forwards; }
.lux-toast__draw--late { animation-delay: .65s; }
@keyframes toast-draw { to { stroke-dashoffset: 0; } }

.lux-toast__body { display: flex; flex-direction: column; gap: 4px; min-width: 0; padding-top: 2px; }
.lux-toast__title { font-family: 'Noto Serif Display', Georgia, serif; font-weight: 400; font-size: 19px; line-height: 1.25; color: #F6EFE4; }
.lux-toast__message { font-size: 14px; font-weight: 300; line-height: 1.55; color: #DCC69C; overflow-wrap: anywhere; }

.lux-toast__close {
  width: 32px; height: 32px; margin: -4px -4px 0 0; display: flex; align-items: center; justify-content: center;
  border: 1px solid transparent; border-radius: 50%; background: none; color: #B8A483; cursor: pointer;
  transition: color .3s ease, border-color .3s ease, rotate .5s cubic-bezier(.22, 1, .36, 1);
}
.lux-toast__close:hover { color: #F6EFE4; border-color: rgba(201, 169, 110, .4); rotate: 90deg; }
.lux-toast__close:focus-visible { outline: 1px solid #C9A96E; outline-offset: 2px; }

/* Thanh thời gian: rút dần từ phải sang trái, dừng khi rê chuột vào. */
.lux-toast__timer {
  position: absolute; left: 0; right: 0; bottom: 0; height: 2px; transform-origin: left;
  background: linear-gradient(90deg, rgba(201, 169, 110, .3), var(--tone));
  animation: toast-timer var(--toast-duration) linear forwards;
}
.is-paused .lux-toast__timer { animation-play-state: paused; }
@keyframes toast-timer { from { transform: scaleX(1); } to { transform: scaleX(0); } }

/* Vào: trượt từ phải, mờ nhòe tan dần. Ra: trượt nhẹ sang phải và mờ đi. */
.lux-toast-enter-active { transition: opacity .6s cubic-bezier(.22, 1, .36, 1), translate .8s cubic-bezier(.22, 1, .36, 1), filter .6s ease; }
.lux-toast-leave-active { transition: opacity .4s ease, translate .5s cubic-bezier(.4, 0, 1, 1); }
.lux-toast-enter-from { opacity: 0; translate: 48px 0; filter: blur(8px); }
.lux-toast-leave-to { opacity: 0; translate: 24px 0; }

@media (max-width: 900px) {
  .lux-toast, .lux-toast.is-lowered { top: auto; bottom: 16px; right: 16px; left: 16px; width: auto; }
  .lux-toast-enter-from { translate: 0 32px; }
  .lux-toast-leave-to { translate: 0 16px; }
}
@media (prefers-reduced-motion: reduce) {
  .lux-toast__draw { animation: none; stroke-dashoffset: 0; }
  .lux-toast__timer { animation: none; }
  .lux-toast-enter-active, .lux-toast-leave-active { transition: opacity .2s ease; }
  .lux-toast-enter-from, .lux-toast-leave-to { translate: none; filter: none; }
}
</style>
