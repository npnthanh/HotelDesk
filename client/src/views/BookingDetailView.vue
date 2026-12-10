<script setup>
import { computed, onMounted, reactive, ref } from 'vue'
import api from '../api'
import { bookingStatus, formatDate, formatDateTime, formatMoney, isoDate, nightsBetween, paymentMethods } from '../format'
import UiSelect from '../components/UiSelect.vue'
import { hotel } from '../site/hotel'
import { useAuthStore } from '../stores/auth'

const auth = useAuthStore()
const printInvoice = () => window.print()

const props = defineProps({ id: { type: String, required: true } })

const detail = ref(null)
const services = ref([])
const error = ref('')
const busy = ref(false)
const serviceForm = reactive({ serviceItemId: null, quantity: 1 })
const checkoutForm = reactive({ discount: 0, paymentMethod: 'Cash' })
const serviceOptions = computed(() => services.value.map((s) => ({ value: s.id, label: `${s.name} – ${formatMoney(s.price)}` })))
const paymentOptions = Object.entries(paymentMethods).map(([value, label]) => ({ value, label }))

const b = computed(() => detail.value?.booking)

/** Tạm tính khi khách đang ở: số đêm đến hôm nay (tối thiểu 1) × giá + dịch vụ. Giống công thức của backend. */
const estimate = computed(() => {
  if (!detail.value) return null
  const nights = Math.max(1, nightsBetween(b.value.checkInDate, isoDate()))
  const room = nights * detail.value.pricePerNight
  const svc = detail.value.services.reduce((sum, s) => sum + s.amount, 0)
  const total = room + svc - (checkoutForm.discount || 0)
  return { nights, room, svc, total, due: total - b.value.deposit }
})

async function load() {
  try {
    detail.value = await api.get(`/bookings/${props.id}`)
  } catch (e) {
    error.value = e.message
  }
}

async function run(action) {
  error.value = ''
  busy.value = true
  try {
    detail.value = await action()
  } catch (e) {
    error.value = e.message
  } finally {
    busy.value = false
  }
}

const checkIn = () => run(() => api.post(`/bookings/${props.id}/check-in`))
const cancel = () => confirm('Hủy đơn đặt phòng này?') && run(() => api.post(`/bookings/${props.id}/cancel`))
const addService = () => run(async () => {
  const res = await api.post(`/bookings/${props.id}/services`, { ...serviceForm })
  serviceForm.quantity = 1
  return res
})
const checkOut = () => run(() => api.post(`/bookings/${props.id}/check-out`, { ...checkoutForm, discount: checkoutForm.discount || 0 }))

onMounted(async () => {
  await load()
  services.value = await api.get('/service-items')
  serviceForm.serviceItemId = services.value[0]?.id ?? null
})
</script>

