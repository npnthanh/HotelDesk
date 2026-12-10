<script setup>
import { computed, onMounted, ref, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { useAuthStore } from '../stores/auth'
import { useInboxStore } from '../stores/inbox'
// CSS quản trị chỉ nạp ở khu vực /admin; trang khách dùng site/site.css (xem router.js).
import '../styles.css'

const auth = useAuthStore()
const inbox = useInboxStore()
const route = useRoute()
const router = useRouter()
const menuOpen = ref(false)

// Icon nét mảnh 24×24 (đường dẫn SVG), vẽ bằng currentColor.
const icons = {
  dashboard: 'M4 13h6V4H4zM14 20h6v-9h-6zM14 4h6v4h-6zM4 20h6v-3H4z',
  rooms: 'M3 21V8l9-5 9 5v13M9 21v-6h6v6M3 21h18',
  bookings: 'M4 6h16v14H4zM4 10h16M9 3v4M15 3v4M8 14h3M8 17h6',
  customers: 'M16 19v-1a4 4 0 0 0-4-4H7a4 4 0 0 0-4 4v1M9.5 10a3 3 0 1 0 0-6 3 3 0 0 0 0 6M21 19v-1a4 4 0 0 0-3-3.9M16 4.1a3 3 0 0 1 0 5.8',
  messages: 'M4 5h16v11H8l-4 4zM8 9h8M8 12h5',
  roomTypes: 'M3 18v-6a2 2 0 0 1 2-2h14a2 2 0 0 1 2 2v6M3 18h18M3 21v-3M21 21v-3M6 10V7a2 2 0 0 1 2-2h8a2 2 0 0 1 2 2v3',
  services: 'M5 12h14M12 5v14M4 4h4v4H4zM16 16h4v4h-4z',
  revenue: 'M4 20V10M10 20V4M16 20v-7M22 20H2',
  users: 'M12 12a4 4 0 1 0 0-8 4 4 0 0 0 0 8M4 21a8 8 0 0 1 16 0M19 8l1.5 1.5L23 7',
  logout: 'M15 4h4v16h-4M10 8l-4 4 4 4M6 12h10',
  menu: 'M4 7h16M4 12h16M4 17h16'
}

const menu = [
  { to: '/admin', label: 'Tổng quan', icon: 'dashboard' },
  { to: '/admin/rooms', label: 'Sơ đồ phòng', icon: 'rooms' },
  { to: '/admin/bookings', label: 'Đặt phòng', icon: 'bookings' },
  { to: '/admin/customers', label: 'Khách hàng', icon: 'customers' },
  { to: '/admin/messages', label: 'Liên hệ', icon: 'messages', badge: true }
]
const adminMenu = [
  { to: '/admin/room-types', label: 'Hạng phòng & giá', icon: 'roomTypes' },
  { to: '/admin/services', label: 'Dịch vụ', icon: 'services' },
  { to: '/admin/revenue', label: 'Doanh thu', icon: 'revenue' },
  { to: '/admin/users', label: 'Tài khoản', icon: 'users' }
]

const isActive = (to) => (to === '/admin' ? route.path === '/admin' : route.path.startsWith(to))
const current = computed(() => [...menu, ...adminMenu].find((m) => isActive(m.to)))
const initials = computed(() => (auth.user?.fullName ?? '?').split(' ').filter(Boolean).slice(-2).map((w) => w[0]).join('').toUpperCase())
const today = new Intl.DateTimeFormat('vi-VN', { weekday: 'long', day: '2-digit', month: '2-digit', year: 'numeric' }).format(new Date())

function logout() {
  auth.logout()
  router.push('/admin/login')
}

onMounted(() => {
  document.title = 'HotelDesk – Quản trị'
  inbox.refresh()
})
watch(() => route.path, () => {
  inbox.refresh()
  menuOpen.value = false
})
</script>

<template>
  <div class="shell" :class="{ 'menu-open': menuOpen }">
    <aside class="sidebar" aria-label="Menu quản trị">
      <RouterLink to="/admin" class="brand">
        <span class="brand-mark" aria-hidden="true">VT</span>
        <span class="brand-text"><strong>Việt Thành</strong><small>HotelDesk</small></span>
      </RouterLink>

      <nav class="nav">
        <div class="nav-section">Vận hành</div>
        <RouterLink v-for="item in menu" :key="item.to" :to="item.to" class="nav-link" :class="{ active: isActive(item.to) }" :aria-current="isActive(item.to) ? 'page' : undefined">
          <svg class="nav-icon" viewBox="0 0 24 24" aria-hidden="true"><path :d="icons[item.icon]" /></svg>
          <span class="nav-label">{{ item.label }}</span>
          <span v-if="item.badge && inbox.unread" class="nav-count" :aria-label="`${inbox.unread} tin chưa đọc`">{{ inbox.unread }}</span>
        </RouterLink>
        <template v-if="auth.isAdmin">
          <div class="nav-section">Quản trị</div>
          <RouterLink v-for="item in adminMenu" :key="item.to" :to="item.to" class="nav-link" :class="{ active: isActive(item.to) }" :aria-current="isActive(item.to) ? 'page' : undefined">
            <svg class="nav-icon" viewBox="0 0 24 24" aria-hidden="true"><path :d="icons[item.icon]" /></svg>
            <span class="nav-label">{{ item.label }}</span>
          </RouterLink>
        </template>
      </nav>


      <div class="user">
        <span class="avatar" aria-hidden="true">{{ initials }}</span>
        <div class="user-info">
          <div class="user-name">{{ auth.user?.fullName }}</div>
          <div class="user-role">{{ auth.isAdmin ? 'Quản trị viên' : 'Lễ tân' }}</div>
        </div>
        <button class="logout" type="button" aria-label="Đăng xuất" title="Đăng xuất" @click="logout">
          <svg viewBox="0 0 24 24" aria-hidden="true"><path :d="icons.logout" /></svg>
        </button>
      </div>
    </aside>
    <div class="backdrop" aria-hidden="true" @click="menuOpen = false"></div>

    <div class="main">
      <header class="topbar">
        <button class="menu-btn" type="button" :aria-expanded="menuOpen" aria-label="Mở menu" @click="menuOpen = !menuOpen">
          <svg viewBox="0 0 24 24" aria-hidden="true"><path :d="icons.menu" /></svg>
        </button>
        <span class="crumb">{{ current?.label ?? 'Quản trị' }}</span>
        <span class="spacer" />
        <span class="today">{{ today }}</span>
      </header>
      <main class="content">
        <RouterView />
      </main>
    </div>
  </div>
</template>

<style scoped>
.sidebar {
  position: sticky; top: 0; height: 100vh; width: 248px; flex: none;
  display: flex; flex-direction: column; gap: 4px; padding: 20px 14px 16px;
  background: linear-gradient(180deg, #2b1103 0%, #220d02 100%); color: #dcc69c;
  border-right: 1px solid #3d1d0a; overflow-y: auto;
}
.brand { display: flex; align-items: center; gap: 12px; padding: 4px 10px 22px; margin-bottom: 6px; border-bottom: 1px solid rgba(220, 198, 156, .14); color: #f6efe4; }
.brand:hover { color: #fff; }
.brand-mark {
  display: grid; place-items: center; width: 38px; height: 38px; flex: none; border-radius: 9px;
  border: 1px solid rgba(201, 169, 110, .55); color: #c9a96e; font-family: var(--serif); font-size: 15px; letter-spacing: .04em;
}
.brand-text { display: flex; flex-direction: column; line-height: 1.15; }
.brand-text strong { font-family: var(--serif); font-weight: 500; font-size: 19px; }
.brand-text small { font-size: 11px; letter-spacing: .14em; text-transform: uppercase; color: #a8916b; }

.nav { display: flex; flex-direction: column; gap: 2px; }
.nav-section { margin: 16px 12px 6px; font-size: 10.5px; font-weight: 600; letter-spacing: .14em; text-transform: uppercase; color: #8f7a5c; }
.nav-link {
  position: relative; display: flex; align-items: center; gap: 12px; padding: 9px 12px; border-radius: 8px;
  color: #d8c3a0; font-size: 14px; transition: background-color .15s ease, color .15s ease;
}
.nav-link:hover { background: rgba(220, 198, 156, .08); color: #f6efe4; }
.nav-link.active { background: rgba(201, 169, 110, .16); color: #fff; }
.nav-link.active::before { content: ""; position: absolute; left: -14px; top: 8px; bottom: 8px; width: 3px; border-radius: 0 3px 3px 0; background: #c9a96e; }
.nav-icon { width: 19px; height: 19px; flex: none; fill: none; stroke: currentColor; stroke-width: 1.5; stroke-linecap: round; stroke-linejoin: round; opacity: .9; }
.nav-link.active .nav-icon { color: #e3c48a; opacity: 1; }
.nav-label { flex: 1; }
.nav-count { min-width: 22px; padding: 0 7px; border-radius: 999px; background: #c9a96e; color: #2b1103; font-size: 12px; font-weight: 700; line-height: 20px; text-align: center; }

.user { display: flex; align-items: center; gap: 10px; margin-top: auto; padding: 14px 8px 2px; border-top: 1px solid rgba(220, 198, 156, .14); }
.avatar { display: grid; place-items: center; width: 36px; height: 36px; flex: none; border-radius: 50%; background: #c9a96e; color: #2b1103; font-weight: 700; font-size: 13px; }
.user-info { flex: 1; min-width: 0; }
.user-name { color: #f6efe4; font-weight: 500; font-size: 13.5px; white-space: nowrap; overflow: hidden; text-overflow: ellipsis; }
.user-role { color: #a8916b; font-size: 12px; }
.logout { display: grid; place-items: center; width: 36px; height: 36px; border: 0; border-radius: 8px; background: transparent; color: #a8916b; cursor: pointer; }
.logout:hover { background: rgba(220, 198, 156, .1); color: #f6efe4; }
.logout svg, .menu-btn svg { width: 19px; height: 19px; fill: none; stroke: currentColor; stroke-width: 1.6; stroke-linecap: round; stroke-linejoin: round; }

.main { flex: 1; min-width: 0; display: flex; flex-direction: column; }
.topbar {
  position: sticky; top: 0; z-index: 30; display: flex; align-items: center; gap: 12px;
  height: 56px; padding: 0 36px; background: rgba(246, 242, 236, .88); backdrop-filter: blur(8px);
  border-bottom: 1px solid var(--border);
}
.crumb { font-size: 13px; font-weight: 500; color: var(--muted); }
.today { font-size: 13px; color: var(--muted); }
.today::first-letter { text-transform: uppercase; }
.menu-btn { display: none; place-items: center; width: 40px; height: 40px; margin-left: -8px; border: 0; border-radius: 8px; background: transparent; color: var(--text); cursor: pointer; }
.backdrop { display: none; }

@media (max-width: 900px) {
  .sidebar { position: fixed; z-index: 50; left: 0; transform: translateX(-100%); transition: transform .25s ease; box-shadow: var(--shadow-lg); }
  .menu-open .sidebar { transform: none; }
  .menu-open .backdrop { display: block; position: fixed; inset: 0; z-index: 40; background: rgba(20, 8, 2, .45); }
  .menu-btn { display: grid; }
  .topbar { padding: 0 16px; }
  .today { display: none; }
}
@media (prefers-reduced-motion: reduce) { .sidebar, .nav-link { transition: none; } }
</style>
