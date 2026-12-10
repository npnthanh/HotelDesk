import { createRouter, createWebHistory } from 'vue-router'
import { useAuthStore } from './stores/auth'
import { useGuestStore } from './stores/guest'
import { hotel } from './site/hotel'
import { smoothScrollTo, smoothScrollToHash } from './site/smoothScroll'

const area = (path) => (path.startsWith('/admin') ? 'admin' : 'site')

/** Chỉ nhận đường dẫn nội bộ cho ?redirect=, không chuyển hướng ra trang ngoài. */
const safeRedirect = (r) => (typeof r === 'string' && r.startsWith('/') && !r.startsWith('//') ? r : null)

const router = createRouter({
  history: createWebHistory(),
  routes: [
    // ---------- Trang web của khách ----------
    {
      path: '/',
      component: () => import('./site/SiteLayout.vue'),
      children: [
        { path: '', name: 'home', component: () => import('./site/views/HomeView.vue'), meta: { header: 'overlay' } },
        { path: 'book', name: 'book', component: () => import('./site/views/BookView.vue'), meta: { title: 'Đặt phòng' } },
        { path: 'my-bookings', name: 'my-bookings', component: () => import('./site/views/MyBookingsView.vue'), meta: { requiresGuest: true, footer: 'slim', title: 'Lịch sử đặt phòng' } },
        { path: 'login', name: 'guest-login', component: () => import('./site/views/LoginView.vue'), meta: { header: 'none', footer: 'none', title: 'Đăng nhập' } },
        { path: 'register', name: 'guest-register', component: () => import('./site/views/RegisterView.vue'), meta: { header: 'none', footer: 'none', title: 'Tạo tài khoản' } }
      ]
    },
    // Địa chỉ của website cũ (VNT-Hotel) vẫn dùng được.
    { path: '/home', redirect: (to) => ({ path: '/', hash: to.hash }) },
    { path: '/home/:customerId/booking', redirect: '/my-bookings' },
    { path: '/login-customer', redirect: '/login' },
    { path: '/register-customer', redirect: '/register' },
    {
      path: '/logout-customer',
      redirect: () => {
        useGuestStore().logout()
        return '/'
      }
    },

    // ---------- Trang quản trị cho nhân viên ----------
    { path: '/admin/login', name: 'login', component: () => import('./views/LoginView.vue') },
    {
      path: '/admin',
      component: () => import('./layouts/AdminLayout.vue'),
      meta: { requiresStaff: true },
      children: [
        { path: '', name: 'dashboard', component: () => import('./views/DashboardView.vue') },
        { path: 'rooms', name: 'rooms', component: () => import('./views/RoomsView.vue') },
        { path: 'bookings', name: 'bookings', component: () => import('./views/BookingsView.vue') },
        { path: 'bookings/:id', name: 'booking-detail', component: () => import('./views/BookingDetailView.vue'), props: true },
        { path: 'customers', name: 'customers', component: () => import('./views/CustomersView.vue') },
        { path: 'messages', name: 'messages', component: () => import('./views/MessagesView.vue') },
        // Chỉ quản trị viên (API cũng chặn vai trò khác bằng 403).
        { path: 'room-types', name: 'room-types', component: () => import('./views/RoomTypesView.vue'), meta: { requiresAdmin: true } },
        { path: 'services', name: 'services', component: () => import('./views/ServicesView.vue'), meta: { requiresAdmin: true } },
        { path: 'revenue', name: 'revenue', component: () => import('./views/RevenueView.vue'), meta: { requiresAdmin: true } },
        { path: 'users', name: 'users', component: () => import('./views/UsersView.vue'), meta: { requiresAdmin: true } }
      ]
    },

    { path: '/:pathMatch(.*)*', redirect: '/' }
  ],
  scrollBehavior(to, from, saved) {
    if (saved) return saved
    // Trang chủ tải dữ liệu xong mới đủ chiều cao, nên chờ một nhịp rồi mới cuộn tới #mục.
    // Header trang khách dính ở đầu màn hình, nên chừa thêm chiều cao của nó để không che tiêu đề mục.
    // Từ trang khác sang thì chờ hiệu ứng chuyển trang (khoảng 0,6 giây) xong mới cuộn.
    // Trang khách tự cuộn mượt (site/smoothScroll.js); trả về false để router không cuộn thêm lần nữa.
    if (to.hash && area(to.path) === 'site') {
      setTimeout(() => smoothScrollToHash(to.hash), to.path === from.path ? 0 : 900)
      return false
    }
    if (to.hash) return { el: to.hash }
    // Cùng trang, bỏ #mục (ví dụ bấm logo khi đang ở /#rooms): trượt về đầu trang.
    if (to.path === from.path && area(to.path) === 'site') {
      smoothScrollTo(0)
      return false
    }
    if (to.path !== from.path) return { top: 0 }
  }
})

router.beforeEach((to, from) => {
  // Trang khách (site/site.css) và trang quản trị (styles.css) đều đặt style cho body và thẻ chung.
  // Chuyển giữa hai khu vực luôn tải lại trang để mỗi trang chỉ có đúng bộ CSS của nó.
  if (from.matched.length && area(from.path) !== area(to.path)) {
    window.location.assign(to.fullPath)
    return false
  }

  const auth = useAuthStore()
  const guest = useGuestStore()

  if (to.matched.some((r) => r.meta.requiresStaff) && !auth.isLoggedIn) return { name: 'login', query: { redirect: to.fullPath } }
  if (to.name === 'login' && auth.isLoggedIn) return { name: 'dashboard' }
  if (to.matched.some((r) => r.meta.requiresAdmin) && !auth.isAdmin) return { name: 'dashboard' }

  if (to.matched.some((r) => r.meta.requiresGuest) && !guest.isLoggedIn) return { name: 'guest-login', query: { redirect: to.fullPath } }
  if ((to.name === 'guest-login' || to.name === 'guest-register') && guest.isLoggedIn) return safeRedirect(to.query.redirect) ?? '/'
})

router.afterEach((to) => {
  if (area(to.path) === 'site') document.title = to.meta.title ? `${to.meta.title} · ${hotel.name}` : hotel.name
})

export default router
