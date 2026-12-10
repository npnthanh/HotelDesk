<script setup>
import { computed, onBeforeUnmount, onMounted, ref } from 'vue'
import api from '../../api'
import { daysFromToday, formatDate, formatVnd } from '../../format'
import { useGuestStore } from '../../stores/guest'
import { notify } from '../notice'
import RoomPhoto from '../RoomPhoto.vue'
import IdCardSlot from '../../components/IdCardSlot.vue'
import { ID_SIDES, useIdentityImages } from '../../components/useIdentityImages'
import { vReveal } from '../motion'

const guest = useGuestStore()
const bookings = ref(null)
const error = ref('')
const tab = ref('upcoming')
const asking = ref(null)
const busyId = ref(null)

const statusLabel = { Reserved: 'Đã xác nhận', CheckedIn: 'Đang lưu trú', CheckedOut: 'Đã trả phòng', Cancelled: 'Đã hủy' }

const groups = computed(() => {
  const all = bookings.value ?? []
  const byCheckIn = (a, b) => a.checkInDate.localeCompare(b.checkInDate)
  return {
    // Đang ở lên đầu, sau đó các đơn sắp tới theo ngày nhận phòng gần nhất.
    upcoming: all.filter((b) => b.status === 'CheckedIn').concat(all.filter((b) => b.status === 'Reserved').sort(byCheckIn)),
    done: all.filter((b) => b.status === 'CheckedOut').sort((a, b) => byCheckIn(b, a)),
    cancelled: all.filter((b) => b.status === 'Cancelled').sort((a, b) => byCheckIn(b, a))
  }
})

const tabs = computed(() => [
  { id: 'upcoming', label: 'Sắp tới & đang ở', count: groups.value.upcoming.length },
  { id: 'done', label: 'Đã hoàn tất', count: groups.value.done.length },
  { id: 'cancelled', label: 'Đã hủy', count: groups.value.cancelled.length }
])

const list = computed(() => groups.value[tab.value])

const empty = {
  upcoming: { title: 'Chưa có chuyến đi sắp tới', text: 'Chọn ngày và hạng phòng để đặt chỉ trong vài phút.' },
  done: { title: 'Chưa có chuyến lưu trú nào hoàn tất', text: 'Sau mỗi lần trả phòng, hóa đơn và tổng tiền của chuyến đi sẽ hiện ở đây.' },
  cancelled: { title: 'Bạn chưa hủy đơn nào', text: 'Các đơn bạn tự hủy trước ngày nhận phòng sẽ hiện ở đây.' }
}

/** Dòng nhắc thời gian cạnh nhãn trạng thái. */
function timing(b) {
  if (b.status === 'Reserved') {
    const d = daysFromToday(b.checkInDate)
    return d === 0 ? { text: 'Nhận phòng hôm nay', hot: true } : d > 0 ? { text: `Còn ${d} ngày` } : { text: 'Đã qua ngày nhận phòng, vui lòng liên hệ lễ tân', hot: true }
  }
  if (b.status === 'CheckedIn') {
    const d = daysFromToday(b.checkOutDate)
    return d === 0 ? { text: 'Trả phòng hôm nay', hot: true } : d > 0 ? { text: `Trả phòng sau ${d} ngày` } : { text: 'Đã quá ngày trả phòng', hot: true }
  }
  return null
}

function selectTab(id) {
  tab.value = id
  asking.value = null
}

async function cancel(b) {
  error.value = ''
  busyId.value = b.id
  try {
    Object.assign(b, await api.post(`/guest/bookings/${b.id}/cancel`))
    notify(`Đơn ${b.code} đã được hủy, phòng được trả lại cho khách khác.`, { title: 'Đã hủy đặt phòng' })
    asking.value = null
  } catch (e) {
    error.value = e.message
  } finally {
    busyId.value = null
  }
}

onMounted(async () => {
  try {
    bookings.value = await api.get('/guest/bookings')
  } catch (e) {
    error.value = e.message
  }
})

// Ảnh CCCD khách tự bổ sung hoặc xóa (không bắt buộc).
const ids = useIdentityImages()
ids.load('/guest/identity-images')
onBeforeUnmount(ids.clear)
</script>

