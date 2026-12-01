<script setup>
import { computed, onMounted, ref } from 'vue'
import api from '../api'
import { formatMoney, roomStatus } from '../format'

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

onMounted(load)
</script>

<template>
  <h1>Sơ đồ phòng</h1>
  <div v-if="error" class="alert alert-error">{{ error }}</div>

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
          <strong>{{ room.number }}</strong>
          <span class="badge" :class="roomStatus[room.status].css">{{ roomStatus[room.status].label }}</span>
        </div>
        <div class="muted">{{ room.roomTypeName }} · {{ room.capacity }} khách</div>
        <div class="muted">{{ formatMoney(room.pricePerNight) }}/đêm</div>
        <div class="room-actions">
          <button v-if="room.status === 'Cleaning'" class="btn btn-sm" :disabled="busyId === room.id" @click="changeStatus(room, 'MarkCleaned')">Dọn xong</button>
          <button v-if="room.status === 'Available'" class="btn btn-sm" :disabled="busyId === room.id" @click="changeStatus(room, 'StartMaintenance')">Bảo trì</button>
          <button v-if="room.status === 'Maintenance'" class="btn btn-sm" :disabled="busyId === room.id" @click="changeStatus(room, 'FinishMaintenance')">Hết bảo trì</button>
          <RouterLink v-if="room.status === 'Occupied'" class="btn btn-sm" :to="{ path: '/admin/bookings', query: { keyword: room.number, status: 'CheckedIn' } }">Xem đơn</RouterLink>
        </div>
      </div>
    </div>
  </section>
</template>

<style scoped>
.room-grid { display: grid; grid-template-columns: repeat(auto-fill, minmax(170px, 1fr)); gap: 10px; }
.room { border: 1px solid var(--border); border-left-width: 4px; border-radius: 6px; padding: 10px; display: flex; flex-direction: column; gap: 2px; }
.room.available { border-left-color: var(--green); }
.room.occupied { border-left-color: var(--primary); }
.room.cleaning { border-left-color: var(--amber); }
.room.maintenance { border-left-color: var(--danger); }
.room-head { display: flex; justify-content: space-between; align-items: center; font-size: 16px; }
.room-actions { margin-top: 6px; min-height: 28px; }
</style>
