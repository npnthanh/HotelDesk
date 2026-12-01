<script setup>
import { computed, onMounted, ref } from 'vue'
import api from '../api'
import { formatDate, formatMoney, isoDate } from '../format'

const stats = ref(null)
const arrivals = ref([])
const inHouse = ref([])
const error = ref('')

const today = isoDate()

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
  <h1>Tổng quan</h1>
  <div v-if="error" class="alert alert-error">{{ error }}</div>

  <div v-if="cards" class="grid stats">
    <div v-for="c in cards" :key="c.label" class="card stat">
      <div class="muted">{{ c.label }}</div>
      <div class="value">{{ c.value }}</div>
      <div class="muted">{{ c.hint }}</div>
    </div>
  </div>

  <div class="grid" style="grid-template-columns: repeat(auto-fit, minmax(380px, 1fr))">
    <section class="card">
      <h2>Khách đến hôm nay</h2>
      <table v-if="arrivals.length">
        <thead><tr><th>Mã đơn</th><th>Khách</th><th>Phòng</th><th>Trả phòng</th></tr></thead>
        <tbody>
          <tr v-for="b in arrivals" :key="b.id" class="clickable" @click="$router.push(`/admin/bookings/${b.id}`)">
            <td>{{ b.code }}</td><td>{{ b.customerName }}</td><td>{{ b.roomNumber }}</td><td>{{ formatDate(b.checkOutDate) }}</td>
          </tr>
        </tbody>
      </table>
      <div v-else class="empty">Không có khách đến hôm nay.</div>
    </section>

    <section class="card">
      <h2>Đang lưu trú</h2>
      <table v-if="inHouse.length">
        <thead><tr><th>Phòng</th><th>Khách</th><th>Ngày trả dự kiến</th></tr></thead>
        <tbody>
          <tr v-for="b in inHouse" :key="b.id" class="clickable" @click="$router.push(`/admin/bookings/${b.id}`)">
            <td>{{ b.roomNumber }}</td><td>{{ b.customerName }}</td>
            <td>{{ formatDate(b.checkOutDate) }} <span v-if="b.checkOutDate <= today" class="badge cleaning">Đến hạn</span></td>
          </tr>
        </tbody>
      </table>
      <div v-else class="empty">Chưa có khách lưu trú.</div>
    </section>
  </div>
</template>
