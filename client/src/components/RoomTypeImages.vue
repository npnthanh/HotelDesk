<script setup>
import { onBeforeUnmount, reactive, ref, watch } from 'vue'
import api from '../api'
import { compressImage } from './useIdentityImages'

/**
 * Quản lý ảnh giới thiệu của một hạng phòng (trong modal Hạng phòng & giá).
 * - roomTypeId có giá trị: thêm / xóa / sắp xếp lưu ngay.
 * - roomTypeId null (đang thêm hạng mới): ảnh giữ tạm, gọi flush(id) sau khi tạo hạng phòng.
 * Ảnh đầu tiên là ảnh bìa hiển thị trên trang khách.
 */
const MAX = 8
const props = defineProps({
  roomTypeId: { type: Number, default: null },
  initialIds: { type: Array, default: () => [] }
})
const emit = defineEmits(['change'])

const ids = ref([...props.initialIds])
const pending = ref([]) // [{ key, blob, url }]
const state = reactive({ busy: false, error: '' })
const input = ref(null)
const dragFrom = ref(null)

// Đổi sang hạng phòng khác thì bỏ ảnh tạm; chỉ cập nhật danh sách ảnh đã lưu thì giữ nguyên ảnh tạm
// (trang cha vẽ lại khi người dùng gõ tên hạng phòng, không được làm mất ảnh vừa chọn).
watch(() => props.roomTypeId, () => {
  ids.value = [...props.initialIds]
  clearPending()
})
watch(() => props.initialIds, (value) => {
  if (props.roomTypeId) ids.value = [...value]
})

const url = (id) => `/api/public/room-type-images/${id}`
const items = () => (props.roomTypeId ? ids.value.map((id) => ({ key: `s${id}`, id, src: url(id) })) : pending.value.map((p) => ({ key: p.key, src: p.url })))
const count = () => (props.roomTypeId ? ids.value.length : pending.value.length)

function clearPending() {
  pending.value.forEach((p) => URL.revokeObjectURL(p.url))
  pending.value = []
}
onBeforeUnmount(clearPending)

async function run(action) {
  state.error = ''
  state.busy = true
  try {
    ids.value = await action()
    emit('change', ids.value)
  } catch (e) {
    state.error = e.message
  } finally {
    state.busy = false
  }
}

async function upload(roomTypeId, blob) {
  const body = new FormData()
  body.append('file', blob, 'phong.jpg')
  return api.post(`/room-types/${roomTypeId}/images`, body)
}

async function onFiles(event) {
  const files = [...(event.target.files ?? [])]
  event.target.value = ''
  state.error = ''
  const room = MAX - count()
  if (files.length > room) state.error = `Mỗi hạng phòng tối đa ${MAX} ảnh; chỉ thêm ${room} ảnh đầu.`
  const chosen = files.slice(0, Math.max(0, room))
  if (!props.roomTypeId) {
    for (const file of chosen) {
      const blob = await compressImage(file, 1920, 0.86)
      pending.value.push({ key: `p${Date.now()}-${Math.random()}`, blob, url: URL.createObjectURL(blob) })
    }
    return
  }
  state.busy = true
  try {
    for (const file of chosen) ids.value = await upload(props.roomTypeId, await compressImage(file, 1920, 0.86))
    emit('change', ids.value)
  } catch (e) {
    state.error = e.message
  } finally {
    state.busy = false
  }
}

function reorder(order) {
  if (!props.roomTypeId) {
    pending.value = order
    return
  }
  run(() => api.put(`/room-types/${props.roomTypeId}/images/order`, { imageIds: order }))
}

/** Thứ tự hiện tại (Id ảnh đã lưu, hoặc bản ghi ảnh tạm) sau khi chuyển phần tử from → to. */
function moved(from, to) {
  const list = props.roomTypeId ? [...ids.value] : [...pending.value]
  const [item] = list.splice(from, 1)
  list.splice(to, 0, item)
  return list
}

const move = (index, delta) => reorder(moved(index, index + delta))
const makeCover = (index) => reorder(moved(index, 0))

function remove(index) {
  if (!props.roomTypeId) {
    const [p] = pending.value.splice(index, 1)
    URL.revokeObjectURL(p.url)
    return
  }
  const id = ids.value[index]
  run(() => api.delete(`/room-types/${props.roomTypeId}/images/${id}`))
}

function onDrop(index) {
  if (dragFrom.value !== null && dragFrom.value !== index) reorder(moved(dragFrom.value, index))
  dragFrom.value = null
}

/** Tải ảnh đang giữ tạm lên sau khi đã tạo hạng phòng. Trả về false nếu có ảnh chưa lưu được. */
async function flush(roomTypeId) {
  let ok = true
  for (const p of [...pending.value]) {
    try {
      ids.value = await upload(roomTypeId, p.blob)
    } catch (e) {
      state.error = e.message
      ok = false
    }
  }
  clearPending()
  return ok
}