<template>
  <div class="no-print">
  <RouterLink to="/admin/bookings" class="back-link">
    <svg viewBox="0 0 24 24" aria-hidden="true"><path d="M15 6l-6 6 6 6" /></svg>
    Danh sách đặt phòng
  </RouterLink>
  <div v-if="error" class="alert alert-error" style="margin-top: 12px">{{ error }}</div>

  <template v-if="detail">
    <div class="row" style="margin: 12px 0 16px">
      <h1 style="margin: 0">Đơn {{ b.code }}</h1>
      <span class="badge" :class="bookingStatus[b.status].css">{{ bookingStatus[b.status].label }}</span>
      <div class="spacer" />
      <button v-if="b.status === 'Reserved'" class="btn btn-danger" :disabled="busy" @click="cancel">Hủy đơn</button>
      <button v-if="b.status === 'Reserved'" class="btn btn-primary" :disabled="busy || b.checkInDate > isoDate()" @click="checkIn">Nhận phòng</button>
    </div>

    <div class="grid" style="grid-template-columns: repeat(auto-fit, minmax(360px, 1fr))">
      <section class="card">
        <h2>Thông tin lưu trú</h2>
        <dl class="kv">
          <dt>Nguồn</dt><dd>{{ b.source === 'Online' ? 'Khách tự đặt trên trang web' : 'Lễ tân' }}</dd>
          <dt>Khách hàng</dt><dd>{{ b.customerName }} · {{ b.customerPhone }}</dd>
          <dt>Phòng</dt><dd>{{ b.roomNumber }} ({{ b.roomTypeName }}) · {{ formatMoney(detail.pricePerNight) }}/đêm</dd>
          <dt>Ngày lưu trú</dt><dd>{{ formatDate(b.checkInDate) }} → {{ formatDate(b.checkOutDate) }} ({{ nightsBetween(b.checkInDate, b.checkOutDate) }} đêm)</dd>
          <dt>Số khách</dt><dd>{{ b.guests }}</dd>
          <dt>Tiền cọc</dt><dd>{{ formatMoney(b.deposit) }}</dd>
          <dt v-if="detail.actualCheckInAt">Nhận phòng lúc</dt><dd v-if="detail.actualCheckInAt">{{ formatDateTime(detail.actualCheckInAt) }}</dd>
          <dt v-if="detail.actualCheckOutAt">Trả phòng lúc</dt><dd v-if="detail.actualCheckOutAt">{{ formatDateTime(detail.actualCheckOutAt) }}</dd>
          <dt v-if="detail.note">Ghi chú</dt><dd v-if="detail.note">{{ detail.note }}</dd>
        </dl>
      </section>

      <section class="card">
        <h2>Dịch vụ đã dùng</h2>
        <table v-if="detail.services.length">
          <thead><tr><th>Dịch vụ</th><th class="num">SL</th><th class="num">Đơn giá</th><th class="num">Thành tiền</th></tr></thead>
          <tbody>
            <tr v-for="s in detail.services" :key="s.id">
              <td>{{ s.serviceName }}<div class="muted">{{ formatDateTime(s.usedAt) }}</div></td>
              <td class="num">{{ s.quantity }}</td><td class="num">{{ formatMoney(s.unitPrice) }}</td><td class="num">{{ formatMoney(s.amount) }}</td>
            </tr>
          </tbody>
        </table>
        <div v-else class="empty">Chưa dùng dịch vụ.</div>

        <form v-if="b.status === 'CheckedIn'" class="row" style="margin-top: 12px" @submit.prevent="addService">
          <UiSelect v-model="serviceForm.serviceItemId" :options="serviceOptions" placeholder="Chọn dịch vụ" aria-label="Dịch vụ" style="flex: 1" />
          <input v-model.number="serviceForm.quantity" type="number" min="1" max="1000" style="width: 80px" />
          <button class="btn" :disabled="busy || !serviceForm.serviceItemId">Thêm</button>
        </form>
      </section>
    </div>

    <section v-if="b.status === 'CheckedIn'" class="card">
      <h2>Trả phòng</h2>
      <table>
        <tr><td>Tiền phòng ({{ estimate.nights }} đêm × {{ formatMoney(detail.pricePerNight) }})</td><td class="num">{{ formatMoney(estimate.room) }}</td></tr>
        <tr><td>Dịch vụ</td><td class="num">{{ formatMoney(estimate.svc) }}</td></tr>
        <tr><td>Giảm giá</td><td class="num"><input v-model.number="checkoutForm.discount" type="number" min="0" step="10000" style="width: 140px; text-align: right" /></td></tr>
        <tr><td>Tổng cộng</td><td class="num">{{ formatMoney(estimate.total) }}</td></tr>
        <tr><td>Đã cọc</td><td class="num">− {{ formatMoney(b.deposit) }}</td></tr>
        <tr class="total-row"><td>Khách cần thanh toán</td><td class="num">{{ formatMoney(estimate.due) }}</td></tr>
      </table>
      <div class="row" style="margin-top: 12px; justify-content: flex-end">
        <UiSelect v-model="checkoutForm.paymentMethod" :options="paymentOptions" aria-label="Hình thức thanh toán" style="min-width: 160px" />
        <button class="btn btn-primary" :disabled="busy" @click="checkOut">Trả phòng &amp; xuất hóa đơn</button>
      </div>
    </section>

    <section v-if="detail.invoice" class="card">
      <div class="row" style="margin-bottom: 12px">
        <h2 style="margin: 0">Hóa đơn {{ detail.invoice.code }}</h2>
        <div class="spacer" />
        <button class="btn btn-primary" @click="printInvoice">In phiếu thanh toán</button>
      </div>
      <table>
        <tr><td>Tiền phòng ({{ detail.invoice.nights }} đêm × {{ formatMoney(detail.invoice.pricePerNight) }})</td><td class="num">{{ formatMoney(detail.invoice.roomCharge) }}</td></tr>
        <tr><td>Dịch vụ</td><td class="num">{{ formatMoney(detail.invoice.serviceCharge) }}</td></tr>
        <tr><td>Giảm giá</td><td class="num">− {{ formatMoney(detail.invoice.discount) }}</td></tr>
        <tr><td>Tổng cộng</td><td class="num">{{ formatMoney(detail.invoice.total) }}</td></tr>
        <tr><td>Đã cọc</td><td class="num">− {{ formatMoney(detail.invoice.deposit) }}</td></tr>
        <tr class="total-row"><td>Đã thanh toán ({{ paymentMethods[detail.invoice.paymentMethod] }})</td><td class="num">{{ formatMoney(detail.invoice.amountDue) }}</td></tr>
      </table>
      <p class="muted">Xuất lúc {{ formatDateTime(detail.invoice.issuedAt) }}</p>
    </section>
  </template>
  </div>

  <!-- Phiếu in: chỉ hiện khi in (styles.css @media print). Không phải hóa đơn GTGT/hóa đơn điện tử. -->
  <article v-if="detail?.invoice" class="print-only receipt">
    <header class="receipt-head">
      <div>
        <strong class="receipt-hotel">{{ hotel.name }}</strong>
        <div v-if="hotel.address">{{ hotel.address }}</div>
        <div v-if="hotel.phone || hotel.email">{{ [hotel.phone, hotel.email].filter(Boolean).join(' · ') }}</div>
      </div>
      <div class="receipt-no">Số: {{ detail.invoice.code }}<br>Đơn: {{ b.code }}</div>
    </header>
    <h1 class="receipt-title">PHIẾU THANH TOÁN</h1>
    <dl class="kv">
      <dt>Khách hàng</dt><dd>{{ b.customerName }} · {{ b.customerPhone }}</dd>
      <dt>Phòng</dt><dd>{{ b.roomNumber }} ({{ b.roomTypeName }})</dd>
      <dt>Nhận phòng</dt><dd>{{ formatDateTime(detail.actualCheckInAt) }}</dd>
      <dt>Trả phòng</dt><dd>{{ formatDateTime(detail.actualCheckOutAt) }}</dd>
    </dl>
    <table>
      <thead><tr><th>Nội dung</th><th class="num">SL</th><th class="num">Đơn giá</th><th class="num">Thành tiền</th></tr></thead>
      <tbody>
        <tr><td>Tiền phòng</td><td class="num">{{ detail.invoice.nights }} đêm</td><td class="num">{{ formatMoney(detail.invoice.pricePerNight) }}</td><td class="num">{{ formatMoney(detail.invoice.roomCharge) }}</td></tr>
        <tr v-for="s in detail.services" :key="s.id"><td>{{ s.serviceName }}</td><td class="num">{{ s.quantity }}</td><td class="num">{{ formatMoney(s.unitPrice) }}</td><td class="num">{{ formatMoney(s.amount) }}</td></tr>
      </tbody>
      <tfoot>
        <tr v-if="detail.invoice.discount"><td colspan="3">Giảm giá</td><td class="num">− {{ formatMoney(detail.invoice.discount) }}</td></tr>
        <tr><td colspan="3"><strong>Tổng cộng</strong></td><td class="num"><strong>{{ formatMoney(detail.invoice.total) }}</strong></td></tr>
        <tr v-if="detail.invoice.deposit"><td colspan="3">Đã đặt cọc</td><td class="num">− {{ formatMoney(detail.invoice.deposit) }}</td></tr>
        <tr class="total-row"><td colspan="3">Thanh toán khi trả phòng ({{ paymentMethods[detail.invoice.paymentMethod] }})</td><td class="num">{{ formatMoney(detail.invoice.amountDue) }}</td></tr>
      </tfoot>
    </table>
    <p class="receipt-meta">Xuất lúc {{ formatDateTime(detail.invoice.issuedAt) }} · In bởi: {{ auth.user?.fullName }}</p>
    <div class="receipt-sign">
      <div>Khách hàng<br><small>(Ký, ghi rõ họ tên)</small></div>
      <div>Thu ngân<br><small>(Ký, ghi rõ họ tên)</small></div>
    </div>
    <p class="receipt-thanks">Cảm ơn quý khách và hẹn gặp lại!</p>
  </article>
</template>

<style scoped>
.receipt { font-size: 13px; color: #000; }
.receipt-head { display: flex; justify-content: space-between; gap: 24px; padding-bottom: 10px; border-bottom: 1px solid #000; }
.receipt-hotel { font-size: 17px; }
.receipt-no { text-align: right; }
.receipt-title { text-align: center; font-size: 20px; margin: 18px 0 12px; letter-spacing: .05em; }
.receipt .kv { margin-bottom: 14px; font-size: 13px; }
.receipt th, .receipt td { font-size: 13px; padding: 6px 4px; border-color: #999; color: #000; }
.receipt tfoot td { border-bottom: 0; }
.receipt-meta { margin: 12px 0 0; font-size: 12px; }
.receipt-sign { display: flex; justify-content: space-around; text-align: center; margin-top: 28px; min-height: 110px; font-weight: 600; }
.receipt-sign small { font-weight: 400; }
.receipt-thanks { text-align: center; font-style: italic; margin-top: 8px; }
</style>
