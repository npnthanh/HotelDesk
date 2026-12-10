<script setup>
import { computed, onBeforeUnmount, onMounted, ref, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { useGuestStore } from '../stores/guest'
import { hotel } from './hotel'
import { smoothScrollTo, smoothScrollToHash } from './smoothScroll'
import { notify } from './notice'
import IntroCurtain from './IntroCurtain.vue'
import LuxCursor from './LuxCursor.vue'
import SiteToast from './SiteToast.vue'
import { vParallax, vReveal } from './motion'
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

// Header dính ở đầu trang: khi đã cuộn khỏi ảnh hero thì đổi sang nền đậm, nếu không chữ sáng sẽ chìm trên các mục nền kem.
// Thanh vàng mảnh dưới header cho biết đã đọc tới đâu.
const scrolled = ref(false)
const header = ref()
function onScroll() {
  scrolled.value = window.scrollY > 40
  const max = document.documentElement.scrollHeight - window.innerHeight
  header.value?.style.setProperty('--progress', max > 0 ? (window.scrollY / max).toFixed(4) : '0')
}
onMounted(() => {
  onScroll()
  window.addEventListener('scroll', onScroll, { passive: true })
})
onBeforeUnmount(() => {
  window.removeEventListener('scroll', onScroll)
  document.documentElement.style.overflow = ''
})

// Menu điện thoại phủ kín màn hình: khóa cuộn trang phía sau khi đang mở.
watch(menuOpen, (open) => (document.documentElement.style.overflow = open ? 'hidden' : ''))

function logout() {
  guest.logout()
  notify('Hẹn gặp lại bạn trong kỳ nghỉ tới.', { type: 'info', title: 'Đã đăng xuất' })
  router.push('/')
}

const toTop = () => smoothScrollTo(0)

// Bấm link trỏ đúng vào chỗ đang xem (ví dụ bấm lại "Phòng nghỉ", hoặc logo khi đang ở trang chủ):
// router không chuyển trang nên không cuộn; tự trượt tới mục đó / về đầu trang.
function onNavClick(to) {
  if (router.resolve(to).fullPath !== route.fullPath) return
  const hash = typeof to === 'string' ? '' : to.hash
  if (hash) smoothScrollToHash(hash)
  else smoothScrollTo(0)
}
</script>

<template>
  <div class="vt">
    <IntroCurtain />
    <LuxCursor />
    <header v-if="headerMode !== 'none'" ref="header" class="vt-header" :class="{ 'vt-header--overlay': headerMode === 'overlay', 'is-open': menuOpen, 'is-scrolled': scrolled }">
      <div class="vt-header__inner">
        <RouterLink to="/" class="vt-logo" aria-label="Trang chủ Khách sạn Việt Thành" @click="onNavClick('/')">
          <small>Khách sạn</small>
          <span>{{ hotel.shortName }}</span>
        </RouterLink>
        <button type="button" class="vt-icon-btn vt-menu-btn" :class="{ 'is-open': menuOpen }" :aria-expanded="menuOpen" :aria-label="menuOpen ? 'Đóng menu' : 'Mở menu'" @click="menuOpen = !menuOpen">
          <span class="vt-burger" aria-hidden="true"><i></i><i></i><i></i></span>
        </button>
        <nav class="vt-nav" aria-label="Điều hướng chính">
          <RouterLink :to="{ path: '/', hash: '#rooms' }" @click="onNavClick({ path: '/', hash: '#rooms' })">Phòng nghỉ</RouterLink>
          <RouterLink :to="{ path: '/', hash: '#experience' }" @click="onNavClick({ path: '/', hash: '#experience' })">Trải nghiệm</RouterLink>
          <RouterLink :to="{ path: '/', hash: '#gallery' }" @click="onNavClick({ path: '/', hash: '#gallery' })">Thư viện</RouterLink>
          <RouterLink :to="{ path: '/', hash: '#contact' }" @click="onNavClick({ path: '/', hash: '#contact' })">Liên hệ</RouterLink>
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
      <span class="vt-header__progress" aria-hidden="true"></span>
    </header>

    <main>
      <!-- Chuyển trang: trang cũ mờ đi rồi trang mới hiện lên. Khóa theo path để đổi #mục không dựng lại trang. -->
      <RouterView v-slot="{ Component, route: r }">
        <Transition name="vt-page" mode="out-in">
          <component :is="Component" :key="r.path" />
        </Transition>
      </RouterView>
    </main>

    <footer v-if="showFooter && slimFooter" class="vt-footer vt-footer--slim">
      <div class="vt-container vt-footer__bottom">
        <span>© {{ new Date().getFullYear() }} {{ hotel.name }} · {{ hotel.city }}</span>
        <span v-if="hotel.phone || hotel.email">Cần hỗ trợ? {{ [hotel.phone, hotel.email].filter(Boolean).join(' · ') }}</span>
      </div>
    </footer>
    <footer v-else-if="showFooter" class="vt-footer">
      <!-- Lời mời đặt phòng trên nền ảnh; trang /book đã là nơi đặt phòng nên không lặp lại. -->
      <section v-if="route.path !== '/book'" class="vt-invite" aria-label="Đặt phòng">
        <img v-parallax="0.12" src="/images/pool-sunset.webp" alt="" class="vt-invite__bg" loading="lazy">
        <div class="vt-invite__shade" aria-hidden="true"></div>
        <div class="vt-invite__content">
          <span v-reveal="'up'" class="vt-ornament"><i></i></span>
          <span v-reveal="{ delay: 80 }" class="vt-eyebrow">Đặt phòng trực tiếp</span>
          <h2 v-reveal="{ delay: 160 }" class="vt-title vt-invite__title">Kỳ nghỉ của bạn <em>bắt đầu từ đây</em></h2>
          <p v-reveal="{ delay: 240 }" class="vt-invite__lead">Không cần đặt cọc. Chọn ngày, chọn hạng phòng, phần còn lại để chúng tôi chăm chút.</p>
          <div v-reveal="{ delay: 320 }" class="vt-invite__actions">
            <RouterLink to="/book" class="vt-btn vt-btn--gold vt-btn--lg">Đặt phòng ngay</RouterLink>
            <RouterLink :to="{ path: '/', hash: '#contact' }" class="vt-link vt-link--caps vt-link--accent" @click="onNavClick({ path: '/', hash: '#contact' })">Gửi lời nhắn cho lễ tân <span class="vt-arrow">→</span></RouterLink>
          </div>
        </div>
      </section>

      <div class="vt-footer__main">
        <div class="vt-container">
          <div class="vt-footer__cols">
            <div class="vt-footer__brand">
              <RouterLink to="/" class="vt-crest" aria-label="Trang chủ Khách sạn Việt Thành" @click="onNavClick('/')">
                <svg width="76" height="76" viewBox="0 0 76 76" fill="none" aria-hidden="true">
                  <path d="M38 2 74 38 38 74 2 38Z" stroke="currentColor" stroke-width=".8" />
                  <path d="M38 9 67 38 38 67 9 38Z" stroke="currentColor" stroke-width=".5" opacity=".6" />
                  <text x="38" y="44.5" text-anchor="middle" font-family="'Noto Serif Display', Georgia, serif" font-size="19" font-weight="300" fill="currentColor" letter-spacing="1">VT</text>
                </svg>
              </RouterLink>
              <div class="vt-logo"><small>Khách sạn</small><span>{{ hotel.shortName }}</span></div>
              <p class="vt-footer__address">{{ hotel.address ?? hotel.city }}</p>
              <p class="vt-footer__motto">Tinh tế <i></i> Riêng tư <i></i> Tận tâm</p>
            </div>
            <nav class="vt-footer__col" aria-label="Khám phá">
              <span class="vt-footer__heading">Khám phá</span>
              <RouterLink :to="{ path: '/', hash: '#rooms' }" @click="onNavClick({ path: '/', hash: '#rooms' })">Phòng nghỉ</RouterLink>
              <RouterLink :to="{ path: '/', hash: '#experience' }" @click="onNavClick({ path: '/', hash: '#experience' })">Trải nghiệm</RouterLink>
              <RouterLink :to="{ path: '/', hash: '#gallery' }" @click="onNavClick({ path: '/', hash: '#gallery' })">Thư viện ảnh</RouterLink>
              <RouterLink :to="{ path: '/', hash: '#contact' }" @click="onNavClick({ path: '/', hash: '#contact' })">Liên hệ</RouterLink>
            </nav>
            <nav class="vt-footer__col" aria-label="Đặt phòng">
              <span class="vt-footer__heading">Đặt phòng</span>
              <RouterLink to="/book">Tìm phòng trống</RouterLink>
              <RouterLink to="/my-bookings">Lịch sử đặt phòng</RouterLink>
              <RouterLink v-if="!guest.isLoggedIn" to="/register">Tạo tài khoản</RouterLink>
            </nav>
            <div class="vt-footer__col">
              <span class="vt-footer__heading">Liên hệ</span>
              <a v-if="hotel.phone" :href="`tel:${hotel.phone.replace(/\s/g, '')}`">{{ hotel.phone }}</a>
              <a v-if="hotel.email" :href="`mailto:${hotel.email}`">{{ hotel.email }}</a>
              <RouterLink :to="{ path: '/', hash: '#contact' }" @click="onNavClick({ path: '/', hash: '#contact' })">Gửi lời nhắn</RouterLink>
              <a v-for="s in hotel.social" :key="s.url" :href="s.url" target="_blank" rel="noopener">{{ s.label }}</a>
            </div>
          </div>
          <div class="vt-footer__bottom">
            <span>© {{ new Date().getFullYear() }} {{ hotel.name }}. Bảo lưu mọi quyền.</span>
            <a href="#top" class="vt-totop" @click.prevent="toTop">
              Lên đầu trang
              <span class="vt-totop__circle" aria-hidden="true">
                <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.4"><path d="M12 19V5M6 11l6-6 6 6" /></svg>
              </span>
            </a>
          </div>
        </div>
      </div>
    </footer>

    <SiteToast :lowered="headerMode !== 'none'" />
  </div>
</template>
