<script setup>
import { computed, reactive, watch } from 'vue'
import { addDays, isoDate, nightsBetween } from '../format'

// Thanh chọn ngày / số khách / hạng phòng. Dùng ở hero trang chủ và đầu trang /book.
const props = defineProps({
  initial: { type: Object, default: () => ({}) },
  roomTypes: { type: Array, default: () => [] },
  busy: { type: Boolean, default: false },
  label: { type: String, default: 'Kiểm tra phòng trống' }
})
const emit = defineEmits(['submit'])

const form = reactive({
  checkIn: props.initial.checkIn || isoDate(),
  checkOut: props.initial.checkOut || isoDate(1),
  guests: Number(props.initial.guests) || 2,
  roomTypeId: props.initial.roomTypeId ? Number(props.initial.roomTypeId) : ''
})

// Đổi ngày nhận phòng sau ngày trả thì đẩy ngày trả lên 1 đêm sau, đỡ phải sửa hai ô.
watch(() => form.checkIn, (value) => {
  if (value && form.checkOut <= value) form.checkOut = addDays(value, 1)
})

const nights = computed(() => nightsBetween(form.checkIn, form.checkOut))
const maxGuests = computed(() => Math.max(4, ...props.roomTypes.map((t) => t.capacity)))

function submit() {
  emit('submit', { ...form, roomTypeId: form.roomTypeId || undefined })
}
</script>

<template>
  <form class="vt-bookbar" aria-label="Tìm phòng trống" @submit.prevent="submit">
    <label class="vt-field">Nhận phòng
      <input v-model="form.checkIn" type="date" :min="isoDate()" required>
    </label>
    <label class="vt-field">Trả phòng
      <input v-model="form.checkOut" type="date" :min="form.checkIn" required>
    </label>
    <label class="vt-field" style="flex-basis: 130px">Số khách
      <select v-model.number="form.guests">
        <option v-for="n in maxGuests" :key="n" :value="n">{{ n }} khách</option>
      </select>
    </label>
    <label class="vt-field" style="border-right: 0">Hạng phòng
      <select v-model="form.roomTypeId">
        <option value="">Tất cả hạng phòng</option>
        <option v-for="t in roomTypes" :key="t.id" :value="t.id">{{ t.name }}</option>
      </select>
    </label>
    <button type="submit" class="vt-btn vt-btn--gold" :disabled="busy || nights <= 0">
      {{ nights > 0 ? label : 'Ngày chưa hợp lệ' }}
    </button>
  </form>
</template>
