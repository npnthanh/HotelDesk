<script setup>
import { computed, nextTick, ref, useAttrs, useId } from 'vue'
import { usePopover } from './usePopover'
import './ui-controls.css'

// Ô chọn thay cho <select>: cùng giao diện ở mọi trình duyệt. Bấm lần 1 mở, lần 2 đóng.
// Bàn phím: ↑/↓ mở và di chuyển, Home/End, gõ chữ cái để nhảy tới mục, Enter/Space chọn, Esc đóng.
defineOptions({ inheritAttrs: false })
const props = defineProps({
  modelValue: { type: null, default: null },
  /** [{ value, label }] */
  options: { type: Array, required: true },
  placeholder: { type: String, default: 'Chọn...' },
  disabled: { type: Boolean, default: false }
})
const emit = defineEmits(['update:modelValue', 'change'])

const attrs = useAttrs()
const rootAttrs = computed(() => ({ class: attrs.class, style: attrs.style }))
const triggerAttrs = computed(() => {
  const { class: _c, style: _s, ...rest } = attrs
  return rest
})

const root = ref()
const pop = ref()
const trigger = ref()
const listId = useId()
const { open, up, portal, popStyle, labelledby, close } = usePopover(root, pop, { matchWidth: true })

const active = ref(-1)
const selectedIndex = computed(() => props.options.findIndex((o) => o.value === props.modelValue))
const current = computed(() => props.options[selectedIndex.value])

async function show() {
  if (props.disabled || open.value) return
  active.value = Math.max(selectedIndex.value, 0)
  open.value = true
  await nextTick()
  scrollToActive()
}
function onClick() {
  if (open.value) close()
  else show()
}

function choose(index) {
  const option = props.options[index]
  if (option && option.value !== props.modelValue) {
    emit('update:modelValue', option.value)
    emit('change', option.value)
  }
  close()
  trigger.value?.focus()
}

function scrollToActive() {
  pop.value?.querySelector('.is-active')?.scrollIntoView({ block: 'nearest' })
}
function moveTo(index) {
  const n = props.options.length
  if (!n) return
  active.value = Math.min(Math.max(index, 0), n - 1)
  nextTick(scrollToActive)
}

function typeahead(char) {
  const n = props.options.length
  const key = char.toLocaleLowerCase('vi')
  for (let step = 1; step <= n; step++) {
    const i = (active.value + step) % n
    if (String(props.options[i].label).toLocaleLowerCase('vi').startsWith(key)) return moveTo(i)
  }
}

function onKeydown(event) {
  const { key } = event
  if (!open.value) {
    if (['ArrowDown', 'ArrowUp', 'Enter', ' '].includes(key)) { event.preventDefault(); show() }
    return
  }
  if (key === 'Tab') return close()
  if (key === 'ArrowDown') moveTo(active.value + 1)
  else if (key === 'ArrowUp') moveTo(active.value - 1)
  else if (key === 'Home') moveTo(0)
  else if (key === 'End') moveTo(props.options.length - 1)
  else if (key === 'Enter' || key === ' ') choose(active.value)
  else if (key === 'Escape') close()
  else if (key.length === 1 && !event.ctrlKey && !event.metaKey && !event.altKey) typeahead(key)
  else return
  event.preventDefault()
}

defineExpose({ show, close, focus: () => trigger.value?.focus() })
</script>

<template>
  <div ref="root" class="ui-ctl ui-select" :class="[rootAttrs.class, { 'is-open': open }]" :style="rootAttrs.style">
    <!-- Enter/Space tự xử lý ở keydown; chặn keyup của Space để nút không bắn thêm một lần click. -->
    <button
      ref="trigger"
      type="button"
      class="ui-trigger"
      role="combobox"
      aria-haspopup="listbox"
      :aria-expanded="open"
      :aria-controls="open ? listId : undefined"
      :aria-activedescendant="open && active >= 0 ? `${listId}-${active}` : undefined"
      :aria-labelledby="labelledby"
      :disabled="disabled"
      v-bind="triggerAttrs"
      @click="onClick"
      @keydown="onKeydown"
      @keyup.space.prevent
    >
      <span class="ui-trigger__value" :class="{ 'is-placeholder': !current }">{{ current?.label ?? placeholder }}</span>
      <svg class="ui-trigger__icon ui-chevron" viewBox="0 0 16 16" aria-hidden="true"><path d="M4 6l4 4 4-4" /></svg>
    </button>

    <Teleport :to="portal" :disabled="!portal">
    <Transition name="ui-pop">
      <ul
        v-if="open"
        :id="listId"
        ref="pop"
        role="listbox"
        class="ui-pop ui-list"
        :class="{ 'is-up': up }"
        :style="popStyle"
        @mousedown.prevent
      >
        <li
          v-for="(o, i) in options"
          :id="`${listId}-${i}`"
          :key="String(o.value)"
          role="option"
          class="ui-option"
          :class="{ 'is-active': i === active, 'is-selected': i === selectedIndex }"
          :aria-selected="i === selectedIndex"
          @mousemove="active = i"
          @click="choose(i)"
        >
          <span>{{ o.label }}</span>
          <svg v-if="i === selectedIndex" class="ui-check" viewBox="0 0 16 16" aria-hidden="true"><path d="M3.5 8.5l3 3 6-7" /></svg>
        </li>
        <li v-if="!options.length" class="ui-option ui-option--empty" aria-disabled="true">Không có lựa chọn</li>
      </ul>
    </Transition>
    </Teleport>
  </div>
</template>
