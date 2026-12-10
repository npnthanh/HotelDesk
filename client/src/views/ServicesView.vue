<script setup>
import { onMounted, reactive, ref } from 'vue'
import api from '../api'
import { formatMoney } from '../format'
import UiModal from '../components/UiModal.vue'

const items = ref([])
const error = ref('')
const message = ref('')
const saving = ref(false)
const open = ref(false)
const formError = ref('')

const emptyForm = () => ({ id: null, name: '', price: null, isActive: true })
const form = reactive(emptyForm())

async function load() {
  try {
    items.value = await api.get('/service-items', { params: { includeInactive: true } })
  } catch (e) {
    error.value = e.message
  }
}

const reset = () => Object.assign(form, emptyForm())

function openForm(s = null) {
  Object.assign(form, s ?? emptyForm())
  formError.value = ''
  message.value = ''
  open.value = true
}

async function submit(body, id, errorTarget = error) {
  error.value = ''
  formError.value = ''
  message.value = ''
  saving.value = true
  try {
    if (id) await api.put(`/service-items/${id}`, body)
    else await api.post('/service-items', body)
    await load()
    return true
  } catch (e) {
    errorTarget.value = e.message
    return false
  } finally {
    saving.value = false
  }
}

async function save() {
  const name = form.name
  const id = form.id
  if (await submit({ name: form.name, price: form.price, isActive: form.isActive }, id, formError)) {
    message.value = id ? `Đã cập nhật dịch vụ ${name}.` : `Đã thêm dịch vụ ${name}.`
    open.value = false
    reset()
  }
}

// Ngừng cung cấp thay vì xóa: các đơn cũ vẫn giữ lịch sử dùng dịch vụ.
async function toggle(s) {
  if (await submit({ name: s.name, price: s.price, isActive: !s.isActive }, s.id))
    message.value = s.isActive ? `Đã ngừng cung cấp ${s.name}.` : `Đã cung cấp lại ${s.name}.`
}

onMounted(load)
</script>

<template>
  <div class="row">
    <h1>Dịch vụ</h1>
    <div class="spacer" />
    <button class="btn btn-primary" @click="openForm()">+ Thêm dịch vụ</button>
  </div>
  <div v-if="error" class="alert alert-error">{{ error }}</div>
  <div v-if="message" class="alert alert-success">{{ message }}</div>

  <section class="card">
    <table v-if="items.length">
      <thead><tr><th>Dịch vụ</th><th class="num">Đơn giá</th><th>Trạng thái</th><th></th></tr></thead>
      <tbody>
        <tr v-for="s in items" :key="s.id" :class="{ inactive: !s.isActive }">
          <td>{{ s.name }}</td>
          <td class="num">{{ formatMoney(s.price) }}</td>
          <td><span class="badge" :class="s.isActive ? 'available' : 'checked-out'">{{ s.isActive ? 'Đang cung cấp' : 'Ngừng cung cấp' }}</span></td>
          <td class="actions">
            <button class="btn btn-sm" @click="openForm(s)">Sửa</button>
            <button class="btn btn-sm" :disabled="saving" @click="toggle(s)">{{ s.isActive ? 'Ngừng' : 'Cung cấp lại' }}</button>
          </td>
        </tr>
      </tbody>
    </table>
    <div v-else class="empty">Chưa có dịch vụ.</div>
    <p class="muted" style="margin: 14px 0 0">Đổi giá chỉ áp dụng cho lần dùng sau. Dịch vụ khách đã dùng giữ đơn giá cũ.</p>
  </section>

  <UiModal v-model="open" :title="form.id ? `Sửa dịch vụ ${form.name}` : 'Thêm dịch vụ'" size="sm">
    <form id="service-form" class="form-grid" @submit.prevent="save">
      <div v-if="formError" class="alert alert-error span-2" role="alert">{{ formError }}</div>
      <label class="field span-2">Tên dịch vụ<input v-model="form.name" required maxlength="100" placeholder="Ăn sáng" /></label>
      <label class="field span-2">Đơn giá (đ)<input v-model.number="form.price" type="number" min="0" step="1000" required /></label>
      <label class="check span-2"><input v-model="form.isActive" type="checkbox" /> Đang cung cấp</label>
    </form>
    <template #footer>
      <button type="button" class="btn" @click="open = false">Hủy</button>
      <button type="submit" form="service-form" class="btn btn-primary" :disabled="saving">{{ saving ? 'Đang lưu...' : form.id ? 'Lưu thay đổi' : 'Thêm dịch vụ' }}</button>
    </template>
  </UiModal>
</template>

<style scoped>
.check { display: flex; align-items: center; gap: 8px; font-size: 14px; }
.check input { width: auto; }
.actions { display: flex; gap: 6px; justify-content: flex-end; }
tr.inactive td:first-child { color: var(--muted); }
</style>
