<script setup>
import { onMounted, reactive, ref } from 'vue'
import api from '../api'

const result = ref({ items: [], page: 1, totalPages: 0, totalCount: 0 })
const query = reactive({ keyword: '', page: 1, pageSize: 15 })
const error = ref('')
const message = ref('')

const emptyForm = () => ({ id: null, fullName: '', phone: '', email: '', identityNumber: '' })
const form = reactive(emptyForm())
const saving = ref(false)

async function load() {
  try {
    result.value = await api.get('/customers', { params: query })
  } catch (e) {
    error.value = e.message
  }
}

function search() {
  query.page = 1
  load()
}

function edit(c) {
  Object.assign(form, { ...c, email: c.email ?? '', identityNumber: c.identityNumber ?? '' })
  message.value = ''
}

async function save() {
  error.value = ''
  message.value = ''
  saving.value = true
  try {
    const body = { fullName: form.fullName, phone: form.phone, email: form.email || null, identityNumber: form.identityNumber || null }
    if (form.id) await api.put(`/customers/${form.id}`, body)
    else await api.post('/customers', body)
    message.value = form.id ? 'Đã cập nhật khách hàng.' : 'Đã thêm khách hàng.'
    Object.assign(form, emptyForm())
    await load()
  } catch (e) {
    error.value = e.message
  } finally {
    saving.value = false
  }
}

function goto(page) {
  query.page = page
  load()
}

onMounted(load)
</script>

<template>
  <h1>Khách hàng</h1>
  <div v-if="error" class="alert alert-error">{{ error }}</div>
  <div v-if="message" class="alert alert-success">{{ message }}</div>

  <form class="card" @submit.prevent="save">
    <h2>{{ form.id ? 'Sửa khách hàng' : 'Thêm khách hàng' }}</h2>
    <div class="row">
      <label class="field" style="flex: 2">Họ tên<input v-model="form.fullName" required maxlength="100" /></label>
      <label class="field" style="flex: 1">Số điện thoại<input v-model="form.phone" required placeholder="0912345678" /></label>
      <label class="field" style="flex: 2">Email<input v-model="form.email" type="email" /></label>
      <label class="field" style="flex: 1">CCCD/Hộ chiếu<input v-model="form.identityNumber" maxlength="20" /></label>
      <button class="btn btn-primary" :disabled="saving">{{ form.id ? 'Lưu' : 'Thêm' }}</button>
      <button v-if="form.id" type="button" class="btn" @click="Object.assign(form, emptyForm())">Hủy</button>
    </div>
  </form>

  <section class="card">
    <form class="row" style="margin-bottom: 12px" @submit.prevent="search">
      <input v-model="query.keyword" placeholder="Tìm theo tên, số điện thoại, CCCD" style="flex: 1" />
      <button class="btn">Tìm</button>
    </form>
    <table v-if="result.items.length">
      <thead><tr><th>Họ tên</th><th>Điện thoại</th><th>Email</th><th>CCCD</th><th class="num">Số lần đặt</th><th></th></tr></thead>
      <tbody>
        <tr v-for="c in result.items" :key="c.id">
          <td>{{ c.fullName }}</td><td>{{ c.phone }}</td><td>{{ c.email }}</td><td>{{ c.identityNumber }}</td>
          <td class="num">{{ c.bookingCount }}</td>
          <td><button class="btn btn-sm" @click="edit(c)">Sửa</button></td>
        </tr>
      </tbody>
    </table>
    <div v-else class="empty">Không có khách hàng phù hợp.</div>
    <div v-if="result.totalPages > 1" class="pager">
      <span class="muted">{{ result.totalCount }} khách · trang {{ result.page }}/{{ result.totalPages }}</span>
      <button class="btn btn-sm" :disabled="result.page <= 1" @click="goto(result.page - 1)">Trước</button>
      <button class="btn btn-sm" :disabled="result.page >= result.totalPages" @click="goto(result.page + 1)">Sau</button>
    </div>
  </section>
</template>
