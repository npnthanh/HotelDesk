<script setup>
import { computed, onMounted, reactive, ref } from 'vue'
import api from '../api'
import { formatMoney, roomStatus } from '../format'
import { useAuthStore } from '../stores/auth'
import UiSelect from '../components/UiSelect.vue'
import UiModal from '../components/UiModal.vue'

const auth = useAuthStore()

const rooms = ref([])
const filter = ref('')
const error = ref('')
const busyId = ref(null)

const floors = computed(() => {
  const groups = {}
  for (const room of rooms.value.filter((r) => !filter.value || r.status === filter.value)) {
    (groups[room.floor] ??= []).push(room)
  }
  return Object.entries(groups).sort(([a], [b]) => a - b)
})

const counts = computed(() =>
  Object.fromEntries(Object.keys(roomStatus).map((s) => [s, rooms.value.filter((r) => r.status === s).length])))

async function load() {
  try {
    rooms.value = (await api.get('/rooms', { params: { pageSize: 100 } })).items
  } catch (e) {
    error.value = e.message
  }
}

// ---------- Quản lý phòng (chỉ quản trị viên) ----------
const roomTypes = ref([])
const typeOptions = computed(() => roomTypes.value.map((t) => ({ value: t.id, label: `${t.name} · ${formatMoney(t.pricePerNight)}` })))
const editing = ref(false)
const saving = ref(false)
const message = ref('')
const formError = ref('')
const emptyForm = () => ({ id: null, number: '', floor: 1, roomTypeId: roomTypes.value[0]?.id ?? null, note: '' })
const form = reactive({ id: null, number: '', floor: 1, roomTypeId: null, note: '' })

function openForm(room) {
  Object.assign(form, room ? { id: room.id, number: room.number, floor: room.floor, roomTypeId: room.roomTypeId, note: room.note ?? '' } : emptyForm())
  editing.value = true
  formError.value = ''
  message.value = ''
}

async function saveRoom() {
  formError.value = ''
  message.value = ''
  saving.value = true
  try {
    const body = { number: form.number, floor: form.floor, roomTypeId: form.roomTypeId, note: form.note || null }
    if (form.id) await api.put(`/rooms/${form.id}`, body)
    else await api.post('/rooms', body)
    message.value = form.id ? `Đã cập nhật phòng ${form.number}.` : `Đã thêm phòng ${form.number}.`
    editing.value = false
    await load()
  } catch (e) {
    formError.value = e.message
  } finally {
    saving.value = false
  }
}

async function deleteRoom() {
  if (!confirm(`Xóa phòng ${form.number}? Phòng đã có lịch sử đặt phòng thì không xóa được, hãy chuyển sang bảo trì.`)) return
  formError.value = ''
  message.value = ''
  try {
    await api.delete(`/rooms/${form.id}`)
    message.value = `Đã xóa phòng ${form.number}.`
    editing.value = false
    await load()
  } catch (e) {
    formError.value = e.message
  }
}

async function changeStatus(room, action) {
  error.value = ''
  busyId.value = room.id
  try {
    const updated = await api.post(`/rooms/${room.id}/status`, { action })
    Object.assign(room, updated)
  } catch (e) {
    error.value = e.message
  } finally {
    busyId.value = null
  }
}

onMounted(async () => {
  await load()
  if (auth.isAdmin) roomTypes.value = await api.get('/room-types')
})
</script>

