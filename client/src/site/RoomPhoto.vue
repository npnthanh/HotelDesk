<script setup>
import { computed } from 'vue'
import { roomImage } from './hotel'

const props = defineProps({ name: { type: String, required: true }, position: { type: String, default: '50% 50%' } })
const src = computed(() => roomImage(props.name))
</script>

<template>
  <img v-if="src" :src="src" :alt="`Phòng ${name}`" :style="{ objectPosition: position }" loading="lazy">
  <div v-else class="vt-photo-placeholder">
    <strong>{{ name }}</strong>
    <span>Ảnh phòng đang cập nhật</span>
  </div>
</template>
