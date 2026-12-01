<script setup>
import { computed, reactive, ref } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { useGuestStore } from '../../stores/guest'
import { notify } from '../notice'
import AuthSplit from '../AuthSplit.vue'

const guest = useGuestStore()
const route = useRoute()
const router = useRouter()

const form = reactive({ fullName: '', phone: '', email: '', password: '' })
const confirmPassword = ref('')
const showPassword = ref(false)
const error = ref('')
const loading = ref(false)

const redirect = computed(() => {
  const r = route.query.redirect
  return typeof r === 'string' && r.startsWith('/') && !r.startsWith('//') ? r : '/'
})

// Backend yêu cầu mật khẩu tối thiểu 8 ký tự.
const MIN = 8
const strength = computed(() => Math.min(1, form.password.length / MIN))
const strengthText = computed(() => {
  const left = MIN - form.password.length
  return left > 0 ? `Cần thêm ${left} ký tự (tối thiểu ${MIN})` : 'Đủ độ dài'
})
const mismatch = computed(() => confirmPassword.value.length > 0 && confirmPassword.value !== form.password)

async function submit() {
  error.value = ''
  if (form.password !== confirmPassword.value) {
    error.value = 'Mật khẩu nhập lại không khớp.'
    return
  }
  loading.value = true
  try {
    await guest.register({ ...form, phone: form.phone.replace(/\s/g, '') })
    notify(`Tạo tài khoản thành công. Chào mừng ${guest.profile.fullName}!`)
    router.push(redirect.value)
  } catch (e) {
    error.value = e.message
  } finally {
    loading.value = false
  }
}

</script>

<template>
  <AuthSplit image="/images/room-standard.webp" image-alt="Phòng nghỉ tại khách sạn Việt Thành">
    <template #aside>
      <p class="vt-display" style="font-style: italic; font-size: 32px; line-height: 1.2; color: #F6EFE4">Một tài khoản, mọi kỳ nghỉ của bạn ở cùng một nơi.</p>
      <ul class="perks">
        <li>Đặt phòng trực tuyến, không cần đặt cọc</li>
        <li>Theo dõi và tự hủy đơn trước khi nhận phòng</li>
        <li>Xem tổng hóa đơn sau mỗi lần lưu trú</li>
      </ul>
    </template>

    <div class="vt-stack" style="gap: 12px">
      <span class="vt-eyebrow">Tài khoản khách</span>
      <h1 class="vt-display" style="font-size: 46px; line-height: 1.05">Tạo tài khoản</h1>
    </div>

    <div v-if="error" class="vt-alert vt-alert--error" role="alert">{{ error }}</div>

    <form class="vt-stack" style="gap: 24px" @submit.prevent="submit">
      <label class="vt-field">Họ và tên
        <input v-model.trim="form.fullName" autocomplete="name" required maxlength="100" placeholder="Nguyễn Văn A" autofocus>
      </label>
      <div style="display: flex; flex-wrap: wrap; gap: 24px">
        <label class="vt-field" style="flex: 1 1 180px">Số điện thoại
          <input v-model.trim="form.phone" type="tel" autocomplete="tel" required placeholder="0912 345 678">
        </label>
        <label class="vt-field" style="flex: 1 1 220px">Email
          <input v-model.trim="form.email" type="email" autocomplete="email" required maxlength="100" placeholder="ban@email.com">
        </label>
      </div>

      <div class="vt-stack" style="gap: 10px">
        <div class="vt-field vt-field-row">
          <label class="vt-stack" style="gap: 4px">Mật khẩu
            <input v-model="form.password" :type="showPassword ? 'text' : 'password'" autocomplete="new-password" required :minlength="MIN" maxlength="100" aria-describedby="pw-hint">
          </label>
          <button type="button" class="vt-icon-btn" :aria-label="showPassword ? 'Ẩn mật khẩu' : 'Hiện mật khẩu'" :aria-pressed="showPassword" @click="showPassword = !showPassword">
            <svg aria-hidden="true" width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round"><path d="M2 12s3.5-7 10-7 10 7 10 7-3.5 7-10 7S2 12 2 12z" /><circle cx="12" cy="12" r="3" /></svg>
          </button>
        </div>
        <div style="display: flex; align-items: center; gap: 12px">
          <div class="meter" aria-hidden="true"><div :style="{ width: `${Math.round(strength * 100)}%` }"></div></div>
          <span id="pw-hint" class="vt-muted" style="font-size: 12px; min-width: 170px; text-align: right">{{ strengthText }}</span>
        </div>
      </div>

      <label class="vt-field" :style="mismatch ? 'border-color: var(--danger)' : ''">Nhập lại mật khẩu
        <input v-model="confirmPassword" :type="showPassword ? 'text' : 'password'" autocomplete="new-password" required>
      </label>
      <span v-if="mismatch" style="margin-top: -14px; font-size: 13px; color: var(--danger)">Mật khẩu nhập lại chưa khớp.</span>

      <button type="submit" class="vt-btn vt-btn--gold vt-btn--lg" style="margin-top: 8px" :disabled="loading">{{ loading ? 'Đang tạo tài khoản...' : 'Tạo tài khoản' }}</button>
    </form>

    <p class="vt-muted" style="margin: 0; font-size: 14px">Đã có tài khoản? <RouterLink :to="{ path: '/login', query: route.query }" class="vt-link" style="color: var(--text)">Đăng nhập</RouterLink></p>
    <p class="vt-faint" style="margin: 0; padding-top: 20px; border-top: 1px solid var(--line); font-size: 13px">Số điện thoại đã có trong hồ sơ khách sạn (từng lưu trú trước đây)? Vui lòng liên hệ lễ tân để kích hoạt tài khoản, nhằm bảo vệ lịch sử lưu trú của bạn.</p>
  </AuthSplit>
</template>

<style scoped>
.perks { margin: 0; padding: 0; list-style: none; display: flex; flex-direction: column; gap: 12px; font-size: 15px; color: #E6D7BD; }
.perks li { display: flex; gap: 12px; align-items: center; }
.perks li::before { content: ""; width: 18px; height: 1px; background: var(--accent); flex: none; }
.meter { flex: 1; height: 2px; background: var(--line); }
.meter div { height: 2px; background: var(--accent); transition: width .3s ease; }
@media (prefers-reduced-motion: reduce) { .meter div { transition: none; } }
</style>
