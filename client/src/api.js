import axios from 'axios'
import { useAuthStore } from './stores/auth'
import { useGuestStore } from './stores/guest'

const api = axios.create({ baseURL: '/api' })

/** Request của khách (/api/guest/*) dùng token khách; còn lại dùng token nhân viên. /api/public không cần token. */
const isGuestCall = (url = '') => url.startsWith('/guest')
const isLoginCall = (url = '') => /\/(login|register)$/.test(url)

api.interceptors.request.use((config) => {
  const token = isGuestCall(config.url) ? useGuestStore().token : useAuthStore().token
  if (token && !config.url.startsWith('/public')) config.headers.Authorization = `Bearer ${token}`
  return config
})

// Trả thẳng data; chuẩn hóa lỗi ProblemDetails của API thành Error có message tiếng Việt.
api.interceptors.response.use(
  (response) => response.data,
  (error) => {
    const response = error.response
    const url = error.config?.url ?? ''
    if (response?.status === 401 && !isLoginCall(url)) {
      if (isGuestCall(url)) {
        useGuestStore().logout()
        window.location.assign(`/login?redirect=${encodeURIComponent(window.location.pathname + window.location.search)}`)
      } else {
        useAuthStore().logout()
        window.location.assign('/admin/login')
      }
    }
    const problem = response?.data
    let message = problem?.detail || problem?.title || 'Không kết nối được máy chủ.'
    if (problem?.errors) message = Object.values(problem.errors).flat().join(' ')
    if (response?.status === 403) message = 'Tài khoản của bạn không có quyền thực hiện thao tác này.'
    if (response?.status === 429) message = 'Bạn thao tác quá nhiều lần. Vui lòng thử lại sau một phút.'
    return Promise.reject(new Error(message))
  }
)

export default api
