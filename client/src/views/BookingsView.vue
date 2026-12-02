<script setup>
import { computed, onMounted, reactive, ref } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import api from '../api'
import { addDays, bookingStatus, formatDate, formatMoney, isoDate, nightsBetween } from '../format'
import UiDatePicker from '../components/UiDatePicker.vue'
import UiSelect from '../components/UiSelect.vue'

const route = useRoute()
const router = useRouter()

// ---------- Danh sách ----------
const result = ref({ items: [], page: 1, totalPages: 0, totalCount: 0 })
const query = reactive({ keyword: route.query.keyword ?? '', status: route.query.status ?? '', page: 1, pageSize: 15 })
const statusOptions = [{ value: '', label: 'Tất cả trạng thái' }, ...Object.entries(bookingStatus).map(([value, s]) => ({ value, label: s.label }))]
const error = ref('')

async function load() {
  try {
    const params = { ...query, status: query.status || undefined }
    result.value = await api.get('/bookings', { params })
  } catch (e) {
    error.value = e.message
  }
}

function search() {
  query.page = 1
  load()
}

function goto(page) {
  query.page = page
  load()
}

// ---------- Đặt phòng mới ----------
const showForm = ref(false)
const form = reactive({ checkInDate: isoDate(), checkOutDate: isoDate(1), guests: 1, deposit: 0, note: '' })
const customerKeyword = ref('')
const customers = ref([])
const customer = ref(null)
const newCustomer = reactive({ fullName: '', phone: '' })
const rooms = ref(null)
const roomId = ref(null)
const formError = ref('')
const saving = ref(false)

const nights = computed(() => nightsBetween(form.checkInDate, form.checkOutDate))
const selectedRoom = computed(() => rooms.value?.find((r) => r.id === roomId.value))

async function findCustomers() {
  formError.value = ''
  customers.value = (await api.get('/customers', { params: { keyword: customerKeyword.value, pageSize: 5 } })).items
}

async function createCustomer() {
  formError.value = ''
  try {
    customer.value = await api.post('/customers', { ...newCustomer })
    Object.assign(newCustomer, { fullName: '', phone: '' })
  } catch (e) {
    formError.value = e.message
  }
}

async function findRooms() {
  formError.value = ''
  roomId.value = null
  try {
    rooms.value = await api.get('/rooms/available', {
      params: { checkIn: form.checkInDate, checkOut: form.checkOutDate, guests: form.guests }
    })
  } catch (e) {
    formError.value = e.message
    rooms.value = null
  }
}

async function createBooking() {
  formError.value = ''
  saving.value = true
  try {
    const created = await api.post('/bookings', {
      customerId: customer.value.id,
      roomId: roomId.value,
      checkInDate: form.checkInDate,
      checkOutDate: form.checkOutDate,
      guests: form.guests,
      deposit: form.deposit || 0,
      note: form.note || null
    })
    router.push(`/admin/bookings/${created.booking.id}`)
  } catch (e) {
    // 409 = phòng vừa bị người khác đặt: tải lại danh sách phòng trống.
    formError.value = e.message
    await findRooms()
  } finally {
    saving.value = false
  }
}

onMounted(load)
</script>

