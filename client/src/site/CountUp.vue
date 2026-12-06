<script setup>
import { onBeforeUnmount, onMounted, ref, watch } from 'vue'
import { countTo, reducedMotion } from './motion'

// Số chạy từ 0 lên khi cuộn tới. Số liệu tải sau (từ API) vẫn chạy nếu đã ở trong màn hình.
const props = defineProps({ value: { type: Number, required: true } })
const shown = ref(reducedMotion ? props.value : 0)
const el = ref()
let visible = false
let observer

const run = () => countTo(props.value, (v) => (shown.value = v))

onMounted(() => {
  if (reducedMotion) return
  observer = new IntersectionObserver(([e]) => {
    if (!e.isIntersecting) return
    visible = true
    run()
    observer.disconnect()
  }, { threshold: 0.6 })
  observer.observe(el.value)
})
watch(() => props.value, (v) => {
  if (reducedMotion) shown.value = v
  else if (visible) run()
})
onBeforeUnmount(() => observer?.disconnect())
</script>

<template>
  <span ref="el">{{ shown }}</span>
</template>
