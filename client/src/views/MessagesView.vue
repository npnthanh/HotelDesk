<script setup>
import { onMounted, reactive, ref } from 'vue'
import api from '../api'
import { formatDateTime } from '../format'
import UiSelect from '../components/UiSelect.vue'
import { useInboxStore } from '../stores/inbox'

const inbox = useInboxStore()
const result = ref({ items: [], page: 1, totalPages: 0, totalCount: 0 })
const query = reactive({ keyword: '', isRead: 'false', page: 1, pageSize: 15 })
const readOptions = [{ value: 'false', label: 'Chưa đọc' }, { value: 'true', label: 'Đã đọc' }, { value: '', label: 'Tất cả' }]
const error = ref('')
const busyId = ref(null)

async function load() {
  try {
    result.value = await api.get('/contact-messages', { params: { ...query, isRead: query.isRead || undefined } })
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

async function toggleRead(m) {
  error.value = ''
  busyId.value = m.id
  try {
    Object.assign(m, await api.put(`/contact-messages/${m.id}/read`, { isRead: !m.isRead }))
    inbox.refresh()
  } catch (e) {
    error.value = e.message
  } finally {
    busyId.value = null
  }
}

onMounted(load)
</script>

<template>
  <h1>Tin nhắn liên hệ</h1>
  <p class="muted" style="margin-top: -8px">Khách gửi từ form liên hệ trên trang web của khách sạn.</p>
  <div v-if="error" class="alert alert-error">{{ error }}</div>

  <section class="card">
    <form class="row" style="margin-bottom: 12px" @submit.prevent="search">
      <input v-model="query.keyword" placeholder="Tên, email, SĐT, nội dung" style="flex: 1" />
      <UiSelect v-model="query.isRead" :options="readOptions" aria-label="Trạng thái đọc" style="min-width: 140px" @change="search" />
      <button class="btn">Tìm</button>
    </form>

    <div v-for="m in result.items" :key="m.id" class="message" :class="{ unread: !m.isRead }">
      <div class="row" style="align-items: center">
        <strong>{{ m.fullName }}</strong>
        <a :href="`mailto:${m.email}`">{{ m.email }}</a>
        <a v-if="m.phone" :href="`tel:${m.phone}`">{{ m.phone }}</a>
        <div class="spacer" />
        <span class="muted">{{ formatDateTime(m.createdAt) }}</span>
        <button class="btn btn-sm" :disabled="busyId === m.id" @click="toggleRead(m)">{{ m.isRead ? 'Đánh dấu chưa đọc' : 'Đã xử lý' }}</button>
      </div>
      <p class="text">{{ m.message }}</p>
    </div>
    <div v-if="!result.items.length" class="empty">Không có tin nhắn phù hợp.</div>

    <div v-if="result.totalPages > 1" class="pager">
      <span class="muted">{{ result.totalCount }} tin · trang {{ result.page }}/{{ result.totalPages }}</span>
      <button class="btn btn-sm" :disabled="result.page <= 1" @click="goto(result.page - 1)">Trước</button>
      <button class="btn btn-sm" :disabled="result.page >= result.totalPages" @click="goto(result.page + 1)">Sau</button>
    </div>
  </section>
</template>

<style scoped>
.message { border-bottom: 1px solid var(--border); padding: 14px 4px; }
.message.unread { border-left: 3px solid var(--primary); padding-left: 12px; }
.text { white-space: pre-wrap; margin: 8px 0 0; font-size: 14px; line-height: 1.55; }
</style>
