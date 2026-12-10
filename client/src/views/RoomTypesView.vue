<script setup>
import { onMounted, reactive, ref } from 'vue'
import api from '../api'
import { formatMoney } from '../format'
import UiModal from '../components/UiModal.vue'
import RoomTypeImages from '../components/RoomTypeImages.vue'

const types = ref([])
const error = ref('')
const message = ref('')
const saving = ref(false)
const open = ref(false)
const formError = ref('')

const emptyForm = () => ({ id: null, name: '', pricePerNight: null, capacity: 2, description: '', imageIds: [] })
const images = ref(null)
const imageUrl = (id) => `/api/public/room-type-images/${id}`
const form = reactive(emptyForm())

async function load() {
  try {
    types.value = await api.get('/room-types')
  } catch (e) {
    error.value = e.message
  }
}

function openForm(t = null) {
  Object.assign(form, t ? { ...t, description: t.description ?? '' } : emptyForm())
  formError.value = ''
  message.value = ''
  open.value = true
}

function reset() {
  Object.assign(form, emptyForm())
}

async function save() {
  formError.value = ''
  message.value = ''
  saving.value = true
  try {
    const body = { name: form.name, pricePerNight: form.pricePerNight, capacity: form.capacity, description: form.description || null }
    if (form.id) await api.put(`/room-types/${form.id}`, body)
    else {
      const created = await api.post('/room-types', body)
      // Ảnh chọn lúc thêm hạng mới được giữ tạm, giờ mới có Id để tải lên.
      if (!(await images.value.flush(created.id))) {
        Object.assign(form, created)
        formError.value = `Đã thêm hạng phòng nhưng còn ảnh chưa lưu được: ${images.value.state.error}`
        await load()
        return
      }
    }
    message.value = form.id ? `Đã cập nhật hạng phòng ${form.name}.` : `Đã thêm hạng phòng ${form.name}.`
    open.value = false
    reset()
    await load()
  } catch (e) {
    formError.value = e.message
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
  <div class="row">
    <h1>Hạng phòng &amp; giá</h1>
    <div class="spacer" />
    <button class="btn btn-primary" @click="openForm()">+ Thêm hạng phòng</button>
  </div>
  <div v-if="error" class="alert alert-error">{{ error }}</div>
  <div v-if="message" class="alert alert-success">{{ message }}</div>

  <section class="card">
    <table v-if="types.length">
      <thead><tr><th style="width: 84px">Ảnh</th><th>Hạng phòng</th><th class="num">Giá mỗi đêm</th><th class="num">Sức chứa</th><th class="num">Số phòng</th><th>Mô tả</th><th></th></tr></thead>
      <tbody>
        <tr v-for="t in types" :key="t.id">
          <td>
            <img v-if="t.imageIds.length" :src="imageUrl(t.imageIds[0])" :alt="`Ảnh bìa ${t.name}`" class="thumb" loading="lazy">
            <span v-else class="thumb thumb--empty" title="Chưa có ảnh">—</span>
          </td>
          <td><strong>{{ t.name }}</strong><div class="muted">{{ t.imageIds.length }} ảnh</div></td>
          <td class="num">{{ formatMoney(t.pricePerNight) }}</td>
          <td class="num">{{ t.capacity }} khách</td>
          <td class="num">{{ t.roomCount }}</td>
          <td class="muted">{{ t.description }}</td>
          <td class="actions">
            <button class="btn btn-sm" @click="openForm(t)">Sửa</button>
            <button class="btn btn-sm btn-danger" :disabled="t.roomCount > 0" :title="t.roomCount > 0 ? 'Còn phòng thuộc hạng này' : ''" @click="remove(t)">Xóa</button>
          </td>
        </tr>
      </tbody>
    </table>
    <div v-else class="empty">Chưa có hạng phòng.</div>
    <p class="muted" style="margin: 14px 0 0">Đổi giá chỉ áp dụng cho đơn đặt sau đó. Đơn đã đặt giữ nguyên giá lúc đặt.</p>
  </section>

  <UiModal v-model="open" :title="form.id ? `Sửa hạng phòng ${form.name}` : 'Thêm hạng phòng'" size="lg">
    <form id="room-type-form" class="form-grid" @submit.prevent="save">
      <div v-if="formError" class="alert alert-error span-2" role="alert">{{ formError }}</div>
      <label class="field span-2">Tên hạng<input v-model="form.name" required maxlength="100" placeholder="Deluxe" /></label>
      <label class="field">Giá mỗi đêm (đ)<input v-model.number="form.pricePerNight" type="number" min="0" step="10000" required /></label>
      <label class="field">Sức chứa (khách)<input v-model.number="form.capacity" type="number" min="1" max="20" required /></label>
      <label class="field span-2">Mô tả<textarea v-model="form.description" rows="3" maxlength="500" placeholder="Ban công, view thành phố"></textarea></label>
      <p class="form-hint span-2">Đổi giá chỉ áp dụng cho đơn đặt sau đó. Đơn đã đặt giữ nguyên giá lúc đặt.</p>
      <div class="span-2 images-block">
        <RoomTypeImages ref="images" :room-type-id="form.id" :initial-ids="form.imageIds" @change="(ids) => { form.imageIds = ids; load() }" />
      </div>
    </form>
    <template #footer>
      <button type="button" class="btn" @click="open = false">Hủy</button>
      <button type="submit" form="room-type-form" class="btn btn-primary" :disabled="saving">{{ saving ? 'Đang lưu...' : form.id ? 'Lưu thay đổi' : 'Thêm hạng phòng' }}</button>
    </template>
  </UiModal>
</template>

<style scoped>
.thumb { display: block; width: 64px; height: 44px; border-radius: 6px; object-fit: cover; border: 1px solid var(--border); }
.thumb--empty { display: grid; place-items: center; background: var(--surface-2); color: var(--faint); }
.images-block { padding-top: 14px; border-top: 1px solid var(--border); }
.actions { display: flex; gap: 6px; justify-content: flex-end; }
</style>
