<script setup>
import { computed, reactive, ref } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { useGuestStore } from '../../stores/guest'
import { notify } from '../notice'
import AuthSplit from '../AuthSplit.vue'
import IdCardSlot from '../../components/IdCardSlot.vue'
import { ID_SIDES, useIdentityImages } from '../../components/useIdentityImages'

const guest = useGuestStore()
const route = useRoute()
const router = useRouter()

const form = reactive({ fullName: '', phone: '', email: '', password: '' })
const confirmPassword = ref('')
const showPassword = ref(false)
const error = ref('')
const loading = ref(false)
const ids = useIdentityImages()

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
    // Ảnh CCCD (nếu khách chọn) chỉ tải lên sau khi đã có tài khoản.
    const imagesSaved = await ids.flush('/guest/identity-images')
    ids.clear()
    if (imagesSaved) notify(`Chào mừng ${guest.profile.fullName} đến với khách sạn.`, { title: 'Tạo tài khoản thành công' })
    else notify('Tài khoản đã được tạo nhưng chưa lưu được ảnh CCCD. Bạn có thể bổ sung trong mục Lịch sử đặt phòng.', { title: 'Tạo tài khoản thành công', type: 'info' })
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

    <div class="vt-stack auth-head">
      <span class="vt-eyebrow">Tài khoản khách</span>
      <h1 class="vt-display auth-title">Tạo tài khoản</h1>
    </div>

    <div v-if="error" class="vt-alert vt-alert--error" role="alert">{{ error }}</div>

    <form class="vt-stack auth-form" @submit.prevent="submit">
      <label class="vt-field">Họ và tên
        <input v-model.trim="form.fullName" autocomplete="name" required maxlength="100" placeholder="Nguyễn Văn A" autofocus>
      </label>
      <div class="auth-pair">
        <label class="vt-field" style="flex: 1 1 180px">Số điện thoại
          <input v-model.trim="form.phone" type="tel" autocomplete="tel" required placeholder="0912 345 678">
        </label>
        <label class="vt-field" style="flex: 1 1 220px">Email
          <input v-model.trim="form.email" type="email" autocomplete="email" required maxlength="100" placeholder="ban@email.com">
        </label>
      </div>

      <!-- Mật khẩu và nhập lại nằm cạnh nhau trên màn hình rộng để form vừa một màn hình. -->
      <div class="auth-pair">
        <div class="vt-stack" style="gap: 10px; flex: 1 1 220px">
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
            <span id="pw-hint" class="vt-muted" style="font-size: 12px; white-space: nowrap; text-align: right">{{ strengthText }}</span>
          </div>
        </div>

        <label class="vt-field" style="flex: 1 1 200px; align-self: flex-start" :style="mismatch ? 'border-color: var(--danger)' : ''">Nhập lại mật khẩu
          <input v-model="confirmPassword" :type="showPassword ? 'text' : 'password'" autocomplete="new-password" required>
        </label>
      </div>
      <span v-if="mismatch" style="margin-top: -8px; font-size: 13px; color: var(--danger)">Mật khẩu nhập lại chưa khớp.</span>

      <fieldset class="id-block">
        <legend>Ảnh CCCD/hộ chiếu <span>(không bắt buộc)</span></legend>
        <p class="id-note">Chỉ lễ tân xem được, tự xóa 30 ngày sau lần trả phòng cuối.</p>
        <div v-if="ids.state.error" class="vt-alert vt-alert--error" role="alert">{{ ids.state.error }}</div>
        <div class="id-grid">
          <IdCardSlot v-for="s in ID_SIDES" :key="s.key" compact :label="s.label" :src="ids.state.preview[s.key]" :disabled="loading"
                      @pick="(file) => ids.pick(s.key, file)" @remove="ids.remove(s.key)" />
        </div>
      </fieldset>

      <button type="submit" class="vt-btn vt-btn--gold vt-btn--lg auth-submit" :disabled="loading">{{ loading ? 'Đang tạo tài khoản...' : 'Tạo tài khoản' }}</button>
    </form>

    <p class="vt-muted" style="margin: 0; font-size: 14px">Đã có tài khoản? <RouterLink :to="{ path: '/login', query: route.query }" class="vt-link" style="color: var(--text)">Đăng nhập</RouterLink></p>
    <p class="vt-faint auth-note" style="padding-top: var(--auth-gap, 20px); border-top: 1px solid var(--line)">Số điện thoại đã có trong hồ sơ khách sạn (từng lưu trú trước đây)? Vui lòng liên hệ lễ tân để kích hoạt tài khoản, nhằm bảo vệ lịch sử lưu trú của bạn.</p>
  </AuthSplit>
</template>

<style scoped>
.id-block { margin: 0; padding: 0; border: 0; display: flex; flex-direction: column; gap: 8px; }
.id-block legend { padding: 0; font-size: 11px; letter-spacing: .12em; text-transform: uppercase; color: var(--muted); }
.id-block legend span { text-transform: none; letter-spacing: 0; color: var(--faint); }
.id-note { margin: 0; font-size: 12px; color: var(--faint); }
.id-grid { display: grid; grid-template-columns: repeat(2, minmax(0, 1fr)); gap: 12px; }
@media (max-width: 520px) { .id-grid { grid-template-columns: 1fr; } }
.perks { margin: 0; padding: 0; list-style: none; display: flex; flex-direction: column; gap: 12px; font-size: 15px; color: #E6D7BD; }
.perks li { display: flex; gap: 12px; align-items: center; }
.perks li::before { content: ""; width: 18px; height: 1px; background: var(--accent); flex: none; }
.meter { flex: 1; height: 2px; background: var(--line); }
.meter div { height: 2px; background: var(--accent); transition: width .3s ease; }
@media (prefers-reduced-motion: reduce) { .meter div { transition: none; } }
</style>
