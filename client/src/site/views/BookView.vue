<script setup>
import { computed, nextTick, onMounted, ref } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import api from '../../api'
import { formatDate, formatVnd, isoDate } from '../../format'
import { useGuestStore } from '../../stores/guest'
import { notify } from '../notice'
import BookingBar from '../BookingBar.vue'
import RoomPhoto from '../RoomPhoto.vue'
import PhotoLightbox from '../PhotoLightbox.vue'
import { roomPhotos } from '../roomPhotos'
import { vReveal } from '../motion'

const route = useRoute()
const router = useRouter()
const guest = useGuestStore()

// Lựa chọn nằm trên URL (?checkIn&checkOut&guests&roomTypeId) để đăng nhập xong quay lại đúng chỗ.
const roomTypes = ref([])
const results = ref(null)
const searched = ref(null)
const selectedId = ref(Number(route.query.roomTypeId) || null)
const note = ref('')
const loading = ref(false)
const saving = ref(false)
const error = ref('')
const created = ref(null)

const selected = computed(() => results.value?.find((t) => t.roomTypeId === selectedId.value && t.availableRooms > 0) ?? null)
const loginTarget = computed(() => ({ path: '/login', query: { redirect: route.fullPath } }))
const registerTarget = computed(() => ({ path: '/register', query: { redirect: route.fullPath } }))

async function search(query) {
  error.value = ''
  created.value = null
  loading.value = true
  if (query.roomTypeId) selectedId.value = Number(query.roomTypeId)
  router.replace({ query: { checkIn: query.checkIn, checkOut: query.checkOut, guests: query.guests, roomTypeId: selectedId.value || undefined } })
  try {
    results.value = await api.get('/public/availability', { params: { checkIn: query.checkIn, checkOut: query.checkOut, guests: query.guests } })
    searched.value = { checkIn: query.checkIn, checkOut: query.checkOut, guests: Number(query.guests) }
  } catch (e) {
    error.value = e.message
    results.value = null
  } finally {
    loading.value = false
  }
}

// Khung "Xác nhận" bên dưới danh sách phòng: chọn phòng xong thì cuộn tới để khách không phải tự tìm.
const confirmEl = ref(null)

async function choose(type) {
  selectedId.value = type.roomTypeId
  router.replace({ query: { ...route.query, roomTypeId: type.roomTypeId } })
  await nextTick()
  const panel = confirmEl.value
  if (!panel) return
  const reduce = window.matchMedia('(prefers-reduced-motion: reduce)').matches
  panel.scrollIntoView({ behavior: reduce ? 'auto' : 'smooth', block: 'center' })
  // Đưa con trỏ tới việc tiếp theo: ô yêu cầu thêm (đã đăng nhập) hoặc nút đăng nhập để đặt phòng.
  panel.querySelector('textarea, a.vt-btn--gold')?.focus({ preventScroll: true })
}

async function book() {
  error.value = ''
  saving.value = true
  try {
    created.value = await api.post('/guest/bookings', {
      roomTypeId: selectedId.value,
      checkInDate: searched.value.checkIn,
      checkOutDate: searched.value.checkOut,
      guests: searched.value.guests,
      note: note.value.trim() || null
    })
    notify(`Mã đơn ${created.value.code}. Thanh toán khi trả phòng, không cần đặt cọc.`, { title: 'Đặt phòng thành công' })
    note.value = ''
    selectedId.value = null
    router.replace({ query: { ...route.query, roomTypeId: undefined } })
    window.scrollTo({ top: 0, behavior: 'smooth' })
  } catch (e) {
    // 409: phòng vừa được người khác đặt. Tải lại số phòng trống nhưng giữ thông báo lỗi.
    const message = e.message
    await search({ ...searched.value, roomTypeId: selectedId.value })
    error.value = message
  } finally {
    saving.value = false
  }
}

function bookAnother() {
  created.value = null
  search(searched.value)
}

onMounted(async () => {
  api.get('/public/room-types').then((types) => (roomTypes.value = types)).catch(() => {})
  const q = route.query
  if (q.checkIn && q.checkOut && q.checkIn >= isoDate() && q.checkOut > q.checkIn) {
    await search({ checkIn: q.checkIn, checkOut: q.checkOut, guests: Number(q.guests) || 2, roomTypeId: q.roomTypeId })
  }
})
const viewer = ref(null)
</script>