<template>
  <section class="vt-section" style="padding-top: 80px">
    <div class="vt-container vt-stack" style="gap: 40px">
      <div class="vt-section-head">
        <div>
          <span v-reveal="'up'" class="vt-eyebrow vt-eyebrow--line">Tài khoản của tôi</span>
          <h1 v-reveal="{ delay: 100 }" class="vt-title" style="font-size: clamp(40px, 4.6vw, 64px)">Lịch sử <em>đặt phòng</em></h1>
        </div>
        <dl v-reveal="{ delay: 200 }" class="profile">
          <div><dt>Họ tên</dt><dd>{{ guest.profile?.fullName }}</dd></div>
          <div><dt>Điện thoại</dt><dd>{{ guest.profile?.phone }}</dd></div>
          <div v-if="guest.profile?.email"><dt>Email</dt><dd>{{ guest.profile.email }}</dd></div>
        </dl>
      </div>

      <details class="id-panel">
        <summary>
          <span>Giấy tờ tùy thân</span>
          <span class="id-summary">{{ ID_SIDES.filter((x) => ids.state.preview[x.key]).length }}/2 ảnh CCCD · không bắt buộc</span>
        </summary>
        <p class="id-note">Tải sẵn ảnh hai mặt CCCD/hộ chiếu để nhận phòng nhanh hơn. Chỉ lễ tân khách sạn xem được, và ảnh tự xóa sau 30 ngày kể từ lần trả phòng cuối.</p>
        <div v-if="ids.state.error" class="vt-alert vt-alert--error" role="alert">{{ ids.state.error }}</div>
        <div class="id-grid">
          <IdCardSlot v-for="s in ID_SIDES" :key="s.key" :label="s.label" :src="ids.state.preview[s.key]" :busy="ids.state.busy[s.key]"
                      @pick="(file) => ids.pick(s.key, file)" @remove="ids.remove(s.key)" />
        </div>
      </details>

      <div class="tabs" role="tablist" aria-label="Lọc đơn đặt phòng">
        <button v-for="t in tabs" :key="t.id" type="button" role="tab" :aria-selected="tab === t.id" :class="{ 'is-active': tab === t.id }" @click="selectTab(t.id)">
          {{ t.label }} <span style="opacity: .7">({{ t.count }})</span>
        </button>
      </div>

      <div v-if="error" class="vt-alert vt-alert--error" role="alert">{{ error }}</div>

      <template v-if="bookings">
        <div v-if="list.length" class="vt-stack" style="gap: 24px">
          <article v-for="(b, i) in list" :key="b.id" v-reveal="{ delay: i * 110 }" class="card" :class="{ 'is-current': b.status === 'CheckedIn' }">
            <div class="vt-zoom card__photo"><RoomPhoto :image-id="b.coverImageId" :name="b.roomTypeName" position="60% 50%" /></div>

            <div class="card__body">
              <div style="display: flex; flex-wrap: wrap; align-items: center; gap: 14px">
                <span class="vt-status" :class="`vt-status--${b.status.toLowerCase()}`">{{ statusLabel[b.status] }}</span>
                <span v-if="timing(b)" style="font-size: 13px" :style="{ color: timing(b).hot ? '#E3C48A' : 'var(--muted)' }">{{ timing(b).text }}</span>
              </div>
              <h2 class="vt-display" style="font-size: 28px; font-weight: 500; line-height: 1.1">{{ b.roomTypeName }} · Phòng {{ b.roomNumber }}</h2>
              <p style="margin: 0; font-size: 17px; color: #E6D7BD">
                {{ formatDate(b.checkInDate) }} <span aria-hidden="true" style="color: var(--accent)">—</span> {{ formatDate(b.checkOutDate) }} · {{ b.nights }} đêm · {{ b.guests }} khách
              </p>
              <p v-if="b.note" class="vt-muted" style="margin: 0; font-size: 14px">Yêu cầu: {{ b.note }}</p>
              <p class="vt-faint" style="margin: 0; font-size: 13px">Mã đơn {{ b.code }}</p>
            </div>

            <div class="card__price">
              <template v-if="b.invoiceTotal != null">
                <span class="vt-small-caps">Tổng hóa đơn</span>
                <span class="vt-display" style="font-size: 30px; font-weight: 500; line-height: 1.1">{{ formatVnd(b.invoiceTotal) }}</span>
                <span class="vt-muted" style="font-size: 13px">Đã thanh toán khi trả phòng</span>
              </template>
              <template v-else>
                <span class="vt-small-caps">Tạm tính tiền phòng</span>
                <span class="vt-display" style="font-size: 30px; font-weight: 500; line-height: 1.1" :style="b.status === 'Cancelled' ? 'text-decoration: line-through; opacity: .6' : ''">{{ formatVnd(b.estimatedRoomCharge) }}</span>
                <span class="vt-muted" style="font-size: 13px">
                  <template v-if="b.status === 'Cancelled'">Đơn đã hủy, không phát sinh chi phí</template>
                  <template v-else-if="b.deposit > 0">Đã cọc {{ formatVnd(b.deposit) }} · dịch vụ tính khi trả phòng</template>
                  <template v-else>Thanh toán khi trả phòng</template>
                </span>
              </template>

              <template v-if="b.status === 'Reserved'">
                <div v-if="asking === b.id" class="ask" role="group" :aria-label="`Xác nhận hủy đơn ${b.code}`">
                  <span style="font-size: 13px; color: var(--ink)">Hủy đơn này? Phòng sẽ được trả lại cho khách khác.</span>
                  <div style="display: flex; gap: 10px; flex-wrap: wrap">
                    <button type="button" class="vt-btn vt-btn--ghost vt-btn--sm" @click="asking = null">Giữ lại</button>
                    <button type="button" class="vt-btn vt-btn--danger vt-btn--sm" :disabled="busyId === b.id" @click="cancel(b)">{{ busyId === b.id ? 'Đang hủy...' : 'Xác nhận hủy' }}</button>
                  </div>
                </div>
                <button v-else type="button" class="vt-link vt-link--caps vt-link--danger" style="margin-top: 14px" @click="asking = b.id">Hủy đặt phòng</button>
              </template>
            </div>
          </article>
        </div>

        <div v-else class="empty">
          <svg aria-hidden="true" width="40" height="40" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.2" stroke-linecap="round" stroke-linejoin="round" style="color: var(--accent)"><path d="M3 18v-6a2 2 0 0 1 2-2h14a2 2 0 0 1 2 2v6M3 18h18M3 21v-3M21 21v-3M6 10V7a2 2 0 0 1 2-2h8a2 2 0 0 1 2 2v3" /></svg>
          <h2 class="vt-display" style="font-size: 28px">{{ empty[tab].title }}</h2>
          <p class="vt-muted" style="margin: 0; font-size: 15px; max-width: 420px">{{ empty[tab].text }}</p>
          <RouterLink to="/book" class="vt-btn vt-btn--gold" style="margin-top: 8px">Tìm phòng trống</RouterLink>
        </div>
      </template>
    </div>
  </section>
