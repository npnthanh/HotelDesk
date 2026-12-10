<script setup>
import { computed, onMounted, ref } from 'vue'
import api from '../api'
import { formatDate, formatMoney, isoDate } from '../format'
import { useAuthStore } from '../stores/auth'

const auth = useAuthStore()

const stats = ref(null)
const arrivals = ref([])
const inHouse = ref([])
const error = ref('')

const today = isoDate()

const greeting = (() => {
  const h = new Date().getHours()
  return h < 11 ? 'Chào buổi sáng' : h < 14 ? 'Chào buổi trưa' : h < 18 ? 'Chào buổi chiều' : 'Chào buổi tối'
})()

// Thanh phân bổ trạng thái phòng: tỷ lệ từng trạng thái trên tổng số phòng.
const roomMix = computed(() => {
  const s = stats.value
  if (!s?.totalRooms) return []
  return [
    { key: 'available', label: 'Trống', count: s.availableRooms },
    { key: 'occupied', label: 'Có khách', count: s.occupiedRooms },
    { key: 'cleaning', label: 'Đang dọn', count: s.cleaningRooms },
    { key: 'maintenance', label: 'Bảo trì', count: s.maintenanceRooms }
  ].map((m) => ({ ...m, pct: (100 * m.count) / s.totalRooms }))
})

const cards = computed(() => stats.value && [
  { label: 'Công suất phòng', value: `${stats.value.occupancyRate}%`, hint: `${stats.value.occupiedRooms}/${stats.value.totalRooms - stats.value.maintenanceRooms} phòng có khách` },
  { label: 'Phòng trống', value: stats.value.availableRooms, hint: `${stats.value.cleaningRooms} đang dọn · ${stats.value.maintenanceRooms} bảo trì` },
  { label: 'Khách đến hôm nay', value: stats.value.arrivalsToday, hint: `${stats.value.inHouseBookings} đơn đang lưu trú` },
  { label: 'Cần trả phòng', value: stats.value.departuresToday, hint: 'Đến hạn hoặc quá hạn' },
  { label: 'Doanh thu hôm nay', value: formatMoney(stats.value.revenueToday), hint: `Tháng này: ${formatMoney(stats.value.revenueThisMonth)}` }
])

onMounted(async () => {
  try {
    const [dashboard, reserved, checkedIn] = await Promise.all([
      api.get('/reports/dashboard'),
      api.get('/bookings', { params: { status: 'Reserved', from: today, to: today, pageSize: 50 } }),
      api.get('/bookings', { params: { status: 'CheckedIn', pageSize: 50 } })
    ])
    stats.value = dashboard
    arrivals.value = reserved.items.filter((b) => b.checkInDate === today)
    inHouse.value = checkedIn.items
  } catch (e) {
    error.value = e.message
  }
})
</script>

