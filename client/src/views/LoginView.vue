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
    <form class="card login-card" @submit.prevent="submit">
      <h1>HotelDesk</h1>
      <p class="muted">Đăng nhập dành cho nhân viên khách sạn</p>
      <div v-if="error" class="alert alert-error">{{ error }}</div>
      <label class="field">Tên đăng nhập
        <input v-model.trim="username" autocomplete="username" required autofocus />
      </label>
      <label class="field">Mật khẩu
        <input v-model="password" type="password" autocomplete="current-password" required />
      </label>
      <button class="btn btn-primary" :disabled="loading">{{ loading ? 'Đang đăng nhập...' : 'Đăng nhập' }}</button>
      <a href="/" class="muted" style="text-align: center">← Về trang khách sạn</a>
    </form>
  </div>
</template>

<style scoped>
.login-page { min-height: 100vh; display: grid; place-items: center; padding: 16px; }
.login-card { width: 100%; max-width: 360px; display: flex; flex-direction: column; gap: 12px; padding: 28px; }
.login-card h1 { margin: 0; }
</style>
