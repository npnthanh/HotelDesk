import { ref } from 'vue'

/*
 * Hiệu ứng chuyển động của trang khách: hiện dần khi cuộn tới, ảnh trôi chậm (parallax), đếm số.
 * Người dùng bật "giảm chuyển động" trong hệ điều hành thì mọi thứ hiện ngay, không chuyển động.
 */
export const reducedMotion = typeof window !== 'undefined' && window.matchMedia('(prefers-reduced-motion: reduce)').matches

/** Màn mở đầu đã kéo lên: hero trang chủ bắt đầu diễn hoạt cảnh của nó. */
export const introReady = ref(false)

// ---------- v-reveal: hiện dần khi phần tử vào màn hình ----------
// v-reveal="'up'" | v-reveal="{ variant: 'mask', delay: 120 }"  (variant: up | fade | mask | zoom)
// IntersectionObserver là đường chính. Nó có thể bỏ sót phần tử khi trang nhảy vị trí trong một khung hình
// (cuộn tới #mục, phím End, kéo thanh cuộn, trình duyệt khôi phục vị trí) và phần tử sẽ ẩn mãi.
// Vì vậy mỗi lần cuộn còn kiểm tra lại: phần tử nào đã chạm hoặc đã qua mép dưới màn hình thì hiện ngay.
let revealObserver
const pending = new Set()
let checking = false

function reveal(el) {
  // Đánh dấu bằng thuộc tính, không dùng class: Vue ghi đè cả danh sách class khi :class của phần tử đổi
  // (vd. thẻ phòng thêm is-selected), làm mất dấu và phần tử ẩn lại.
  el.dataset.rvIn = ''
  pending.delete(el)
  revealObserver?.unobserve(el)
  if (!pending.size) window.removeEventListener('scroll', requestRevealCheck)
}

function revealCheck() {
  checking = false
  const bottom = window.innerHeight
  for (const el of pending) if (el.getBoundingClientRect().top < bottom) reveal(el)
}
function requestRevealCheck() {
  if (!checking) {
    checking = true
    requestAnimationFrame(revealCheck)
  }
}

function getRevealObserver() {
  revealObserver ??= new IntersectionObserver((entries) => {
    for (const e of entries) if (e.isIntersecting) reveal(e.target)
  }, { threshold: 0.12, rootMargin: '0px 0px -6% 0px' })
  return revealObserver
}

export const vReveal = {
  mounted(el, { value }) {
    if (reducedMotion) return
    const opts = typeof value === 'string' ? { variant: value } : value ?? {}
    el.dataset.rv = opts.variant ?? 'up'
    if (opts.delay) el.style.setProperty('--rv-delay', `${opts.delay}ms`)
    if (!pending.size) window.addEventListener('scroll', requestRevealCheck, { passive: true })
    pending.add(el)
    getRevealObserver().observe(el)
  },
  unmounted(el) {
    pending.delete(el)
    revealObserver?.unobserve(el)
    if (!pending.size) window.removeEventListener('scroll', requestRevealCheck)
  }
}

// ---------- v-parallax: ảnh trôi chậm hơn trang ----------
// Đặt trên <img> nằm trong khung overflow: hidden. speed 0.1 nghĩa là lệch 10% quãng cuộn.
// Dùng thuộc tính translate/transform riêng để không đè hiệu ứng phóng to khi rê chuột (thuộc tính scale).
const parallaxItems = new Map()
let ticking = false

function updateParallax() {
  ticking = false
  const vh = window.innerHeight
  for (const [el, speed] of parallaxItems) {
    const box = el.parentElement.getBoundingClientRect()
    if (box.bottom < -100 || box.top > vh + 100) continue
    const offset = (box.top + box.height / 2 - vh / 2) * -speed
    // Phóng ảnh vừa đủ để khi lệch không lộ mép khung.
    const cover = 1 + (2 * ((vh + box.height) / 2) * Math.abs(speed)) / box.height
    el.style.translate = `0 ${offset.toFixed(1)}px`
    el.style.transform = `scale(${cover.toFixed(3)})`
  }
}
const requestParallax = () => {
  if (!ticking) {
    ticking = true
    requestAnimationFrame(updateParallax)
  }
}

export const vParallax = {
  mounted(el, { value }) {
    if (reducedMotion) return
    if (!parallaxItems.size) {
      window.addEventListener('scroll', requestParallax, { passive: true })
      window.addEventListener('resize', requestParallax)
    }
    parallaxItems.set(el, Number(value) || 0.1)
    el.style.willChange = 'translate, transform'
    requestParallax()
  },
  unmounted(el) {
    parallaxItems.delete(el)
    if (!parallaxItems.size) {
      window.removeEventListener('scroll', requestParallax)
      window.removeEventListener('resize', requestParallax)
    }
  }
}

// ---------- Đếm số khi vào màn hình ----------
/** Chạy số từ 0 tới target trong duration ms, gọi onFrame(giá trị hiện tại). */
export function countTo(target, onFrame, duration = 1800) {
  if (reducedMotion || !target) return onFrame(target)
  const start = performance.now()
  const step = (now) => {
    const t = Math.min(1, (now - start) / duration)
    const eased = 1 - Math.pow(1 - t, 4)
    onFrame(Math.round(target * eased))
    if (t < 1) requestAnimationFrame(step)
  }
  requestAnimationFrame(step)
}
