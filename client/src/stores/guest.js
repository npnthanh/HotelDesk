import { defineStore } from 'pinia'
import api from '../api'

// Phiên của khách trên trang web, tách khỏi phiên nhân viên (stores/auth.js)
// để một trình duyệt vừa đăng nhập quầy lễ tân vừa thử đặt phòng như khách mà không lẫn token.
const STORAGE_KEY = 'hoteldesk-guest'

function load() {
  try {
    return JSON.parse(localStorage.getItem(STORAGE_KEY)) ?? { token: null, profile: null, expiresAt: null }
  } catch {
    return { token: null, profile: null, expiresAt: null }
  }
}

export const useGuestStore = defineStore('guest', {
  state: () => load(),
  getters: {
    isLoggedIn: (s) => !!s.token && new Date(s.expiresAt) > new Date()
  },
  actions: {
    async login(login, password) {
      this.setSession(await api.post('/guest/login', { login, password }))
    },
    async register(form) {
      this.setSession(await api.post('/guest/register', form))
    },
    setSession(res) {
      this.token = res.accessToken
      this.expiresAt = res.expiresAt
      this.profile = res.profile
      this.persist()
    },
    logout() {
      this.token = null
      this.expiresAt = null
      this.profile = null
      this.persist()
    },
    persist() {
      try {
        localStorage.setItem(STORAGE_KEY, JSON.stringify({ token: this.token, profile: this.profile, expiresAt: this.expiresAt }))
      } catch {
        /* trình duyệt chặn localStorage: phiên chỉ tồn tại tới khi tải lại trang */
      }
    }
  }
})
