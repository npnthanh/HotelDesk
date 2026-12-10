<script setup>
import { computed, onMounted, reactive, ref } from 'vue'
import api from '../api'
import { addDays, formatDate, formatMoney, isoDate } from '../format'
import UiDatePicker from '../components/UiDatePicker.vue'

const today = isoDate()
const monthStart = (iso) => `${iso.slice(0, 7)}-01`
const range = reactive({ from: monthStart(today), to: today })
const rows = ref([])
const loading = ref(false)
const error = ref('')
const hideEmpty = ref(true)

const presets = [
  { label: 'Tháng này', from: () => monthStart(today), to: () => today },
  { label: 'Tháng trước', from: () => monthStart(addDays(monthStart(today), -1)), to: () => addDays(monthStart(today), -1) },
  { label: '7 ngày qua', from: () => addDays(today, -6), to: () => today },
  { label: '30 ngày qua', from: () => addDays(today, -29), to: () => today }
]

const totals = computed(() => rows.value.reduce(
  (sum, r) => ({ invoices: sum.invoices + r.invoiceCount, room: sum.room + r.roomRevenue, service: sum.service + r.serviceRevenue, total: sum.total + r.total }),
  { invoices: 0, room: 0, service: 0, total: 0 }))
const shown = computed(() => (hideEmpty.value ? rows.value.filter((r) => r.invoiceCount > 0) : rows.value))
const max = computed(() => Math.max(1, ...rows.value.map((r) => r.total)))

async function load() {
  error.value = ''
  loading.value = true
  try {
    rows.value = await api.get('/reports/revenue', { params: { ...range } })
  } catch (e) {
    error.value = e.message
  } finally {
    loading.value = false
  }
}

function apply(p) {
  range.from = p.from()
  range.to = p.to()
  load()
}

// Xuất CSV (dấu ; và BOM UTF-8) để Excel tiếng Việt mở đúng cột và đúng dấu.
function exportCsv() {
  const lines = [
    ['Ngày', 'Số hóa đơn', 'Tiền phòng', 'Dịch vụ', 'Tổng'],
    ...rows.value.map((r) => [formatDate(r.date), r.invoiceCount, r.roomRevenue, r.serviceRevenue, r.total]),
    ['Cộng', totals.value.invoices, totals.value.room, totals.value.service, totals.value.total]
  ].map((cols) => cols.join(';'))
  const blob = new Blob(['﻿' + lines.join('\r\n')], { type: 'text/csv;charset=utf-8' })
  const link = document.createElement('a')
  link.href = URL.createObjectURL(blob)
  link.download = `doanh-thu_${range.from}_${range.to}.csv`
  link.click()
  URL.revokeObjectURL(link.href)
}

onMounted(load)
</script>

<template>
  <h1>Doanh thu</h1>
  <div v-if="error" class="alert alert-error">{{ error }}</div>

  <section class="card">
    <form class="row" @submit.prevent="load">
      <label class="field">Từ ngày<UiDatePicker v-model="range.from" :max="range.to" /></label>
      <label class="field">Đến ngày<UiDatePicker v-model="range.to" :min="range.from" :max="today" /></label>
      <button class="btn btn-primary" :disabled="loading">Xem</button>
      <div class="spacer" />
      <button v-for="p in presets" :key="p.label" type="button" class="btn btn-sm" @click="apply(p)">{{ p.label }}</button>
    </form>
  </section>

  <div class="grid stats">
    <div class="card stat"><div class="muted">Tổng doanh thu</div><div class="value">{{ formatMoney(totals.total) }}</div></div>
    <div class="card stat"><div class="muted">Tiền phòng</div><div class="value">{{ formatMoney(totals.room) }}</div></div>
    <div class="card stat"><div class="muted">Dịch vụ</div><div class="value">{{ formatMoney(totals.service) }}</div></div>
    <div class="card stat"><div class="muted">Số hóa đơn</div><div class="value">{{ totals.invoices }}</div></div>
  </div>

  <section class="card">
    <div class="row" style="margin-bottom: 8px">
      <h2 style="margin: 0">Theo ngày · {{ formatDate(range.from) }} – {{ formatDate(range.to) }}</h2>
      <div class="spacer" />
      <label class="check"><input v-model="hideEmpty" type="checkbox" /> Ẩn ngày không có doanh thu</label>
      <button class="btn btn-sm" :disabled="!rows.length" @click="exportCsv">Xuất CSV</button>
    </div>
    <table v-if="shown.length">
      <thead><tr><th>Ngày</th><th class="num">Hóa đơn</th><th class="num">Tiền phòng</th><th class="num">Dịch vụ</th><th class="num">Tổng</th><th style="width: 30%"></th></tr></thead>
      <tbody>
        <tr v-for="r in shown" :key="r.date">
          <td>{{ formatDate(r.date) }}</td>
          <td class="num">{{ r.invoiceCount }}</td>
          <td class="num">{{ formatMoney(r.roomRevenue) }}</td>
          <td class="num">{{ formatMoney(r.serviceRevenue) }}</td>
          <td class="num"><strong>{{ formatMoney(r.total) }}</strong></td>
          <td><div class="bar" :style="{ width: `${(100 * r.total) / max}%` }" /></td>
        </tr>
        <tr class="total-row">
          <td>Cộng</td><td class="num">{{ totals.invoices }}</td><td class="num">{{ formatMoney(totals.room) }}</td>
          <td class="num">{{ formatMoney(totals.service) }}</td><td class="num">{{ formatMoney(totals.total) }}</td><td></td>
        </tr>
      </tbody>
    </table>
    <div v-else class="empty">{{ loading ? 'Đang tải...' : 'Không có hóa đơn nào trong khoảng này.' }}</div>
    <p class="muted" style="margin: 10px 0 0">Doanh thu tính theo hóa đơn xuất khi trả phòng (đã trừ giảm giá), ghi vào ngày trả phòng.</p>
  </section>
</template>

<style scoped>
.check { display: flex; align-items: center; gap: 6px; font-size: 13px; color: var(--muted); }
.check input { width: auto; }
.bar { height: 10px; min-width: 2px; border-radius: 999px; background: linear-gradient(90deg, var(--gold), #d4b47c); }
</style>
