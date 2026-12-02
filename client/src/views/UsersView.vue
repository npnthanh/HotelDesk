<script setup>
import { onMounted, reactive, ref } from 'vue'
import api from '../api'
import { useAuthStore } from '../stores/auth'
import UiSelect from '../components/UiSelect.vue'

const auth = useAuthStore()
const users = ref([])
const error = ref('')
const message = ref('')
const busy = ref(false)

const roles = { Admin: 'Quản trị viên', Receptionist: 'Lễ tân' }
const roleOptions = Object.entries(roles).map(([value, label]) => ({ value, label }))

const emptyForm = () => ({ username: '', fullName: '', password: '', role: 'Receptionist' })
const form = reactive(emptyForm())

// Ô đặt lại mật khẩu mở ngay dưới dòng của nhân viên đang chọn.
const resetFor = ref(null)
const newPassword = ref('')

async function load() {
  try {
    users.value = await api.get('/users')
  } catch (e) {
    error.value = e.message
  }
}

async function run(action, success) {
  error.value = ''
  message.value = ''
  busy.value = true
  try {
    await action()
    message.value = success
    await load()
    return true
  } catch (e) {
    error.value = e.message
    return false
  } finally {
    busy.value = false
  }
}

async function create() {
  const name = form.username
  if (await run(() => api.post('/users', { ...form }), `Đã tạo tài khoản ${name}.`)) Object.assign(form, emptyForm())
}

const toggleActive = (u) => {
  if (u.isActive && !confirm(`Khóa tài khoản ${u.username}? Người này sẽ không đăng nhập lại được.`)) return
  run(() => api.put(`/users/${u.id}/active`, { isActive: !u.isActive }), u.isActive ? `Đã khóa ${u.username}.` : `Đã mở khóa ${u.username}.`)
}

function openReset(u) {
  resetFor.value = resetFor.value === u.id ? null : u.id
  newPassword.value = ''
}

async function resetPassword(u) {
  if (await run(() => api.put(`/users/${u.id}/password`, { password: newPassword.value }), `Đã đặt mật khẩu mới cho ${u.username}.`)) {
    resetFor.value = null
    newPassword.value = ''
  }
}

onMounted(load)
</script>

<template>
  <h1>Tài khoản nhân viên</h1>
  <div v-if="error" class="alert alert-error">{{ error }}</div>
  <div v-if="message" class="alert alert-success">{{ message }}</div>

  <form class="card" @submit.prevent="create">
    <h2>Tạo tài khoản</h2>
    <div class="row">
      <label class="field">Tên đăng nhập<input v-model="form.username" required pattern="[a-zA-Z0-9._\-]{3,50}" title="3–50 ký tự: chữ, số, dấu chấm, gạch dưới, gạch ngang" autocomplete="off" style="width: 160px" /></label>
      <label class="field" style="flex: 1">Họ tên<input v-model="form.fullName" required maxlength="100" /></label>
      <label class="field">Mật khẩu<input v-model="form.password" type="password" required minlength="8" autocomplete="new-password" style="width: 170px" /></label>
      <label class="field">Vai trò<UiSelect v-model="form.role" :options="roleOptions" style="min-width: 150px" /></label>
      <button class="btn btn-primary" :disabled="busy">Tạo</button>
    </div>
    <p class="muted" style="margin: 10px 0 0">Lễ tân dùng được sơ đồ phòng, đặt phòng, khách hàng, liên hệ. Quản trị viên dùng thêm hạng phòng, dịch vụ, doanh thu và tài khoản.</p>
  </form>

  <section class="card">
    <table>
      <thead><tr><th>Tên đăng nhập</th><th>Họ tên</th><th>Vai trò</th><th>Trạng thái</th><th></th></tr></thead>
      <tbody>
        <template v-for="u in users" :key="u.id">
          <tr>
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
          <tr v-if="resetFor === u.id" class="reset-row">
            <td colspan="5">
              <form class="row" @submit.prevent="resetPassword(u)">
                <label class="field">Mật khẩu mới cho {{ u.username }}<input v-model="newPassword" type="password" required minlength="8" autocomplete="new-password" style="width: 220px" /></label>
                <button class="btn btn-primary" :disabled="busy">Lưu mật khẩu</button>
                <button type="button" class="btn" @click="resetFor = null">Hủy</button>
              </form>
            </td>
          </tr>
        </template>
      </tbody>
    </table>
    <p class="muted" style="margin: 10px 0 0">Tài khoản bị khóa không đăng nhập được nữa. Phiên đang mở của người đó vẫn dùng được tối đa 8 giờ.</p>
  </section>
</template>

<style scoped>
.actions { display: flex; gap: 6px; justify-content: flex-end; }
.reset-row td { background: #f9fafb; }
</style>