</template>

<style scoped>
.profile { margin: 0; display: flex; flex-wrap: wrap; gap: 32px; font-size: 14px; }
.profile div { display: flex; flex-direction: column; }
.profile dt { font-size: 11px; letter-spacing: 0.1em; text-transform: uppercase; color: var(--faint); }
.profile dd { margin: 0; color: var(--ink); }

.id-panel { border: 1px solid var(--line); padding: 0 22px; }
.id-panel summary { list-style: none; cursor: pointer; display: flex; flex-wrap: wrap; justify-content: space-between; gap: 8px 16px; padding: 18px 0; color: var(--ink); font-size: 15px; }
.id-panel summary::-webkit-details-marker { display: none; }
.id-summary { font-size: 13px; color: var(--muted); }
.id-panel[open] { padding-bottom: 22px; }
.id-note { margin: 0 0 14px; font-size: 13px; color: var(--muted); }
.id-grid { display: grid; grid-template-columns: repeat(2, minmax(0, 340px)); gap: 18px; }
@media (max-width: 640px) { .id-grid { grid-template-columns: 1fr; } }
.tabs { display: flex; flex-wrap: wrap; gap: 8px; border-bottom: 1px solid var(--line); }
.tabs button {
  transition: color .4s ease, border-color .6s var(--ease-lux);
  background: transparent; border: 0; border-bottom: 2px solid transparent; margin-bottom: -1px; cursor: pointer;
  font: inherit; font-size: 13px; letter-spacing: 0.1em; text-transform: uppercase; color: var(--muted);
  padding: 14px 18px; min-height: 48px;
}
.tabs button:hover { color: var(--ink); }
.tabs button.is-active { color: var(--ink); border-bottom-color: var(--accent); }

.card { position: relative; display: flex; flex-wrap: wrap; border: 1px solid var(--line); background: rgba(36, 16, 2, .35); transition: border-color .6s var(--ease-lux), box-shadow .6s var(--ease-lux); }
.card:hover { border-color: rgba(201, 169, 110, .5); box-shadow: 0 40px 70px -40px rgba(0, 0, 0, .8); }
.card.is-current { background: radial-gradient(ellipse 70% 100% at 100% 0%, rgba(201, 169, 110, .1), transparent 60%), var(--bg-raised); border-color: rgba(201, 169, 110, .5); }
.card.is-current::before { content: ""; position: absolute; left: -1px; right: -1px; top: -1px; height: 2px; background: var(--gold-fill); z-index: 1; }
.card__photo { flex: 0 1 300px; min-height: 220px; position: relative; }
.card__photo :deep(img), .card__photo :deep(.vt-photo-placeholder) { position: absolute; inset: 0; border: 0; }
.card__body { flex: 999 1 380px; min-width: 0; padding: 32px 36px; display: flex; flex-direction: column; gap: 14px; }
.card__price { flex: 1 1 240px; padding: 32px 36px; display: flex; flex-direction: column; justify-content: center; align-items: flex-start; gap: 6px; border-left: 1px solid var(--line); }
.ask { display: flex; flex-direction: column; gap: 10px; margin-top: 14px; padding-top: 14px; border-top: 1px solid var(--line); width: 100%; }
.empty { background: radial-gradient(ellipse 60% 80% at 50% 0%, rgba(201, 169, 110, .08), transparent 70%); display: flex; flex-direction: column; align-items: center; text-align: center; gap: 18px; padding: 96px 24px; border: 1px solid var(--line); }
@media (max-width: 900px) { .card__price { border-left: 0; border-top: 1px solid var(--line); } }
@media (prefers-reduced-motion: reduce) { .card { transition: none; } }
</style>
