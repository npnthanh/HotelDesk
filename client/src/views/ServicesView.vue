<script setup>
import { onMounted, reactive, ref } from 'vue'
import api from '../api'
import { formatMoney } from '../format'

const items = ref([])
const error = ref('')
const message = ref('')
const saving = ref(false)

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

function edit(s) {
  Object.assign(form, s)
  message.value = ''
  error.value = ''
}

async function submit(body, id) {
  error.value = ''
  message.value = ''
  saving.value = true
  try {
    if (id) await api.put(`/service-items/${id}`, body)
    else await api.post('/service-items', body)
    await load()
    return true
  } catch (e) {
    error.value = e.message
    return false
  } finally {
    saving.value = false
  }
}

async function save() {
  const name = form.name
  const id = form.id
  if (await submit({ name: form.name, price: form.price, isActive: form.isActive }, id)) {
    message.value = id ? `Đã cập nhật dịch vụ ${name}.` : `Đã thêm dịch vụ ${name}.`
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
  <h1>Dịch vụ</h1>
  <div v-if="error" class="alert alert-error">{{ error }}</div>
  <div v-if="message" class="alert alert-success">{{ message }}</div>

  <form class="card" @submit.prevent="save">
    <h2>{{ form.id ? `Sửa dịch vụ ${form.name}` : 'Thêm dịch vụ' }}</h2>
    <div class="row">
      <label class="field" style="flex: 1">Tên dịch vụ<input v-model="form.name" required maxlength="100" placeholder="Ăn sáng" /></label>
      <label class="field">Đơn giá (đ)<input v-model.number="form.price" type="number" min="0" step="1000" required style="width: 160px" /></label>
      <label class="check"><input v-model="form.isActive" type="checkbox" /> Đang cung cấp</label>
      <button class="btn btn-primary" :disabled="saving">{{ form.id ? 'Lưu' : 'Thêm' }}</button>
      <button v-if="form.id" type="button" class="btn" @click="reset">Hủy</button>
    </div>
    <p class="muted" style="margin: 10px 0 0">Đổi giá chỉ áp dụng cho lần dùng sau. Dịch vụ khách đã dùng giữ đơn giá cũ.</p>
  </form>

  <section class="card">
    <table v-if="items.length">
      <thead><tr><th>Dịch vụ</th><th class="num">Đơn giá</th><th>Trạng thái</th><th></th></tr></thead>
      <tbody>
        <tr v-for="s in items" :key="s.id" :class="{ inactive: !s.isActive }">
          <td>{{ s.name }}</td>
          <td class="num">{{ formatMoney(s.price) }}</td>
          <td><span class="badge" :class="s.isActive ? 'available' : 'checked-out'">{{ s.isActive ? 'Đang cung cấp' : 'Ngừng cung cấp' }}</span></td>
          <td class="actions">
            <button class="btn btn-sm" @click="edit(s)">Sửa</button>
            <button class="btn btn-sm" :disabled="saving" @click="toggle(s)">{{ s.isActive ? 'Ngừng' : 'Cung cấp lại' }}</button>
          </td>
        </tr>
      </tbody>
    </table>
    <div v-else class="empty">Chưa có dịch vụ.</div>
  </section>
</template>

<style scoped>
.check { display: flex; align-items: center; gap: 6px; font-size: 14px; padding-bottom: 9px; }
.check input { width: auto; }
.actions { display: flex; gap: 6px; justify-content: flex-end; }
tr.inactive td:first-child { color: var(--muted); }
</style>
