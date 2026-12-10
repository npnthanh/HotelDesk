<script setup>
import { computed, onMounted, reactive, ref } from 'vue'
import api from '../api'
import { useAuthStore } from '../stores/auth'
import UiSelect from '../components/UiSelect.vue'
import UiModal from '../components/UiModal.vue'

const auth = useAuthStore()
const users = ref([])
const error = ref('')
const message = ref('')
const busy = ref(false)

const roles = { Admin: 'Quản trị viên', Receptionist: 'Lễ tân' }
const roleOptions = Object.entries(roles).map(([value, label]) => ({ value, label }))

const emptyForm = () => ({ username: '', fullName: '', password: '', role: 'Receptionist' })
const form = reactive(emptyForm())

const createOpen = ref(false)
const formError = ref('')
// Đặt lại mật khẩu: mở hộp thoại cho nhân viên đang chọn.
const resetFor = ref(null)
const newPassword = ref('')
const resetOpen = computed({ get: () => resetFor.value !== null, set: (v) => { if (!v) resetFor.value = null } })
const resetUser = computed(() => users.value.find((u) => u.id === resetFor.value))

async function load() {
  try {
    users.value = await api.get('/users')
  } catch (e) {
    error.value = e.message
  }
}

async function run(action, success, errorTarget = error) {
  error.value = ''
  formError.value = ''
  message.value = ''
  busy.value = true
  try {
    await action()
    message.value = success
    await load()
    return true
  } catch (e) {
    errorTarget.value = e.message
    return false
  } finally {
    busy.value = false
  }
}

async function create() {
  const name = form.username
  if (await run(() => api.post('/users', { ...form }), `Đã tạo tài khoản ${name}.`, formError)) {
    createOpen.value = false
    Object.assign(form, emptyForm())
  }
}

const toggleActive = (u) => {
  if (u.isActive && !confirm(`Khóa tài khoản ${u.username}? Người này sẽ không đăng nhập lại được.`)) return
  run(() => api.put(`/users/${u.id}/active`, { isActive: !u.isActive }), u.isActive ? `Đã khóa ${u.username}.` : `Đã mở khóa ${u.username}.`)
}

function openCreate() {
  Object.assign(form, emptyForm())
  formError.value = ''
  message.value = ''
  createOpen.value = true
}

function openReset(u) {
  resetFor.value = u.id
  newPassword.value = ''
  formError.value = ''
  message.value = ''
}

async function resetPassword(u) {
  if (await run(() => api.put(`/users/${u.id}/password`, { password: newPassword.value }), `Đã đặt mật khẩu mới cho ${u.username}.`, formError)) {
    resetFor.value = null
    newPassword.value = ''
  }
}

onMounted(load)
</script>

<template>
  <div class="row">
    <h1>Tài khoản nhân viên</h1>
    <div class="spacer" />
    <button class="btn btn-primary" @click="openCreate">+ Tạo tài khoản</button>
  </div>
  <div v-if="error" class="alert alert-error">{{ error }}</div>
  <div v-if="message" class="alert alert-success">{{ message }}</div>

  <section class="card">
    <table>
      <thead><tr><th>Tên đăng nhập</th><th>Họ tên</th><th>Vai trò</th><th>Trạng thái</th><th></th></tr></thead>
      <tbody>
        <tr v-for="u in users" :key="u.id">
          <td><strong>{{ u.username }}</strong><span v-if="u.id === auth.user?.id" class="muted"> (bạn)</span></td>
          <td>{{ u.fullName }}</td>
          <td>{{ roles[u.role] }}</td>
          <td><span class="badge" :class="u.isActive ? 'available' : 'cancelled'">{{ u.isActive ? 'Đang hoạt động' : 'Đã khóa' }}</span></td>
          <td class="actions">
            <button class="btn btn-sm" @click="openReset(u)">Đặt lại mật khẩu</button>
            <button class="btn btn-sm" :class="{ 'btn-danger': u.isActive }" :disabled="busy || u.id === auth.user?.id" @click="toggleActive(u)">
              {{ u.isActive ? 'Khóa' : 'Mở khóa' }}
            </button>
          </td>
        </tr>
      </tbody>
    </table>
    <p class="muted" style="margin: 14px 0 0">Tài khoản bị khóa không đăng nhập được nữa. Phiên đang mở của người đó vẫn dùng được tối đa 8 giờ.</p>
  </section>

  <UiModal v-model="createOpen" title="Tạo tài khoản nhân viên">
    <form id="user-form" class="form-grid" @submit.prevent="create">
      <div v-if="formError" class="alert alert-error span-2" role="alert">{{ formError }}</div>
      <label class="field">Tên đăng nhập<input v-model="form.username" required pattern="[a-zA-Z0-9._\-]{3,50}" title="3–50 ký tự: chữ, số, dấu chấm, gạch dưới, gạch ngang" autocomplete="off" /></label>
      <label class="field">Vai trò<UiSelect v-model="form.role" :options="roleOptions" /></label>
      <label class="field span-2">Họ tên<input v-model="form.fullName" required maxlength="100" /></label>
      <label class="field span-2">Mật khẩu (ít nhất 8 ký tự)<input v-model="form.password" type="password" required minlength="8" autocomplete="new-password" /></label>
      <p class="form-hint span-2">Lễ tân dùng được sơ đồ phòng, đặt phòng, khách hàng, liên hệ. Quản trị viên dùng thêm hạng phòng, dịch vụ, doanh thu và tài khoản.</p>
    </form>
    <template #footer>
      <button type="button" class="btn" @click="createOpen = false">Hủy</button>
      <button type="submit" form="user-form" class="btn btn-primary" :disabled="busy">{{ busy ? 'Đang tạo...' : 'Tạo tài khoản' }}</button>
    </template>
  </UiModal>

  <UiModal v-model="resetOpen" title="Đặt lại mật khẩu" :subtitle="resetUser ? `${resetUser.fullName} · ${resetUser.username}` : ''" size="sm">
    <form id="reset-form" class="form-grid" @submit.prevent="resetPassword(resetUser)">
      <div v-if="formError" class="alert alert-error span-2" role="alert">{{ formError }}</div>
      <label class="field span-2">Mật khẩu mới (ít nhất 8 ký tự)<input v-model="newPassword" type="password" required minlength="8" autocomplete="new-password" /></label>
    </form>
    <template #footer>
      <button type="button" class="btn" @click="resetOpen = false">Hủy</button>
      <button type="submit" form="reset-form" class="btn btn-primary" :disabled="busy">Lưu mật khẩu</button>
    </template>
  </UiModal>
</template>

<style scoped>
.actions { display: flex; gap: 6px; justify-content: flex-end; }
</style>