<template>
  <section class="vt-section" style="padding-top: 80px">
    <div class="vt-container vt-stack" style="gap: 40px">
      <div class="vt-stack" style="gap: 12px">
        <span v-reveal="'up'" class="vt-eyebrow vt-eyebrow--line">Đặt phòng</span>
        <h1 v-reveal="{ delay: 100 }" class="vt-title" style="font-size: clamp(40px, 4.6vw, 64px)">Chọn ngày &amp; <em>hạng phòng</em></h1>
        <p v-reveal="{ delay: 200 }" class="vt-lead">Không cần đặt cọc. Thanh toán tại quầy khi trả phòng.</p>
      </div>

      <BookingBar v-reveal="{ delay: 300 }" :initial="route.query" :room-types="roomTypes" :busy="loading" :label="loading ? 'Đang tìm...' : 'Tìm phòng trống'" @submit="search" />

      <div v-if="error" class="vt-alert vt-alert--error" role="alert">{{ error }}</div>

      <!-- Đặt thành công -->
      <div v-if="created" class="success">
        <span class="vt-eyebrow">Đặt phòng thành công</span>
        <h2 class="vt-display" style="font-size: 34px">Mã đơn {{ created.code }}</h2>
        <p style="margin: 0; font-size: 17px; color: var(--ink)">
          {{ created.roomTypeName }} · Phòng {{ created.roomNumber }} · {{ formatDate(created.checkInDate) }} — {{ formatDate(created.checkOutDate) }} · {{ created.nights }} đêm · {{ created.guests }} khách
        </p>
        <p class="vt-muted" style="margin: 0">Tạm tính tiền phòng <strong style="color: var(--ink); font-weight: 500">{{ formatVnd(created.estimatedRoomCharge) }}</strong>. Bạn thanh toán khi trả phòng và có thể tự hủy trước ngày nhận phòng.</p>
        <div style="display: flex; flex-wrap: wrap; gap: 14px; margin-top: 8px">
          <RouterLink to="/my-bookings" class="vt-btn vt-btn--gold">Xem lịch sử đặt phòng</RouterLink>
          <button type="button" class="vt-btn vt-btn--ghost" @click="bookAnother">Đặt thêm phòng</button>
        </div>
      </div>

      <!-- Kết quả -->
      <template v-if="results && !created">
        <h2 class="vt-display" style="font-size: 26px">
          <template v-if="results.length">{{ searched.guests }} khách · {{ formatDate(searched.checkIn) }} — {{ formatDate(searched.checkOut) }}</template>
          <template v-else>Không có hạng phòng nào đủ chỗ cho {{ searched.guests }} khách</template>
        </h2>

        <div class="vt-stack" style="gap: 20px">
          <article v-for="(t, i) in results" :key="t.roomTypeId" v-reveal="{ delay: i * 110 }" class="result" :class="{ 'is-selected': t.roomTypeId === selectedId && t.availableRooms > 0, 'is-full': t.availableRooms === 0 }">
            <div class="vt-zoom result__photo">
              <RoomPhoto :image-id="t.imageIds[0] ?? null" :name="t.name" position="60% 50%" />
              <button v-if="t.imageIds.length" type="button" class="photos-btn" :aria-label="`Xem ${t.imageIds.length} ảnh phòng ${t.name}`" @click="viewer?.open(roomPhotos(t.imageIds, t.name), 0)">
                <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.5" aria-hidden="true"><rect x="3" y="5" width="18" height="14" rx="1" /><path d="M3 15l5-5 5 5 3-3 5 5" /></svg>
                {{ t.imageIds.length }} ảnh
              </button>
            </div>
            <div class="result__body">
              <div style="display: flex; flex-wrap: wrap; align-items: center; gap: 14px">
                <span v-if="t.availableRooms === 0" class="vt-status vt-status--cancelled">Hết phòng</span>
                <span v-else-if="t.availableRooms <= 2" class="vt-status vt-status--reserved">Chỉ còn {{ t.availableRooms }} phòng</span>
                <span v-else class="vt-status vt-status--checkedin">Còn {{ t.availableRooms }} phòng</span>
                <span class="vt-muted" style="font-size: 13px">Tối đa {{ t.capacity }} khách</span>
              </div>
              <h3 class="vt-display" style="font-size: 28px; font-weight: 500; line-height: 1.1">{{ t.name }}</h3>
              <p class="vt-muted" style="margin: 0; font-size: 15px">{{ t.description || 'Phòng tiện nghi, sạch sẽ.' }}</p>
            </div>
            <div class="result__price">
              <span class="vt-small-caps">{{ t.nights }} đêm</span>
              <span class="vt-display result__total">{{ formatVnd(t.totalPrice) }}</span>
              <span class="vt-muted" style="font-size: 13px">{{ formatVnd(t.pricePerNight) }} mỗi đêm</span>
              <button type="button" class="vt-btn vt-btn--sm" style="margin-top: 14px" :class="t.roomTypeId === selectedId && t.availableRooms > 0 ? 'vt-btn--gold' : 'vt-btn--outline'" :disabled="t.availableRooms === 0" :aria-pressed="t.roomTypeId === selectedId" @click="choose(t)">
                {{ t.roomTypeId === selectedId && t.availableRooms > 0 ? 'Đã chọn' : 'Chọn phòng này' }}
              </button>
            </div>
          </article>
        </div>

        <!-- Xác nhận -->
        <div v-if="selected" ref="confirmEl" class="confirm">
          <div class="vt-stack" style="gap: 8px">
            <span class="vt-eyebrow">Xác nhận</span>
            <h2 class="vt-display" style="font-size: 32px">{{ selected.name }} · {{ selected.nights }} đêm</h2>
            <p class="vt-muted" style="margin: 0">{{ formatDate(searched.checkIn) }} — {{ formatDate(searched.checkOut) }} · {{ searched.guests }} khách</p>
            <span class="vt-display" style="font-size: 34px; font-weight: 500; margin-top: 10px">{{ formatVnd(selected.totalPrice) }}</span>
            <p class="vt-muted" style="margin: 0; font-size: 14px">Không cần đặt cọc. Hệ thống tự xếp một phòng {{ selected.name }} còn trống cho bạn.</p>
          </div>

          <form v-if="guest.isLoggedIn" class="vt-stack" style="gap: 22px" @submit.prevent="book">
            <p style="margin: 0">Đặt cho <strong style="font-weight: 500; color: var(--ink)">{{ guest.profile.fullName }}</strong> · {{ guest.profile.phone }}</p>
            <label class="vt-field">Yêu cầu thêm (không bắt buộc)
              <textarea v-model="note" rows="3" maxlength="500" placeholder="Ví dụ: nhận phòng sớm, tầng cao..."></textarea>
            </label>
            <button type="submit" class="vt-btn vt-btn--gold vt-btn--lg" :disabled="saving">{{ saving ? 'Đang đặt...' : 'Xác nhận đặt phòng' }}</button>
          </form>

          <div v-else class="vt-stack" style="gap: 16px">
            <p style="margin: 0">Đăng nhập hoặc tạo tài khoản để hoàn tất. Lựa chọn của bạn được giữ lại.</p>
            <RouterLink :to="loginTarget" class="vt-btn vt-btn--gold vt-btn--lg">Đăng nhập để đặt phòng</RouterLink>
            <RouterLink :to="registerTarget" class="vt-btn vt-btn--ghost">Tạo tài khoản mới</RouterLink>
          </div>
        </div>
      </template>
    </div>
  </section>
  <PhotoLightbox ref="viewer" />
