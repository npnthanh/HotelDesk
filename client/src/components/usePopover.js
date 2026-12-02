import { computed, nextTick, onBeforeUnmount, onMounted, ref, watch } from 'vue'

const GAP = 6
const EDGE = 8

/**
 * Trạng thái mở/đóng và vị trí popup dùng chung cho UiSelect và UiDatePicker.
 * - Bấm nút lần 1 mở, lần 2 đóng; bấm ra ngoài, Esc hoặc chuyển focus ra ngoài cũng đóng.
 * - Popup được Teleport ra `portal` (khối .vt của trang khách, hoặc body) và đặt position: fixed,
 *   nên không bị khung cha có overflow: hidden cắt (hero trang chủ) hay bị phần tử sau che
 *   (thanh đặt phòng có backdrop-filter tạo lớp xếp chồng riêng).
 * - Mở xuống dưới; thiếu chỗ trên màn hình thì mở lên trên. Cuộn trang thì popup chạy theo ô.
 * - Nếu ô nằm trong <label>, bấm chữ của label cũng bật/tắt như bấm nút.
 */
export function usePopover(root, pop, { matchWidth = false } = {}) {
  const open = ref(false)
  const up = ref(false)
  const pos = ref(null) // { top, left, minWidth }
  const portal = ref(null)
  const labelledby = ref()

  // Vùng tính là "bên trong": popup, ô, và cả <label> bọc ngoài (để bấm chữ nhãn không bị coi là bấm ra ngoài).
  const inside = (node) => !!node && (!!pop.value?.contains(node) || !!(root.value?.closest('label') ?? root.value)?.contains(node))

  const onPointerDown = (event) => { if (!inside(event.target)) open.value = false }
  const onFocusIn = (event) => { if (!inside(event.target)) open.value = false }
  const onMove = () => place()

  function place() {
    if (!root.value || !pop.value) return
    const anchor = root.value.getBoundingClientRect()
    const box = pop.value.getBoundingClientRect()
    // Ô đã cuộn hẳn ra khỏi màn hình thì đóng, không để popup lơ lửng.
    if (anchor.bottom < 0 || anchor.top > window.innerHeight) {
      open.value = false
      return
    }
    const fitsBelow = box.height <= window.innerHeight - anchor.bottom - GAP - EDGE
    const fitsAbove = box.height <= anchor.top - GAP - EDGE
    // Chỉ mở lên khi phía trên đủ chỗ. Hai phía đều thiếu thì vẫn mở xuống (cuộn trang là thấy hết),
    // thay vì ép lên đỉnh màn hình rồi đè lên chính ô đang chọn.
    up.value = !fitsBelow && fitsAbove
    const top = up.value ? anchor.top - GAP - box.height : anchor.bottom + GAP
    let left = anchor.left
    if (left + box.width > window.innerWidth - EDGE) left = Math.max(EDGE, anchor.right - box.width)
    pos.value = { top, left, minWidth: matchWidth ? anchor.width : undefined }
  }

  const popStyle = computed(() =>
    pos.value
      ? { top: `${pos.value.top}px`, left: `${pos.value.left}px`, minWidth: pos.value.minWidth ? `${pos.value.minWidth}px` : undefined }
      : { visibility: 'hidden', top: '0px', left: '0px' }
  )

  function listen(on) {
    const method = on ? 'addEventListener' : 'removeEventListener'
    document[method]('pointerdown', onPointerDown, true)
    document[method]('focusin', onFocusIn)
    window[method]('scroll', onMove, true)
    window[method]('resize', onMove)
  }

  // Popup đổi cao (lịch sang tháng có 6 tuần) thì tính lại vị trí.
  const resizeObserver = typeof ResizeObserver === 'undefined' ? null : new ResizeObserver(() => place())

  watch(open, async (value) => {
    listen(value)
    resizeObserver?.disconnect()
    if (!value) return
    pos.value = null
    await nextTick()
    place()
    if (pop.value) resizeObserver?.observe(pop.value)
  })

  onMounted(() => {
    portal.value = root.value?.closest('.vt') ?? document.body
    const label = root.value?.closest('label')
    if (!label) return
    label.id ||= `ui-label-${Math.random().toString(36).slice(2, 9)}`
    labelledby.value = label.id
  })

  onBeforeUnmount(() => { open.value = false; listen(false); resizeObserver?.disconnect() })

  return { open, up, portal, popStyle, labelledby, toggle: () => { open.value = !open.value }, close: () => { open.value = false } }
}
