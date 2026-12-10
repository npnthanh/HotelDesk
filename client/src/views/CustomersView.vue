<script setup>
import { onMounted, reactive, ref, watch } from 'vue'
import api from '../api'
import UiModal from '../components/UiModal.vue'
import IdCardSlot from '../components/IdCardSlot.vue'
import { ID_SIDES, useIdentityImages } from '../components/useIdentityImages'

const result = ref({ items: [], page: 1, totalPages: 0, totalCount: 0 })
const query = reactive({ keyword: '', page: 1, pageSize: 15 })
const error = ref('')
const message = ref('')

const emptyForm = () => ({ id: null, fullName: '', phone: '', email: '', identityNumber: '' })
const form = reactive(emptyForm())
const saving = ref(false)
const open = ref(false)
const formError = ref('')
const ids = useIdentityImages()
// Đóng hộp thoại thì bỏ ảnh xem trước (giải phóng bộ nhớ, không để ảnh CCCD nằm lại trên máy dùng chung).
watch(open, (isOpen) => { if (!isOpen) ids.clear() })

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

function openForm(c = null) {
  Object.assign(form, c ? { ...c, email: c.email ?? '', identityNumber: c.identityNumber ?? '' } : emptyForm())
  formError.value = ''
  message.value = ''
  open.value = true
  if (c) ids.load(`/customers/${c.id}/identity-images`)
  else ids.clear()
}

async function save() {
  formError.value = ''
  message.value = ''
  saving.value = true
  try {
    const body = { fullName: form.fullName, phone: form.phone, email: form.email || null, identityNumber: form.identityNumber || null }
    if (form.id) await api.put(`/customers/${form.id}`, body)
    else {
      const created = await api.post('/customers', body)
      // Ảnh CCCD chọn lúc tạo khách được giữ tạm, giờ mới có Id để tải lên.
      if (!(await ids.flush(`/customers/${created.id}/identity-images`))) {
        form.id = created.id
        formError.value = `Đã thêm khách hàng nhưng chưa lưu được ảnh CCCD: ${ids.state.error}`
        await load()
        return
      }
    }
    message.value = form.id ? 'Đã cập nhật khách hàng.' : 'Đã thêm khách hàng.'
    open.value = false
    Object.assign(form, emptyForm())
    await load()
  } catch (e) {
    formError.value = e.message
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
  <div class="row">
    <h1>Khách hàng</h1>
    <div class="spacer" />
    <button class="btn btn-primary" @click="openForm()">+ Thêm khách hàng</button>
  </div>
  <div v-if="error" class="alert alert-error">{{ error }}</div>
  <div v-if="message" class="alert alert-success">{{ message }}</div>

  <UiModal v-model="open" :title="form.id ? `Sửa khách hàng ${form.fullName}` : 'Thêm khách hàng'">
    <form id="customer-form" class="form-grid" @submit.prevent="save">
      <div v-if="formError" class="alert alert-error span-2" role="alert">{{ formError }}</div>
      <label class="field span-2">Họ tên<input v-model="form.fullName" required maxlength="100" /></label>
      <label class="field">Số điện thoại<input v-model="form.phone" required placeholder="0912345678" /></label>
      <label class="field">CCCD/Hộ chiếu<input v-model="form.identityNumber" maxlength="20" /></label>
      <label class="field span-2">Email<input v-model="form.email" type="email" /></label>
      <div class="span-2 id-section">
        <div class="id-head">
          <strong>Ảnh CCCD/hộ chiếu</strong>
          <span class="muted">{{ form.id ? 'Lưu ngay khi chọn ảnh.' : 'Tải lên sau khi thêm khách.' }}</span>
        </div>
        <div v-if="ids.state.error" class="alert alert-error" role="alert">{{ ids.state.error }}</div>
        <div class="id-grid">
          <IdCardSlot v-for="s in ID_SIDES" :key="s.key" :label="s.label" :src="ids.state.preview[s.key]" :busy="ids.state.busy[s.key]"
                      @pick="(file) => ids.pick(s.key, file)" @remove="ids.remove(s.key)" />
        </div>
        <p class="form-hint">Ảnh tự xóa sau 30 ngày kể từ lần trả phòng cuối của khách.</p>
      </div>
    </form>
    <template #footer>
      <button type="button" class="btn" @click="open = false">Hủy</button>
      <button type="submit" form="customer-form" class="btn btn-primary" :disabled="saving">{{ saving ? 'Đang lưu...' : form.id ? 'Lưu thay đổi' : 'Thêm khách hàng' }}</button>
    </template>
  </UiModal>

  <section class="card">
    <form class="row" style="margin-bottom: 12px" @submit.prevent="search">
      <input v-model="query.keyword" placeholder="Tìm theo tên, số điện thoại, CCCD" style="flex: 1" />
      <button class="btn">Tìm</button>
    </form>
    <table v-if="result.items.length">
      <thead><tr><th>Họ tên</th><th>Điện thoại</th><th>Email</th><th>CCCD</th><th class="num">Số lần đặt</th><th></th></tr></thead>
      <tbody>
        <tr v-for="c in result.items" :key="c.id">
          <td>{{ c.fullName }}</td><td>{{ c.phone }}</td><td>{{ c.email }}</td><td>{{ c.identityNumber }}<div v-if="c.hasIdFront || c.hasIdBack"><span class="badge checked-in">Ảnh {{ (c.hasIdFront ? 1 : 0) + (c.hasIdBack ? 1 : 0) }}/2</span></div></td>
          <td class="num">{{ c.bookingCount }}</td>
          <td><button class="btn btn-sm" @click="openForm(c)">Sửa</button></td>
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

<style scoped>
.id-section { display: flex; flex-direction: column; gap: 10px; padding-top: 14px; border-top: 1px solid var(--border); }
.id-head { display: flex; flex-wrap: wrap; align-items: baseline; justify-content: space-between; gap: 8px; }
.id-grid { display: grid; grid-template-columns: repeat(2, minmax(0, 1fr)); gap: 14px; }
@media (max-width: 640px) { .id-grid { grid-template-columns: 1fr; } }
</style>
