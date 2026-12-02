<script setup>
import { computed, nextTick, ref, useAttrs } from 'vue'
import { addDays, formatDate, isoDate } from '../format'
import { usePopover } from './usePopover'
import './ui-controls.css'

// Ô chọn ngày thay cho <input type="date">, giá trị dạng "2026-12-02". Bấm lần 1 mở lịch, lần 2 đóng.
// Bàn phím trong lịch: mũi tên đổi ngày, Home/End đầu/cuối tuần, PageUp/PageDown đổi tháng (Shift: đổi năm), Esc đóng.
defineOptions({ inheritAttrs: false })
const props = defineProps({
  modelValue: { type: String, default: '' },
  min: { type: String, default: '' },
  max: { type: String, default: '' },
  /** Tô khoảng lưu trú trên lịch (ngày nhận → ngày trả). */
  rangeStart: { type: String, default: '' },
  rangeEnd: { type: String, default: '' },
  placeholder: { type: String, default: 'dd/mm/yyyy' },
  disabled: { type: Boolean, default: false }
})
const emit = defineEmits(['update:modelValue', 'change'])

const attrs = useAttrs()
const rootAttrs = computed(() => ({ class: attrs.class, style: attrs.style }))
const triggerAttrs = computed(() => {
  const { class: _c, style: _s, ...rest } = attrs
  return rest
})

const WEEKDAYS = ['T2', 'T3', 'T4', 'T5', 'T6', 'T7', 'CN']
const pad = (n) => String(n).padStart(2, '0')
const toIso = (date) => `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}`
const parts = (iso) => iso.split('-').map(Number)

const root = ref()
const pop = ref()
const trigger = ref()
const grid = ref()
const { open, up, portal, popStyle, labelledby, close } = usePopover(root, pop)

const view = ref({ y: 0, m: 0 }) // tháng đang xem, m tính từ 0
const focusDay = ref('')
const today = isoDate()

const outOfRange = (iso) => (!!props.min && iso < props.min) || (!!props.max && iso > props.max)
const clamp = (iso) => (props.min && iso < props.min ? props.min : props.max && iso > props.max ? props.max : iso)

function addMonths(iso, n) {
  const [y, m, d] = parts(iso)
  const last = new Date(y, m - 1 + n + 1, 0).getDate()
  return toIso(new Date(y, m - 1 + n, Math.min(d, last)))
}

const title = computed(() => `Tháng ${view.value.m + 1}, ${view.value.y}`)
const days = computed(() => {
  const { y, m } = view.value
  const offset = (new Date(y, m, 1).getDay() + 6) % 7 // tuần bắt đầu từ thứ Hai
  const weeks = Math.ceil((offset + new Date(y, m + 1, 0).getDate()) / 7) // chỉ hiện số tuần tháng thực có
  return Array.from({ length: weeks * 7 }, (_, i) => {
    const date = new Date(y, m, 1 - offset + i)
    const iso = toIso(date)
    return {
      iso,
      day: date.getDate(),
      outside: date.getMonth() !== m,
      disabled: outOfRange(iso),
      today: iso === today,
      selected: iso === props.modelValue,
      edge: !!props.rangeStart && !!props.rangeEnd && (iso === props.rangeStart || iso === props.rangeEnd),
      inRange: !!props.rangeStart && !!props.rangeEnd && iso > props.rangeStart && iso < props.rangeEnd
    }
  })
})
const canPrev = computed(() => !props.min || toIso(new Date(view.value.y, view.value.m, 0)) >= props.min)
const canNext = computed(() => !props.max || toIso(new Date(view.value.y, view.value.m + 1, 1)) <= props.max)

async function focusOn(iso) {
  focusDay.value = iso
  const [y, m] = parts(iso)
  view.value = { y, m: m - 1 }
  await nextTick()
  grid.value?.querySelector(`[data-iso="${iso}"]`)?.focus({ preventScroll: true })
}

async function show() {
  if (props.disabled || open.value) return
  open.value = true
  // Chờ một nhịp để min/max mới từ ô cha được áp dụng (ví dụ ngày trả phòng mở ngay sau khi chọn ngày nhận).
  await nextTick()
  focusOn(clamp(props.modelValue || today))
}
function onClick() {
  if (open.value) close()
  else show()
}
function hide() {
  close()
  trigger.value?.focus()
}

function pick(day) {
  if (day.disabled) return
  if (day.iso !== props.modelValue) {
    emit('update:modelValue', day.iso)
    emit('change', day.iso)
  }
  hide()
}

