import axios from 'axios'
import { useAuthStore } from './stores/auth'

const api = axios.create({ baseURL: '/api' })

api.interceptors.request.use((config) => {
  const auth = useAuthStore()
  if (auth.token) config.headers.Authorization = `Bearer ${auth.token}`
  return config
})

// Trả thẳng data; chuẩn hóa lỗi ProblemDetails của API thành Error có message tiếng Việt.
api.interceptors.response.use(
  (response) => response.data,
  (error) => {
    const response = error.response
    if (response?.status === 401 && !error.config.url.includes('/auth/login')) {
      useAuthStore().logout()
      window.location.assign('/login')
    }
    const problem = response?.data
    let message = problem?.detail || problem?.title || 'Không kết nối được máy chủ.'
    if (problem?.errors) message = Object.values(problem.errors).flat().join(' ')
    if (response?.status === 403) message = 'Tài khoản của bạn không có quyền thực hiện thao tác này.'
    return Promise.reject(new Error(message))
  }
)

export default api