<template>
  <div class="row" style="align-items: center; margin-bottom: 24px">
    <div>
      <h1 style="margin: 0">{{ greeting }}, {{ auth.user?.fullName }}</h1>
      <p class="muted" style="margin: 4px 0 0">Tình hình khách sạn hôm nay {{ formatDate(today) }}.</p>
    </div>
    <div class="spacer" />
    <RouterLink to="/admin/rooms" class="btn">Sơ đồ phòng</RouterLink>
    <RouterLink to="/admin/bookings" class="btn btn-primary">+ Đặt phòng mới</RouterLink>
  </div>
  <div v-if="error" class="alert alert-error">{{ error }}</div>

  <div v-if="cards" class="grid stats">
    <div v-for="(c, i) in cards" :key="c.label" class="card stat">
      <div class="muted">{{ c.label }}</div>
      <div class="value">{{ c.value }}</div>
      <div v-if="i === 0" class="meter" role="img" :aria-label="`Công suất ${stats.occupancyRate}%`"><span :style="{ width: `${Math.min(100, stats.occupancyRate)}%` }" /></div>
      <div class="muted">{{ c.hint }}</div>
    </div>
  </div>

  <section v-if="roomMix.length" class="card mix-card">
    <div class="row" style="align-items: center; margin-bottom: 12px">
      <h2 style="margin: 0">Trạng thái {{ stats.totalRooms }} phòng</h2>
      <div class="spacer" />
      <RouterLink to="/admin/rooms" class="muted">Xem sơ đồ →</RouterLink>
    </div>
    <div class="mix" role="img" :aria-label="roomMix.map((m) => `${m.label} ${m.count}`).join(', ')">
      <span v-for="m in roomMix.filter((m) => m.count)" :key="m.key" :class="`mix-${m.key}`" :style="{ width: `${m.pct}%` }" />
    </div>
    <ul class="legend">
      <li v-for="m in roomMix" :key="m.key"><span class="dot" :class="`mix-${m.key}`" />{{ m.label }} <strong>{{ m.count }}</strong></li>
    </ul>
  </section>

  <div class="grid" style="grid-template-columns: repeat(auto-fit, minmax(380px, 1fr))">
    <section class="card">
      <h2>Khách đến hôm nay <span class="count">{{ arrivals.length }}</span></h2>
      <table v-if="arrivals.length">
        <thead><tr><th>Mã đơn</th><th>Khách</th><th>Phòng</th><th>Trả phòng</th></tr></thead>
        <tbody>
          <tr v-for="b in arrivals" :key="b.id" class="clickable" @click="$router.push(`/admin/bookings/${b.id}`)">
            <td>{{ b.code }}<div v-if="b.source === 'Online'"><span class="badge online">Online</span></div></td>
            <td>{{ b.customerName }}<div class="muted">{{ b.customerPhone }}</div></td>
            <td><strong>{{ b.roomNumber }}</strong><div class="muted">{{ b.roomTypeName }}</div></td>
            <td>{{ formatDate(b.checkOutDate) }}</td>
          </tr>
        </tbody>
      </table>
      <div v-else class="empty">Không có khách đến hôm nay.</div>
    </section>

    <section class="card">
      <h2>Đang lưu trú <span class="count">{{ inHouse.length }}</span></h2>
      <table v-if="inHouse.length">
        <thead><tr><th>Phòng</th><th>Khách</th><th>Ngày trả dự kiến</th></tr></thead>
        <tbody>
          <tr v-for="b in inHouse" :key="b.id" class="clickable" @click="$router.push(`/admin/bookings/${b.id}`)">
            <td><strong>{{ b.roomNumber }}</strong><div class="muted">{{ b.roomTypeName }}</div></td>
            <td>{{ b.customerName }}<div class="muted">{{ b.customerPhone }}</div></td>
            <td>{{ formatDate(b.checkOutDate) }} <span v-if="b.checkOutDate <= today" class="badge cleaning">Đến hạn</span></td>
          </tr>
        </tbody>
      </table>
      <div v-else class="empty">Chưa có khách lưu trú.</div>
    </section>
  </div>
</template>

<style scoped>
.meter { height: 6px; margin: 4px 0 8px; border-radius: 999px; background: var(--gray-soft); overflow: hidden; }
.meter span { display: block; height: 100%; border-radius: inherit; background: var(--gold); }
.mix { display: flex; height: 12px; gap: 3px; border-radius: 999px; overflow: hidden; background: var(--gray-soft); }
.mix span { height: 100%; }
.legend { display: flex; flex-wrap: wrap; gap: 8px 24px; list-style: none; margin: 14px 0 0; padding: 0; font-size: 13px; color: var(--muted); }
.legend li { display: flex; align-items: center; gap: 8px; }
.legend strong { color: var(--text); }
.dot { width: 10px; height: 10px; border-radius: 3px; }
.mix-available { background: var(--green); }
.mix-occupied { background: var(--blue); }
.mix-cleaning { background: #d9962e; }
.mix-maintenance { background: var(--danger); }
.count { display: inline-block; min-width: 22px; margin-left: 6px; padding: 0 7px; border-radius: 999px; background: var(--gold-soft); color: var(--gold-text); font-size: 12px; line-height: 20px; text-align: center; }
</style>
