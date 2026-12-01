<script setup>
import { computed, onMounted, ref } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import api from '../../api'
import { formatDate } from '../../format'
import { useGuestStore } from '../../stores/guest'
import { notify } from '../notice'
import AuthSplit from '../AuthSplit.vue'

const guest = useGuestStore()
const route = useRoute()
const router = useRouter()

const login = ref('')
const password = ref('')
const showPassword = ref(false)
const error = ref('')
const loading = ref(false)

// Chỉ quay về đường dẫn nội bộ, không theo redirect ra ngoài trang.
const redirect = computed(() => {
  const r = route.query.redirect
  return typeof r === 'string' && r.startsWith('/') && !r.startsWith('//') ? r : '/'
})

// Đến từ trang đặt phòng: hiện tóm tắt lựa chọn đang chờ.
const roomTypes = ref([])
const pending = computed(() => {
  if (!redirect.value.startsWith('/book?')) return null
  const q = new URLSearchParams(redirect.value.slice(6))
  if (!q.get('checkIn') || !q.get('checkOut')) return null
  const type = roomTypes.value.find((t) => t.id === Number(q.get('roomTypeId')))
  return { name: type?.name, checkIn: q.get('checkIn'), checkOut: q.get('checkOut'), guests: q.get('guests') }
})

async function submit() {
  error.value = ''
  loading.value = true
  try {
    await guest.login(login.value, password.value)
    notify(`Chào mừng ${guest.profile.fullName} trở lại.`)
    router.push(redirect.value)
  } catch (e) {
    error.value = e.message
  } finally {
    loading.value = false
  }
}

onMounted(() => {
  if (route.query.redirect?.startsWith?.('/book?')) api.get('/public/room-types').then((t) => (roomTypes.value = t)).catch(() => {})
})
</script>

<template>
  <AuthSplit image="/images/lobby.jpg" image-alt="Sảnh khách sạn Việt Thành">
    <template #aside>
      <span class="vt-eyebrow" style="color: var(--accent)">Hà Nội · Việt Nam</span>
      <p class="vt-display" style="font-style: italic; font-size: 32px; line-height: 1.2; color: #F6EFE4">Chào mừng bạn trở lại. Phòng của bạn đang chờ.</p>
    </template>

    <div class="vt-stack" style="gap: 12px">
      <span class="vt-eyebrow">Tài khoản khách</span>
      <h1 class="vt-display" style="font-size: 46px; line-height: 1.05">Đăng nhập</h1>
      <p class="vt-muted" style="margin: 0; font-size: 15px">Xem lịch sử đặt phòng và đặt phòng nhanh hơn.</p>
    </div>

    <div v-if="pending" class="pending">
      <svg aria-hidden="true" width="22" height="22" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round" style="color: var(--accent); flex: none"><rect x="3" y="5" width="18" height="16" rx="1" /><path d="M3 10h18M8 3v4M16 3v4" /></svg>
      <div class="vt-stack" style="gap: 2px; font-size: 14px">
        <span style="color: var(--ink); font-weight: 400">Đặt phòng đang chờ xác nhận</span>
        <span class="vt-muted">{{ pending.name ? `${pending.name} · ` : '' }}{{ formatDate(pending.checkIn) }} – {{ formatDate(pending.checkOut) }}{{ pending.guests ? ` · ${pending.guests} khách` : '' }}</span>
      </div>
    </div>

    <div v-if="error" class="vt-alert vt-alert--error" role="alert">{{ error }}</div>

    <form class="vt-stack" style="gap: 26px" @submit.prevent="submit">
      <label class="vt-field">Email hoặc số điện thoại
        <input v-model.trim="login" autocomplete="username" required autofocus>
      </label>
      <div class="vt-field vt-field-row">
        <label class="vt-stack" style="gap: 4px">Mật khẩu
          <input v-model="password" :type="showPassword ? 'text' : 'password'" autocomplete="current-password" required>
        </label>
        <button type="button" class="vt-icon-btn" :aria-label="showPassword ? 'Ẩn mật khẩu' : 'Hiện mật khẩu'" :aria-pressed="showPassword" @click="showPassword = !showPassword">
          <svg aria-hidden="true" width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round"><path d="M2 12s3.5-7 10-7 10 7 10 7-3.5 7-10 7S2 12 2 12z" /><circle cx="12" cy="12" r="3" /></svg>
        </button>
      </div>
      <button type="submit" class="vt-btn vt-btn--gold vt-btn--lg" style="margin-top: 8px" :disabled="loading">{{ loading ? 'Đang đăng nhập...' : 'Đăng nhập' }}</button>
    </form>

    <div class="divider"><span>Lần đầu ghé thăm?</span></div>
    <RouterLink :to="{ path: '/register', query: route.query }" class="vt-btn vt-btn--ghost">Tạo tài khoản</RouterLink>
    <p class="vt-faint" style="margin: 0; font-size: 13px">Đã từng lưu trú tại khách sạn nhưng chưa có tài khoản? Vui lòng liên hệ lễ tân để kích hoạt bằng số điện thoại cũ.</p>
  </AuthSplit>
</template>

<style scoped>
.pending { display: flex; gap: 16px; align-items: center; padding: 16px 18px; border: 1px solid var(--line-strong); background: var(--bg-raised); }
.divider { display: flex; align-items: center; gap: 16px; font-size: 12px; letter-spacing: 0.1em; text-transform: uppercase; color: var(--faint); }
.divider::before, .divider::after { content: ""; flex: 1; height: 1px; background: var(--line); }
</style>
