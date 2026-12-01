import { defineStore } from 'pinia'
import api from '../api'

/** Số tin nhắn liên hệ chưa đọc, hiện cạnh menu "Liên hệ" của trang quản trị. */
export const useInboxStore = defineStore('inbox', {
  state: () => ({ unread: 0 }),
  actions: {
    async refresh() {
      try {
        this.unread = await api.get('/contact-messages/unread-count')
      } catch {
        /* không chặn giao diện vì lỗi đếm tin nhắn */
      }
    }
  }
})