<template>
  <div class="row" style="margin-bottom: 16px">
    <h1 style="margin: 0">Đặt phòng</h1>
    <div class="spacer" />
    <button class="btn btn-primary" @click="showForm = !showForm">{{ showForm ? 'Đóng' : '+ Đặt phòng mới' }}</button>
  </div>
  <div v-if="error" class="alert alert-error">{{ error }}</div>

  <section v-if="showForm" class="card">
    <h2>Đặt phòng mới</h2>
    <div v-if="formError" class="alert alert-error">{{ formError }}</div>

    <h3 class="muted">1. Khách hàng</h3>
    <div v-if="customer" class="row" style="margin-bottom: 12px">
      <span><strong>{{ customer.fullName }}</strong> · {{ customer.phone }}</span>
      <button class="btn btn-sm" @click="customer = null">Đổi khách</button>
    </div>
    <template v-else>
      <form class="row" @submit.prevent="findCustomers">
        <input v-model="customerKeyword" placeholder="Tên hoặc số điện thoại" style="flex: 1" />
        <button class="btn">Tìm khách</button>
      </form>
      <table v-if="customers.length" style="margin-top: 8px">
        <tr v-for="c in customers" :key="c.id" class="clickable" @click="customer = c">
          <td>{{ c.fullName }}</td><td>{{ c.phone }}</td><td class="num"><button class="btn btn-sm">Chọn</button></td>
        </tr>
      </table>
      <form class="row" style="margin-top: 8px" @submit.prevent="createCustomer">
        <span class="muted">Khách mới:</span>
        <input v-model="newCustomer.fullName" placeholder="Họ tên" required />
        <input v-model="newCustomer.phone" placeholder="Số điện thoại" required />
        <button class="btn">Thêm khách</button>
      </form>
    </template>

    <h3 class="muted">2. Thời gian lưu trú</h3>
    <form class="row" @submit.prevent="findRooms">
      <label class="field">Nhận phòng<UiDatePicker v-model="form.checkInDate" :min="isoDate()" :range-start="form.checkInDate" :range-end="form.checkOutDate" /></label>
      <label class="field">Trả phòng<UiDatePicker v-model="form.checkOutDate" :min="addDays(form.checkInDate, 1)" :range-start="form.checkInDate" :range-end="form.checkOutDate" /></label>
      <label class="field">Số khách<input v-model.number="form.guests" type="number" min="1" max="20" style="width: 90px" /></label>
      <span class="muted" style="padding-bottom: 10px">{{ nights > 0 ? `${nights} đêm` : 'Ngày không hợp lệ' }}</span>
      <button class="btn" :disabled="nights <= 0">Tìm phòng trống</button>
    </form>

    <template v-if="rooms">
      <h3 class="muted">3. Chọn phòng ({{ rooms.length }} phòng trống)</h3>
      <div class="room-pick">
        <button v-for="r in rooms" :key="r.id" type="button" class="btn" :class="{ 'btn-primary': r.id === roomId }" @click="roomId = r.id">
          {{ r.number }} · {{ r.roomTypeName }} · {{ formatMoney(r.pricePerNight) }}
        </button>
      </div>
    </template>

    <form v-if="selectedRoom && customer" class="row" style="margin-top: 16px" @submit.prevent="createBooking">
      <label class="field">Tiền cọc (VND)<input v-model.number="form.deposit" type="number" min="0" step="10000" /></label>
      <label class="field" style="flex: 1">Ghi chú<input v-model="form.note" maxlength="500" /></label>
      <span style="padding-bottom: 10px">Tạm tính: <strong>{{ formatMoney(nights * selectedRoom.pricePerNight) }}</strong></span>
      <button class="btn btn-primary" :disabled="saving">Xác nhận đặt phòng</button>
    </form>
  </section>

  <section class="card">
    <form class="row" style="margin-bottom: 12px" @submit.prevent="search">
      <input v-model="query.keyword" placeholder="Mã đơn, tên khách, SĐT, số phòng" style="flex: 1" />
      <UiSelect v-model="query.status" :options="statusOptions" aria-label="Trạng thái" style="min-width: 180px" @change="search" />
      <button class="btn">Tìm</button>
    </form>

    <table v-if="result.items.length">
      <thead><tr><th>Mã đơn</th><th>Khách</th><th>Phòng</th><th>Nhận</th><th>Trả</th><th class="num">Cọc</th><th>Trạng thái</th></tr></thead>
      <tbody>
        <tr v-for="b in result.items" :key="b.id" class="clickable" @click="$router.push(`/admin/bookings/${b.id}`)">
          <td>{{ b.code }}<div v-if="b.source === 'Online'"><span class="badge online">Online</span></div></td>
          <td>{{ b.customerName }}<div class="muted">{{ b.customerPhone }}</div></td>
          <td>{{ b.roomNumber }}<div class="muted">{{ b.roomTypeName }}</div></td>
          <td>{{ formatDate(b.checkInDate) }}</td>
          <td>{{ formatDate(b.checkOutDate) }}</td>
          <td class="num">{{ formatMoney(b.deposit) }}</td>
          <td><span class="badge" :class="bookingStatus[b.status].css">{{ bookingStatus[b.status].label }}</span></td>
        </tr>
      </tbody>
    </table>
    <div v-else class="empty">Không có đơn đặt phòng phù hợp.</div>
    <div v-if="result.totalPages > 1" class="pager">
      <span class="muted">{{ result.totalCount }} đơn · trang {{ result.page }}/{{ result.totalPages }}</span>
      <button class="btn btn-sm" :disabled="result.page <= 1" @click="goto(result.page - 1)">Trước</button>
      <button class="btn btn-sm" :disabled="result.page >= result.totalPages" @click="goto(result.page + 1)">Sau</button>
    </div>
  </section>
</template>

<style scoped>
h3 { font-size: 13px; font-weight: 600; margin: 16px 0 8px; text-transform: uppercase; }
.room-pick { display: flex; flex-wrap: wrap; gap: 8px; }
</style>
