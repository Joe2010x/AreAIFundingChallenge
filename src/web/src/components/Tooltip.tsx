import { useId, useState } from 'react'

/**
 * Small hover/focus tooltip for a multi-line explanation. Native `title` works too but
 * cannot be styled and is easy to miss; this keeps the explanation visible, readable and
 * keyboard-accessible (focus the trigger to open the same panel).
 *
 * The trigger is a <button> so it is reachable by tab; the panel is `role="tooltip"`.
 */
export function Tooltip({
  label,
  children,
}: {
  /** The content shown when hovering/focusing the trigger. */
  label: React.ReactNode
  /** The trigger (usually an icon or a pill). */
  children: React.ReactNode
}) {
  const id = useId()
  const [open, setOpen] = useState(false)

  return (
    <span
      className="tooltip"
      onMouseEnter={() => setOpen(true)}
      onMouseLeave={() => setOpen(false)}
    >
      <button
        type="button"
        className="tooltip-trigger"
        aria-describedby={id}
        aria-expanded={open}
        onFocus={() => setOpen(true)}
        onBlur={() => setOpen(false)}
        // Touch devices have no hover: tapping toggles the panel.
        onClick={(e) => {
          e.preventDefault()
          e.stopPropagation()
          setOpen((v) => !v)
        }}
      >
        {children}
      </button>

      {open && (
        <span role="tooltip" id={id} className="tooltip-panel">
          {label}
        </span>
      )}
    </span>
  )
}