<template>
  <div class="row" style="margin-bottom: 16px">
    <h1 style="margin: 0">Sơ đồ phòng</h1>
    <div class="spacer" />
    <button v-if="auth.isAdmin" class="btn btn-primary" @click="openForm(null)">+ Thêm phòng</button>
  </div>
  <div v-if="error" class="alert alert-error">{{ error }}</div>
  <div v-if="message" class="alert alert-success">{{ message }}</div>

  <UiModal v-model="editing" :title="form.id ? `Sửa phòng ${form.number}` : 'Thêm phòng'">
    <form id="room-form" class="form-grid" @submit.prevent="saveRoom">
      <div v-if="formError" class="alert alert-error span-2" role="alert">{{ formError }}</div>
      <label class="field">Số phòng<input v-model="form.number" required maxlength="10" placeholder="101" /></label>
      <label class="field">Tầng<input v-model.number="form.floor" type="number" min="0" max="200" required /></label>
      <label class="field span-2">Hạng phòng<UiSelect v-model="form.roomTypeId" :options="typeOptions" placeholder="Chọn hạng phòng" /></label>
      <label class="field span-2">Ghi chú<textarea v-model="form.note" rows="2" maxlength="500"></textarea></label>
      <p v-if="!roomTypes.length" class="form-hint span-2">Chưa có hạng phòng. Hãy tạo ở mục <RouterLink to="/admin/room-types">Hạng phòng &amp; giá</RouterLink> trước.</p>
    </form>
    <template #footer>
      <button v-if="form.id" type="button" class="btn btn-danger" @click="deleteRoom">Xóa phòng</button>
      <span class="spacer" />
      <button type="button" class="btn" @click="editing = false">Hủy</button>
      <button type="submit" form="room-form" class="btn btn-primary" :disabled="saving || !form.roomTypeId">{{ saving ? 'Đang lưu...' : form.id ? 'Lưu thay đổi' : 'Thêm phòng' }}</button>
    </template>
  </UiModal>

  <div class="row" style="margin-bottom: 16px">
    <button class="btn btn-sm" :class="{ 'btn-primary': !filter }" @click="filter = ''">Tất cả ({{ rooms.length }})</button>
    <button v-for="(s, key) in roomStatus" :key="key" class="btn btn-sm" :class="{ 'btn-primary': filter === key }" @click="filter = key">
      {{ s.label }} ({{ counts[key] }})
    </button>
  </div>

  <section v-for="[floor, list] in floors" :key="floor" class="card">
    <h2>Tầng {{ floor }}</h2>
    <div class="room-grid">
      <div v-for="room in list" :key="room.id" class="room" :class="roomStatus[room.status].css">
        <div class="room-head">
          <strong class="room-no">{{ room.number }}</strong>
          <span class="badge" :class="roomStatus[room.status].css">{{ roomStatus[room.status].label }}</span>
        </div>
        <div class="muted">{{ room.roomTypeName }} · {{ room.capacity }} khách</div>
        <div class="muted">{{ formatMoney(room.pricePerNight) }}/đêm</div>
        <div class="room-actions">
          <button v-if="room.status === 'Cleaning'" class="btn btn-sm" :disabled="busyId === room.id" @click="changeStatus(room, 'MarkCleaned')">Dọn xong</button>
          <button v-if="room.status === 'Available'" class="btn btn-sm" :disabled="busyId === room.id" @click="changeStatus(room, 'StartMaintenance')">Bảo trì</button>
          <button v-if="room.status === 'Maintenance'" class="btn btn-sm" :disabled="busyId === room.id" @click="changeStatus(room, 'FinishMaintenance')">Hết bảo trì</button>
          <RouterLink v-if="room.status === 'Occupied'" class="btn btn-sm" :to="{ path: '/admin/bookings', query: { keyword: room.number, status: 'CheckedIn' } }">Xem đơn</RouterLink>
          <button v-if="auth.isAdmin" class="btn btn-sm btn-ghost" @click="openForm(room)">Sửa</button>
        </div>
      </div>
    </div>
  </section>
</template>

<style scoped>
/* auto-fit: các ô phòng của một tầng giãn ra lấp hết hàng, không chừa cột trống bên phải. */
.room-grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(190px, 1fr)); gap: 12px; }
.room {
  position: relative; overflow: hidden; display: flex; flex-direction: column; gap: 3px;
  padding: 14px 14px 12px; border: 1px solid var(--border); border-radius: var(--radius); background: var(--surface);
  transition: box-shadow .15s ease, border-color .15s ease;
}
.room::before { content: ""; position: absolute; inset: 0 0 auto; height: 3px; }
.room:hover { border-color: var(--border-strong); box-shadow: var(--shadow); }
.room.available::before { background: var(--green); }
.room.occupied { background: #f7fafd; }
.room.occupied::before { background: var(--blue); }
.room.cleaning { background: #fffaf1; }
.room.cleaning::before { background: #d9962e; }
.room.maintenance { background: #fdf7f5; }
.room.maintenance::before { background: var(--danger); }
.room-head { display: flex; justify-content: space-between; align-items: center; gap: 8px; margin-bottom: 4px; }
.room-no { font-family: var(--serif); font-size: 26px; font-weight: 500; line-height: 1; color: var(--espresso); }
.room-actions { margin-top: 10px; padding-top: 10px; border-top: 1px dashed var(--border); min-height: 30px; display: flex; flex-wrap: wrap; gap: 6px; }
@media (prefers-reduced-motion: reduce) { .room { transition: none; } }
</style>
