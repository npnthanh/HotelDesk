<script setup>
import { onMounted, reactive, ref } from 'vue'
import api from '../api'
import { formatMoney } from '../format'

const types = ref([])
const error = ref('')
const message = ref('')
const saving = ref(false)

const emptyForm = () => ({ id: null, name: '', pricePerNight: null, capacity: 2, description: '' })
const form = reactive(emptyForm())

async function load() {
  try {
    types.value = await api.get('/room-types')
  } catch (e) {
    error.value = e.message
  }
}

function edit(t) {
  Object.assign(form, { ...t, description: t.description ?? '' })
  message.value = ''
  error.value = ''
}

function reset() {
  Object.assign(form, emptyForm())
}

async function save() {
  error.value = ''
  message.value = ''
  saving.value = true
  try {
    const body = { name: form.name, pricePerNight: form.pricePerNight, capacity: form.capacity, description: form.description || null }
    if (form.id) await api.put(`/room-types/${form.id}`, body)
    else await api.post('/room-types', body)
    message.value = form.id ? `Đã cập nhật hạng phòng ${form.name}.` : `Đã thêm hạng phòng ${form.name}.`
    reset()
    await load()
  } catch (e) {
    error.value = e.message
  } finally {
    saving.value = false
  }
}

async function remove(t) {
  if (!confirm(`Xóa hạng phòng ${t.name}?`)) return
  error.value = ''
  message.value = ''
  try {
    await api.delete(`/room-types/${t.id}`)
    message.value = `Đã xóa hạng phòng ${t.name}.`
    if (form.id === t.id) reset()
    await load()
  } catch (e) {
    error.value = e.message
  }
}

onMounted(load)
</script>

<template>
  <h1>Hạng phòng &amp; giá</h1>
  <div v-if="error" class="alert alert-error">{{ error }}</div>
  <div v-if="message" class="alert alert-success">{{ message }}</div>

  <form class="card" @submit.prevent="save">
    <h2>{{ form.id ? `Sửa hạng phòng ${form.name}` : 'Thêm hạng phòng' }}</h2>
    <div class="row">
      <label class="field" style="flex: 1">Tên hạng<input v-model="form.name" required maxlength="100" placeholder="Deluxe" /></label>
      <label class="field">Giá mỗi đêm (đ)<input v-model.number="form.pricePerNight" type="number" min="0" step="10000" required style="width: 160px" /></label>
      <label class="field">Sức chứa<input v-model.number="form.capacity" type="number" min="1" max="20" required style="width: 90px" /></label>
      <label class="field" style="flex: 2">Mô tả<input v-model="form.description" maxlength="500" placeholder="Ban công, view thành phố" /></label>
      <button class="btn btn-primary" :disabled="saving">{{ form.id ? 'Lưu' : 'Thêm' }}</button>
      <button v-if="form.id" type="button" class="btn" @click="reset">Hủy</button>
    </div>
    <p class="muted" style="margin: 10px 0 0">Đổi giá chỉ áp dụng cho đơn đặt sau đó. Đơn đã đặt giữ nguyên giá lúc đặt.</p>
  </form>

  <section class="card">
    <table v-if="types.length">
      <thead><tr><th>Hạng phòng</th><th class="num">Giá mỗi đêm</th><th class="num">Sức chứa</th><th class="num">Số phòng</th><th>Mô tả</th><th></th></tr></thead>
      <tbody>
        <tr v-for="t in types" :key="t.id">
          <td><strong>{{ t.name }}</strong></td>
          <td class="num">{{ formatMoney(t.pricePerNight) }}</td>
          <td class="num">{{ t.capacity }} khách</td>
          <td class="num">{{ t.roomCount }}</td>
          <td class="muted">{{ t.description }}</td>
          <td class="actions">
            <button class="btn btn-sm" @click="edit(t)">Sửa</button>
            <button class="btn btn-sm btn-danger" :disabled="t.roomCount > 0" :title="t.roomCount > 0 ? 'Còn phòng thuộc hạng này' : ''" @click="remove(t)">Xóa</button>
          </td>
        </tr>
      </tbody>
    </table>
    <div v-else class="empty">Chưa có hạng phòng.</div>
  </section>
</template>

<style scoped>
.actions { display: flex; gap: 6px; justify-content: flex-end; }
</style>