function shiftMonth(n) {
  const { y, m } = view.value
  const date = new Date(y, m + n, 1)
  view.value = { y: date.getFullYear(), m: date.getMonth() }
  focusDay.value = clamp(addMonths(focusDay.value || toIso(date), n))
}

function onGridKeydown(event) {
  const from = focusDay.value
  const [y, m, d] = parts(from)
  const weekday = (new Date(y, m - 1, d).getDay() + 6) % 7
  const moves = {
    ArrowLeft: () => addDays(from, -1),
    ArrowRight: () => addDays(from, 1),
    ArrowUp: () => addDays(from, -7),
    ArrowDown: () => addDays(from, 7),
    Home: () => addDays(from, -weekday),
    End: () => addDays(from, 6 - weekday),
    PageUp: () => addMonths(from, event.shiftKey ? -12 : -1),
    PageDown: () => addMonths(from, event.shiftKey ? 12 : 1)
  }
  if (!moves[event.key]) return
  event.preventDefault()
  focusOn(clamp(moves[event.key]()))
}

function onTriggerKeydown(event) {
  if (!open.value && event.key === 'ArrowDown') {
    event.preventDefault()
    show()
  }
}

defineExpose({ show, close, focus: () => trigger.value?.focus() })
</script>

<template>
  <div ref="root" class="ui-ctl ui-date" :class="[rootAttrs.class, { 'is-open': open }]" :style="rootAttrs.style">
    <button
      ref="trigger"
      type="button"
      class="ui-trigger"
      aria-haspopup="dialog"
      :aria-expanded="open"
      :aria-labelledby="labelledby"
      :disabled="disabled"
      v-bind="triggerAttrs"
      @click="onClick"
      @keydown="onTriggerKeydown"
    >
      <span class="ui-trigger__value" :class="{ 'is-placeholder': !modelValue }">{{ modelValue ? formatDate(modelValue) : placeholder }}</span>
      <svg class="ui-trigger__icon" viewBox="0 0 16 16" aria-hidden="true">
        <rect x="2.5" y="3.5" width="11" height="10" rx="1" /><path d="M2.5 6.5h11M5.5 2v3M10.5 2v3" />
      </svg>
    </button>

    <Teleport :to="portal" :disabled="!portal">
    <Transition name="ui-pop">
      <div
        v-if="open"
        ref="pop"
        class="ui-pop ui-cal"
        :class="{ 'is-up': up }"
        :style="popStyle"
        role="dialog"
        aria-label="Chọn ngày"
        @keydown.esc.stop.prevent="hide"
      >
        <div class="ui-cal__head">
          <button type="button" class="ui-cal__nav" :disabled="!canPrev" aria-label="Tháng trước" @click="shiftMonth(-1)">
            <svg viewBox="0 0 16 16" aria-hidden="true"><path d="M10 4L6 8l4 4" /></svg>
          </button>
          <span class="ui-cal__title" aria-live="polite">{{ title }}</span>
          <button type="button" class="ui-cal__nav" :disabled="!canNext" aria-label="Tháng sau" @click="shiftMonth(1)">
            <svg viewBox="0 0 16 16" aria-hidden="true"><path d="M6 4l4 4-4 4" /></svg>
          </button>
        </div>

        <div ref="grid" class="ui-cal__grid" role="grid" :aria-label="title" @keydown="onGridKeydown">
          <span v-for="w in WEEKDAYS" :key="w" class="ui-cal__weekday" role="columnheader">{{ w }}</span>
          <button
            v-for="d in days"
            :key="d.iso"
            type="button"
            class="ui-day"
            :class="{ 'is-outside': d.outside, 'is-today': d.today, 'is-selected': d.selected, 'is-edge': d.edge, 'is-range': d.inRange }"
            :data-iso="d.iso"
            :tabindex="d.iso === focusDay ? 0 : -1"
            :aria-disabled="d.disabled || undefined"
            :aria-pressed="d.selected"
            :aria-label="formatDate(d.iso)"
            @click="pick(d)"
          >{{ d.day }}</button>
        </div>

        <div class="ui-cal__foot">
          <button type="button" class="ui-cal__today" :disabled="outOfRange(today)" @click="pick({ iso: today, disabled: outOfRange(today) })">Hôm nay</button>
        </div>
      </div>
    </Transition>
    </Teleport>
  </div>
</template>