</template>

<style scoped>
.photos-btn {
  position: absolute; left: 12px; bottom: 12px; z-index: 2; display: inline-flex; align-items: center; gap: 6px;
  padding: 6px 11px; border: 1px solid rgba(230, 204, 148, .5); border-radius: 999px;
  background: rgba(20, 8, 2, .62); color: #F1E4CB; font: inherit; font-size: 12px; cursor: pointer;
  -webkit-backdrop-filter: blur(6px); backdrop-filter: blur(6px);
}
.photos-btn:hover { background: rgba(20, 8, 2, .85); }
.result { position: relative; display: flex; flex-wrap: wrap; border: 1px solid var(--line); background: rgba(36, 16, 2, .35); transition: border-color .6s var(--ease-lux), box-shadow .6s var(--ease-lux), translate .6s var(--ease-lux); }
.result:hover { border-color: rgba(201, 169, 110, .5); box-shadow: 0 40px 70px -40px rgba(0, 0, 0, .8); translate: 0 -3px; }
.result.is-selected { border-color: var(--accent); background: var(--bg-raised); box-shadow: 0 0 0 1px var(--accent), 0 40px 70px -40px rgba(0, 0, 0, .8); }
.result.is-selected::before { content: ""; position: absolute; left: -1px; right: -1px; top: -1px; height: 2px; background: var(--gold-fill); z-index: 1; }
.result__total { font-size: 32px; font-weight: 300; line-height: 1.1; }
.result.is-full { opacity: .65; }
.result__photo { flex: 0 1 300px; min-height: 220px; position: relative; }
.result__photo :deep(img), .result__photo :deep(.vt-photo-placeholder) { position: absolute; inset: 0; border: 0; }
.result__body { flex: 999 1 380px; min-width: 0; padding: 32px 36px; display: flex; flex-direction: column; gap: 14px; }
.result__price { flex: 1 1 240px; padding: 32px 36px; display: flex; flex-direction: column; justify-content: center; align-items: flex-start; gap: 6px; border-left: 1px solid var(--line); }
.confirm { position: relative; display: grid; grid-template-columns: repeat(auto-fit, minmax(320px, 1fr)); gap: 56px; padding: 52px; border: 1px solid rgba(201, 169, 110, .6); background: radial-gradient(ellipse 80% 90% at 0% 0%, rgba(201, 169, 110, .1), transparent 60%), var(--bg-raised); box-shadow: 0 50px 90px -50px rgba(0, 0, 0, .9); animation: confirm-in .9s var(--ease-lux); }
.confirm::before { content: ""; position: absolute; left: -1px; right: -1px; top: -1px; height: 2px; background: var(--gold-fill); }
@keyframes confirm-in { from { opacity: 0; translate: 0 24px; } }
.success { animation: confirm-in .9s var(--ease-lux); display: flex; flex-direction: column; gap: 14px; padding: 44px; border: 1px solid rgba(156, 203, 165, .55); background: rgba(70, 120, 80, .1); }
@media (max-width: 900px) {
  .result__price { border-left: 0; border-top: 1px solid var(--line); }
  .confirm, .success { padding: 28px; }
}
@media (prefers-reduced-motion: reduce) { .result, .confirm, .success { transition: none; animation: none; } }
</style>
