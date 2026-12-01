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
.auth__bg { position: absolute; inset: 0; width: 100%; height: 100%; object-fit: cover; }
.auth__shade { position: absolute; inset: 0; background: linear-gradient(180deg, rgba(30, 11, 2, .58) 0%, rgba(30, 11, 2, .18) 45%, rgba(30, 11, 2, .9) 100%); }
.auth__main { flex: 1 1 480px; display: flex; flex-direction: column; justify-content: center; padding: 64px 6vw; }
.auth__panel { width: 100%; max-width: 460px; margin: 0 auto; gap: 30px; }
@media (max-width: 900px) {
  .auth__aside { min-height: 280px; padding: 32px 6vw; }
  .auth__main { padding: 48px 6vw; }
}
</style>
