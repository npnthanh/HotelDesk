// Cuộn trang mượt cho trang khách (link trên header/footer, logo).
// Tự làm thay cho behavior: 'smooth' của trình duyệt: tốc độ đều nhau trên mọi trình duyệt,
// thời gian theo quãng đường, và dừng ngay khi khách tự lăn chuột / chạm màn hình.
let frame = 0

const easeInOutCubic = (t) => (t < 0.5 ? 4 * t * t * t : 1 - Math.pow(-2 * t + 2, 3) / 2)

function cancel() {
  if (frame) cancelAnimationFrame(frame)
  frame = 0
}

if (typeof window !== 'undefined') {
  for (const type of ['wheel', 'touchstart', 'keydown']) window.addEventListener(type, cancel, { passive: true })
}

export function smoothScrollTo(y) {
  cancel()
  const target = Math.max(0, Math.min(y, document.documentElement.scrollHeight - window.innerHeight))
  const start = window.scrollY
  const distance = target - start
  if (Math.abs(distance) < 2) return
  // Máy bật "giảm chuyển động" (Windows tắt Animation effects...): vẫn trượt nhưng ngắn và nhẹ,
  // thay vì nhảy tức thì gây cảm giác giật. Đây là chuyển động do chính khách bấm, rất ngắn.
  const reduced = window.matchMedia('(prefers-reduced-motion: reduce)').matches
  const duration = reduced ? 350 : Math.min(1400, Math.max(600, Math.abs(distance) * 0.4))
  const startedAt = performance.now()
  const step = (now) => {
    const progress = Math.min(1, (now - startedAt) / duration)
    window.scrollTo(0, start + distance * easeInOutCubic(progress))
    frame = progress < 1 ? requestAnimationFrame(step) : 0
  }
  frame = requestAnimationFrame(step)
}

/** Cuộn tới #mục, chừa chiều cao header dính ở đầu trang để không che tiêu đề mục. */
export function smoothScrollToHash(hash) {
  const el = hash && document.querySelector(hash)
  if (!el) return
  const header = document.querySelector('.vt-header')?.offsetHeight ?? 0
  smoothScrollTo(el.getBoundingClientRect().top + window.scrollY - header - 24)
}
