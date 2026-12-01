<script setup>
import { computed, ref, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { useGuestStore } from '../stores/guest'
import { hotel } from './hotel'
import { dismissNotice, notice, notify } from './notice'
import './site.css'

const guest = useGuestStore()
const route = useRoute()
const router = useRouter()
const menuOpen = ref(false)

// meta.header: 'overlay' (đè lên ảnh hero), 'solid' (mặc định) hoặc 'none' (trang đăng nhập/đăng ký).
const headerMode = computed(() => route.meta.header ?? 'solid')
const slimFooter = computed(() => route.meta.footer === 'slim')
const showFooter = computed(() => route.meta.footer !== 'none')

const firstName = computed(() => guest.profile?.fullName?.split(' ').slice(-1)[0] ?? '')

watch(() => route.fullPath, () => (menuOpen.value = false))

function logout() {
  guest.logout()
  notify('Bạn đã đăng xuất.')
  router.push('/')
}

const toTop = () => window.scrollTo({ top: 0, behavior: 'smooth' })
</script>

<template>
  <div class="vt">
    <header v-if="headerMode !== 'none'" class="vt-header" :class="{ 'vt-header--overlay': headerMode === 'overlay', 'is-open': menuOpen }">
      <div class="vt-header__inner">
        <RouterLink to="/" class="vt-logo" aria-label="Trang chủ Khách sạn Việt Thành">
          <small>Khách sạn</small>
          <span>{{ hotel.shortName }}</span>
        </RouterLink>
        <button type="button" class="vt-icon-btn vt-menu-btn" :aria-expanded="menuOpen" aria-label="Mở menu" @click="menuOpen = !menuOpen">
          <svg aria-hidden="true" width="24" height="24" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.5"><path d="M3 7h18M3 12h18M3 17h18" /></svg>
        </button>
        <nav class="vt-nav" aria-label="Điều hướng chính">
          <RouterLink :to="{ path: '/', hash: '#rooms' }">Phòng nghỉ</RouterLink>
          <RouterLink :to="{ path: '/', hash: '#experience' }">Trải nghiệm</RouterLink>
          <RouterLink :to="{ path: '/', hash: '#gallery' }">Thư viện</RouterLink>
          <RouterLink :to="{ path: '/', hash: '#contact' }">Liên hệ</RouterLink>
          <RouterLink v-if="guest.isLoggedIn" to="/my-bookings" :class="{ 'is-active': route.path === '/my-bookings' }">Lịch sử đặt phòng</RouterLink>
        </nav>
        <div class="vt-account">
          <template v-if="guest.isLoggedIn">
            <span class="vt-muted">Xin chào, <span style="color: var(--ink); font-weight: 400">{{ firstName }}</span></span>
            <button type="button" class="vt-link" @click="logout">Đăng xuất</button>
          </template>
          <RouterLink v-else :to="{ path: '/login', query: route.path === '/' ? {} : { redirect: route.fullPath } }" class="vt-link">Đăng nhập</RouterLink>
          <RouterLink to="/book" class="vt-btn vt-btn--outline vt-btn--sm">Đặt phòng</RouterLink>
        </div>
      </div>
    </header>

    <main>
      <RouterView />
    </main>

    <footer v-if="showFooter && slimFooter" class="vt-footer vt-footer--slim">
      <div class="vt-container vt-footer__bottom">
        <span>© {{ new Date().getFullYear() }} {{ hotel.name }} · {{ hotel.city }}</span>
        <span v-if="hotel.phone || hotel.email">Cần hỗ trợ? {{ [hotel.phone, hotel.email].filter(Boolean).join(' · ') }}</span>
      </div>
    </footer>
    <footer v-else-if="showFooter" class="vt-footer">
      <div class="vt-container">
        <div class="vt-footer__cols">
          <div class="vt-footer__col" style="flex: 1 1 280px; gap: 18px">
            <RouterLink to="/" class="vt-logo"><small>Khách sạn</small><span style="font-size: 34px">{{ hotel.shortName }}</span></RouterLink>
            <span class="vt-muted">{{ hotel.address ?? hotel.city }}</span>
          </div>
          <div v-if="hotel.phone || hotel.email" class="vt-footer__col" style="flex: 0 1 220px">
            <span class="vt-eyebrow" style="letter-spacing: 0.12em; margin-bottom: 6px">Liên hệ</span>
            <a v-if="hotel.phone" :href="`tel:${hotel.phone.replace(/\s/g, '')}`">{{ hotel.phone }}</a>
            <a v-if="hotel.email" :href="`mailto:${hotel.email}`">{{ hotel.email }}</a>
          </div>
          <div class="vt-footer__col" style="flex: 0 1 180px">
            <span class="vt-eyebrow" style="letter-spacing: 0.12em; margin-bottom: 6px">Khám phá</span>
            <RouterLink :to="{ path: '/', hash: '#rooms' }">Phòng nghỉ</RouterLink>
            <RouterLink :to="{ path: '/', hash: '#experience' }">Trải nghiệm</RouterLink>
            <RouterLink :to="{ path: '/', hash: '#gallery' }">Thư viện ảnh</RouterLink>
            <RouterLink :to="{ path: '/', hash: '#contact' }">Liên hệ</RouterLink>
          </div>
          <div class="vt-footer__col" style="flex: 0 1 180px">
            <span class="vt-eyebrow" style="letter-spacing: 0.12em; margin-bottom: 6px">Đặt phòng</span>
            <RouterLink to="/book">Tìm phòng trống</RouterLink>
            <RouterLink to="/my-bookings">Lịch sử đặt phòng</RouterLink>
            <a v-for="s in hotel.social" :key="s.url" :href="s.url" target="_blank" rel="noopener">{{ s.label }}</a>
          </div>
        </div>
        <div class="vt-footer__bottom">
          <span>© {{ new Date().getFullYear() }} {{ hotel.name }}. Bảo lưu mọi quyền.</span>
          <a href="#top" style="text-decoration: none" @click.prevent="toTop">Lên đầu trang ↑</a>
        </div>
      </div>
    </footer>

    <Transition name="vt-toast">
      <div v-if="notice.message" :key="notice.id" class="vt-toast" :class="`vt-toast--${notice.type}`" role="status" aria-live="polite">
        <span style="flex: 1">{{ notice.message }}</span>
        <button type="button" class="vt-icon-btn" style="min-width: 28px; min-height: 28px; margin: -4px -6px 0 0" aria-label="Đóng thông báo" @click="dismissNotice">✕</button>
      </div>
    </Transition>
  </div>
</template>
