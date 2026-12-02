<script setup>
import { onMounted, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { useAuthStore } from '../stores/auth'
import { useInboxStore } from '../stores/inbox'
// CSS quản trị chỉ nạp ở khu vực /admin; trang khách dùng site/site.css (xem router.js).
import '../styles.css'

const auth = useAuthStore()
const inbox = useInboxStore()
const route = useRoute()
const router = useRouter()

const menu = [
  { to: '/admin', label: 'Tổng quan' },
  { to: '/admin/rooms', label: 'Sơ đồ phòng' },
  { to: '/admin/bookings', label: 'Đặt phòng' },
  { to: '/admin/customers', label: 'Khách hàng' },
  { to: '/admin/messages', label: 'Liên hệ', badge: true }
]
const adminMenu = [
  { to: '/admin/room-types', label: 'Hạng phòng & giá' },
  { to: '/admin/services', label: 'Dịch vụ' },
  { to: '/admin/revenue', label: 'Doanh thu' },
  { to: '/admin/users', label: 'Tài khoản' }
]

const isActive = (to) => (to === '/admin' ? route.path === '/admin' : route.path.startsWith(to))

function logout() {
  auth.logout()
  router.push('/admin/login')
}

onMounted(() => {
  document.title = 'HotelDesk – Quản trị'
  inbox.refresh()
})
watch(() => route.path, inbox.refresh)
</script>

<template>
  <div class="shell">
    <aside class="sidebar">
      <div class="brand">HotelDesk</div>
      <nav>
        <RouterLink v-for="item in menu" :key="item.to" :to="item.to" class="nav-link" :class="{ active: isActive(item.to) }">
          {{ item.label }}
          <span v-if="item.badge && inbox.unread" class="nav-count">{{ inbox.unread }}</span>
        </RouterLink>
        <template v-if="auth.isAdmin">
          <div class="nav-section">Quản trị</div>
          <RouterLink v-for="item in adminMenu" :key="item.to" :to="item.to" class="nav-link" :class="{ active: isActive(item.to) }">{{ item.label }}</RouterLink>
        </template>
      </nav>
      <a href="/" target="_blank" rel="noopener" class="nav-link site-link">Xem trang khách sạn ↗</a>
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
</template>

<style scoped>
.nav-link { display: flex; justify-content: space-between; align-items: center; }
.nav-count { background: #f59e0b; color: #111827; border-radius: 999px; font-size: 12px; font-weight: 700; padding: 0 7px; line-height: 20px; }
.nav-section { margin: 18px 12px 6px; font-size: 11px; letter-spacing: .08em; text-transform: uppercase; color: #64748b; }
.site-link { margin-top: 16px; font-size: 13px; color: #94a3b8; }
</style>
