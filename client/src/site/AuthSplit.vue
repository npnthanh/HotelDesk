<script setup>
import { hotel } from './hotel'

// Khung chung của trang đăng nhập / đăng ký: ảnh khách sạn bên trái, form trên nền espresso bên phải.
defineProps({ image: { type: String, required: true }, imageAlt: { type: String, default: '' } })
</script>

<template>
  <div class="auth">
    <aside class="auth__aside">
      <img :src="image" :alt="imageAlt" class="auth__bg">
      <div class="auth__shade" aria-hidden="true"></div>
      <RouterLink to="/" class="vt-logo" style="position: relative; align-self: flex-start" aria-label="Trang chủ">
        <small>Khách sạn</small>
        <span>{{ hotel.shortName }}</span>
      </RouterLink>
      <div class="vt-stack" style="position: relative; gap: 18px; max-width: 460px">
        <slot name="aside" />
      </div>
    </aside>
    <div class="auth__main">
      <div class="vt-stack auth__panel">
        <RouterLink to="/" class="vt-muted" style="text-decoration: none; font-size: 13px; letter-spacing: 0.12em">← Về trang chủ</RouterLink>
        <slot />
      </div>
    </div>
  </div>
</template>

<style scoped>
.auth { min-height: 100vh; display: flex; flex-wrap: wrap; }
.auth__aside { flex: 1 1 520px; position: relative; min-height: 420px; overflow: hidden; display: flex; flex-direction: column; justify-content: space-between; padding: 48px 5vw; }
.auth__bg { position: absolute; inset: 0; width: 100%; height: 100%; object-fit: cover; animation: auth-kenburns 14s var(--ease-lux) both; }
@keyframes auth-kenburns { from { scale: 1.15; } to { scale: 1; } }
.auth__aside::after { content: ""; position: absolute; inset: 24px; border: 1px solid rgba(230, 204, 148, .35); pointer-events: none; }
.auth__aside > :not(img):not(.auth__shade) { animation: auth-rise 1.2s var(--ease-lux) .2s both; }
.auth__panel { animation: auth-rise 1.2s var(--ease-lux) .35s both; }
@keyframes auth-rise { from { opacity: 0; translate: 0 28px; filter: blur(6px); } }
.auth__shade { position: absolute; inset: 0; background: linear-gradient(180deg, rgba(30, 11, 2, .58) 0%, rgba(30, 11, 2, .18) 45%, rgba(30, 11, 2, .9) 100%); }
.auth__main { background: radial-gradient(ellipse 70% 60% at 50% 0%, rgba(201, 169, 110, .08), transparent 70%); flex: 1 1 480px; display: flex; flex-direction: column; justify-content: center; padding: 64px 6vw; }
.auth__panel { width: 100%; max-width: 460px; margin: 0 auto; gap: var(--auth-gap); }
/* Laptop/desktop: đúng một màn hình. Cột form tự cuộn riêng chỉ khi màn hình quá thấp (dưới ~560px). */
@media (min-width: 901px) {
  .auth { height: 100vh; height: 100dvh; flex-wrap: nowrap; }
  .auth__aside { min-height: 0; padding: clamp(28px, 6vh, 48px) 5vw; }
  .auth__main { overflow-y: auto; padding: clamp(12px, calc(6vh - 18px), 64px) 6vw; }
  /* margin auto canh giữa theo chiều dọc nhưng vẫn cuộn được từ đầu khi nội dung cao hơn cột. */
  .auth__main { justify-content: flex-start; }
  .auth__panel { margin: auto; }
}
/* Laptop màn hẹp: thu cột ảnh để cột form đủ rộng, các ô đôi không phải xuống dòng. */
@media (min-width: 901px) and (max-width: 1180px) {
  .auth__aside { flex: 0 1 38%; }
}
@media (prefers-reduced-motion: reduce) { .auth__bg, .auth__aside > *, .auth__panel { animation: none; } }
@media (max-width: 900px) {
  .auth__aside { min-height: 280px; padding: 32px 6vw; }
  .auth__aside::after { inset: 14px; }
  .auth__main { padding: 48px 6vw; }
}
</style>