defineExpose({ flush, state })
</script>

<template>
  <div class="rt-images">
    <div class="rt-head">
      <strong>Ảnh giới thiệu cho khách</strong>
      <span class="muted">{{ count() }}/{{ MAX }} ảnh · ảnh đầu là ảnh bìa · kéo để sắp xếp</span>
    </div>
    <div v-if="state.error" class="alert alert-error" role="alert">{{ state.error }}</div>

    <ul class="rt-grid">
      <li v-for="(item, i) in items()" :key="item.key" class="rt-item" :class="{ 'is-dragging': dragFrom === i }"
          draggable="true" @dragstart="dragFrom = i" @dragend="dragFrom = null" @dragover.prevent @drop.prevent="onDrop(i)">
        <img :src="item.src" :alt="`Ảnh ${i + 1}`" draggable="false">
        <span v-if="i === 0" class="rt-cover">Ảnh bìa</span>
        <div class="rt-actions">
          <button type="button" :disabled="state.busy || i === 0" aria-label="Chuyển sang trái" title="Chuyển sang trái" @click="move(i, -1)">←</button>
          <button type="button" :disabled="state.busy || i === count() - 1" aria-label="Chuyển sang phải" title="Chuyển sang phải" @click="move(i, 1)">→</button>
          <button v-if="i > 0" type="button" :disabled="state.busy" @click="makeCover(i)">Đặt làm bìa</button>
          <button type="button" class="danger" :disabled="state.busy" :aria-label="`Xóa ảnh ${i + 1}`" @click="remove(i)">Xóa</button>
        </div>
      </li>
      <li v-if="count() < MAX">
        <button type="button" class="rt-add" :disabled="state.busy" @click="input?.click()">
          <svg viewBox="0 0 24 24" aria-hidden="true"><path d="M12 5v14M5 12h14" /></svg>
          <span>{{ state.busy ? 'Đang tải lên...' : 'Thêm ảnh' }}</span>
          <small>Chọn được nhiều ảnh</small>
        </button>
      </li>
    </ul>
    <p v-if="!roomTypeId && count()" class="form-hint">Ảnh sẽ được tải lên khi bấm "Thêm hạng phòng".</p>
    <input ref="input" type="file" accept="image/jpeg,image/png,image/webp" multiple hidden @change="onFiles">
  </div>
</template>

<style scoped>
.rt-images { display: flex; flex-direction: column; gap: 10px; }
.rt-head { display: flex; flex-wrap: wrap; align-items: baseline; justify-content: space-between; gap: 6px 12px; }
.rt-grid { list-style: none; margin: 0; padding: 0; display: grid; grid-template-columns: repeat(auto-fill, minmax(150px, 1fr)); gap: 12px; }
.rt-item { position: relative; aspect-ratio: 4 / 3; overflow: hidden; border-radius: var(--radius-sm); border: 1px solid var(--border); background: #111; cursor: grab; }
.rt-item.is-dragging { opacity: .45; }
.rt-item img { width: 100%; height: 100%; object-fit: cover; }
.rt-cover { position: absolute; left: 6px; top: 6px; padding: 2px 8px; border-radius: 999px; background: var(--gold); color: var(--espresso); font-size: 11px; font-weight: 700; }
.rt-actions {
  position: absolute; inset: auto 0 0; display: flex; flex-wrap: wrap; gap: 4px; padding: 6px;
  background: linear-gradient(180deg, transparent, rgba(20, 8, 2, .85)); opacity: 0; transition: opacity .15s ease;
}
.rt-item:hover .rt-actions, .rt-item:focus-within .rt-actions { opacity: 1; }
.rt-actions button { padding: 3px 7px; border: 0; border-radius: 5px; background: rgba(255, 255, 255, .16); color: #fff; font: inherit; font-size: 11.5px; cursor: pointer; }
.rt-actions button:hover:not(:disabled) { background: rgba(255, 255, 255, .3); }
.rt-actions button:disabled { opacity: .4; cursor: not-allowed; }
.rt-actions .danger:hover:not(:disabled) { background: #b03a26; }
.rt-add {
  width: 100%; aspect-ratio: 4 / 3; display: flex; flex-direction: column; align-items: center; justify-content: center; gap: 4px;
  border: 1px dashed var(--border-strong); border-radius: var(--radius-sm); background: transparent; color: var(--muted);
  font: inherit; font-size: 13px; cursor: pointer;
}
.rt-add:hover:not(:disabled) { border-color: var(--gold); background: var(--gold-soft); color: var(--text); }
.rt-add svg { width: 22px; height: 22px; fill: none; stroke: currentColor; stroke-width: 1.6; stroke-linecap: round; }
.rt-add small { font-size: 11px; }
@media (hover: none) { .rt-actions { opacity: 1; } }
@media (prefers-reduced-motion: reduce) { .rt-actions { transition: none; } }
</style>
