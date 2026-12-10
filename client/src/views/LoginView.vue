<script setup>
import { ref } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { useAuthStore } from '../stores/auth'
import '../styles.css'

const auth = useAuthStore()
const router = useRouter()
const route = useRoute()

const username = ref('')
const password = ref('')
const error = ref('')
const loading = ref(false)

async function submit() {
  error.value = ''
  loading.value = true
  try {
    await auth.login(username.value, password.value)
    router.push(route.query.redirect || '/admin')
  } catch (e) {
    error.value = e.message
  } finally {
    loading.value = false
  }
}
</script>

<template>
  <div class="login-page">
    <aside class="login-brand">
      <img src="/images/lobby.jpg" alt="" class="login-bg">
      <div class="login-shade" aria-hidden="true"></div>
      <div class="login-brand-text">
        <span class="brand-mark" aria-hidden="true">VT</span>
        <p class="login-quote">Mỗi vị khách là một câu chuyện. Hãy bắt đầu ca làm việc của bạn.</p>
        <span class="login-sub">Khách sạn Việt Thành · HotelDesk</span>
      </div>
    </aside>
    <main class="login-main">
      <form class="login-card" @submit.prevent="submit">
        <div>
          <span class="eyebrow">Khu vực nhân viên</span>
          <h1>Đăng nhập</h1>
          <p class="muted" style="margin: 0">Dành cho lễ tân và quản trị viên khách sạn.</p>
        </div>
        <div v-if="error" class="alert alert-error" role="alert">{{ error }}</div>
        <label class="field">Tên đăng nhập
          <input v-model.trim="username" autocomplete="username" required autofocus />
        </label>
        <label class="field">Mật khẩu
          <input v-model="password" type="password" autocomplete="current-password" required />
        </label>
        <button class="btn btn-primary login-btn" :disabled="loading">{{ loading ? 'Đang đăng nhập...' : 'Đăng nhập' }}</button>
      </form>
    </main>
  </div>
</template>

<style scoped>
.login-page { min-height: 100vh; display: flex; flex-wrap: wrap; background: var(--bg); }
.login-brand { position: relative; flex: 1 1 480px; min-height: 260px; overflow: hidden; display: flex; align-items: flex-end; padding: 48px; }
.login-bg { position: absolute; inset: 0; width: 100%; height: 100%; object-fit: cover; }
.login-shade { position: absolute; inset: 0; background: linear-gradient(180deg, rgba(43, 17, 3, .35) 0%, rgba(43, 17, 3, .9) 100%); }
.login-brand-text { position: relative; display: flex; flex-direction: column; gap: 16px; max-width: 440px; color: #f6efe4; }
.brand-mark { display: grid; place-items: center; width: 46px; height: 46px; border-radius: 11px; border: 1px solid rgba(201, 169, 110, .7); color: #c9a96e; font-family: var(--serif); font-size: 17px; }
.login-quote { margin: 0; font-family: var(--serif); font-style: italic; font-size: 30px; line-height: 1.3; text-wrap: balance; }
.login-sub { font-size: 12px; letter-spacing: .14em; text-transform: uppercase; color: #c9a96e; }
.login-main { flex: 1 1 420px; display: grid; place-items: center; padding: 48px 24px; }
.login-card { width: 100%; max-width: 380px; display: flex; flex-direction: column; gap: 18px; }
.login-card h1 { margin: 6px 0 6px; font-size: 38px; }
.eyebrow { font-size: 11.5px; font-weight: 600; letter-spacing: .14em; text-transform: uppercase; color: var(--gold-text); }
.login-btn { min-height: 46px; margin-top: 4px; font-size: 15px; }
@media (max-width: 900px) { .login-brand { padding: 28px 24px; } .login-quote { font-size: 22px; } }
</style>
