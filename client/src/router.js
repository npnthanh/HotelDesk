import { createRouter, createWebHistory } from 'vue-router'
import { useAuthStore } from './stores/auth'

const router = createRouter({
  history: createWebHistory(),
  routes: [
    { path: '/login', name: 'login', component: () => import('./views/LoginView.vue'), meta: { public: true } },
    { path: '/', name: 'dashboard', component: () => import('./views/DashboardView.vue') },
    { path: '/rooms', name: 'rooms', component: () => import('./views/RoomsView.vue') },
    { path: '/bookings', name: 'bookings', component: () => import('./views/BookingsView.vue') },
    { path: '/bookings/:id', name: 'booking-detail', component: () => import('./views/BookingDetailView.vue'), props: true },
    { path: '/customers', name: 'customers', component: () => import('./views/CustomersView.vue') },
    { path: '/:pathMatch(.*)*', redirect: '/' }
  ]
})

router.beforeEach((to) => {
  const auth = useAuthStore()
  if (!to.meta.public && !auth.isLoggedIn) return { name: 'login', query: { redirect: to.fullPath } }
  if (to.name === 'login' && auth.isLoggedIn) return { name: 'dashboard' }
})

export default router
