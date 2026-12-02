<script setup>
import { computed, reactive, ref, watch } from 'vue'
import { addDays, isoDate, nightsBetween } from '../format'
import UiDatePicker from '../components/UiDatePicker.vue'
import UiSelect from '../components/UiSelect.vue'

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
const guestOptions = computed(() => Array.from({ length: maxGuests.value }, (_, i) => ({ value: i + 1, label: `${i + 1} khách` })))
const roomTypeOptions = computed(() => [{ value: '', label: 'Tất cả hạng phòng' }, ...props.roomTypes.map((t) => ({ value: t.id, label: t.name }))])

// Chọn xong ngày nhận phòng thì mở luôn lịch ngày trả phòng.
const checkOutPicker = ref()

function submit() {
  emit('submit', { ...form, roomTypeId: form.roomTypeId || undefined })
}
</script>

<template>
  <form class="vt-bookbar" aria-label="Tìm phòng trống" @submit.prevent="submit">
    <label class="vt-field">Nhận phòng
      <UiDatePicker v-model="form.checkIn" :min="isoDate()" :range-start="form.checkIn" :range-end="form.checkOut" @change="checkOutPicker?.show()" />
    </label>
    <label class="vt-field">Trả phòng
      <UiDatePicker ref="checkOutPicker" v-model="form.checkOut" :min="addDays(form.checkIn, 1)" :range-start="form.checkIn" :range-end="form.checkOut" />
    </label>
    <label class="vt-field" style="flex-basis: 130px">Số khách
      <UiSelect v-model="form.guests" :options="guestOptions" />
    </label>
    <label class="vt-field" style="border-right: 0">Hạng phòng
      <UiSelect v-model="form.roomTypeId" :options="roomTypeOptions" />
    </label>
    <button type="submit" class="vt-btn vt-btn--gold" :disabled="busy || nights <= 0">
      {{ nights > 0 ? label : 'Ngày chưa hợp lệ' }}
    </button>
  </form>
</template>
