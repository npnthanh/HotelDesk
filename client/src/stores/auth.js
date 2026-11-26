import { defineStore } from 'pinia'
import api from '../api'

const STORAGE_KEY = 'hoteldesk-auth'

function load() {
  try {
    return JSON.parse(localStorage.getItem(STORAGE_KEY)) ?? { token: null, user: null }
  } catch {
    return { token: null, user: null }
  }
}

export const useAuthStore = defineStore('auth', {
  state: () => load(),
  getters: {
    isLoggedIn: (s) => !!s.token && new Date(s.user?.expiresAt) > new Date(),
    isAdmin: (s) => s.user?.role === 'Admin'
  },
  actions: {
    async login(username, password) {
      const res = await api.post('/auth/login', { username, password })
      this.token = res.accessToken
      this.user = { id: res.userId, fullName: res.fullName, role: res.role, expiresAt: res.expiresAt }
      this.persist()
    },
    logout() {
      this.token = null
      this.user = null
      this.persist()
    },
    persist() {
      try {
        localStorage.setItem(STORAGE_KEY, JSON.stringify({ token: this.token, user: this.user }))
      } catch {
        /* trình duyệt chặn localStorage: phiên chỉ tồn tại tới khi tải lại trang */
      }
    }
  }
})
