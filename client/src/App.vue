<script setup>
import { computed } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { useAuthStore } from './stores/auth'

const auth = useAuthStore()
const route = useRoute()
const router = useRouter()
const showShell = computed(() => !route.meta.public)

const menu = [
  { to: '/', label: 'Tổng quan' },
  { to: '/rooms', label: 'Sơ đồ phòng' },
  { to: '/bookings', label: 'Đặt phòng' },
  { to: '/customers', label: 'Khách hàng' }
]

function logout() {
  auth.logout()
  router.push('/login')
}
</script>

<template>
  <div v-if="showShell" class="shell">
    <aside class="sidebar">
      <div class="brand">HotelDesk</div>
      <nav>
        <RouterLink v-for="item in menu" :key="item.to" :to="item.to" class="nav-link"
                    :class="{ active: item.to === '/' ? route.path === '/' : route.path.startsWith(item.to) }">
          {{ item.label }}
        </RouterLink>
      </nav>
      <div class="user">
        <div class="user-name">{{ auth.user?.fullName }}</div>
        <div class="muted">{{ auth.isAdmin ? 'Quản trị viên' : 'Lễ tân' }}</div>
        <button class="btn btn-ghost" @click="logout">Đăng xuất</button>
      </div>
    </aside>
    <main class="content">
      <RouterView />
    </main>
  </div>
  <RouterView v-else />
</template>
