<script setup>
import { roomImageUrl } from './roomPhotos'

// Ảnh bìa của một hạng phòng; chưa có ảnh thì hiện khung "Ảnh phòng đang cập nhật".
defineProps({
  imageId: { type: Number, default: null },
  name: { type: String, required: true },
  position: { type: String, default: '50% 50%' }
})
</script>

<template>
  <img v-if="imageId" :src="roomImageUrl(imageId)" :alt="`Phòng ${name}`" :style="{ objectPosition: position }" loading="lazy">
  <div v-else class="vt-photo-placeholder">
    <strong>{{ name }}</strong>
    <span>Ảnh phòng đang cập nhật</span>
  </div>
</template>
