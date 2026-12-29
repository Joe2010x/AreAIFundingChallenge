import { useCallback, useEffect, useRef, useState } from 'react'

/**
 * Autosave to localStorage.
 *
 * Everything the user types into a profile is saved as they type — no Save button.
 * The key is namespaced per record so each business keeps its own notes.
 *
 * Two deliberate details:
 *  - writes are debounced, so a fast typist causes one write, not one per keystroke
 *  - `flush()` writes immediately (used on unmount and before the tab closes)
 */

const PREFIX = 'are-funding:'

export type AutosaveState = 'idle' | 'saving' | 'saved' | 'error'

export interface AutosaveHandle<T> {
  /** The current value (starts from stored value, or `initial`). */
  value: T
  /** Update the value — schedules a debounced save. */
  setValue: (next: T | ((prev: T) => T)) => void
  /** Write now instead of waiting for the debounce. */
  flush: () => void
  state: AutosaveState
  /** When the last successful save happened, or null. */
  savedAt: Date | null
  /** Forgets the stored value (used by "discard"). */
  clear: () => void
}

function readStored<T>(key: string): T | null {
  try {
    const raw = localStorage.getItem(PREFIX + key)
    if (raw === null) return null
    return JSON.parse(raw) as T
  } catch {
    return null
  }
}

export function useAutosave<T>(key: string, initial: T, delayMs = 600): AutosaveHandle<T> {
  const fullKey = PREFIX + key
  const [value, setValueState] = useState<T>(() => readStored<T>(key) ?? initial)
  const [state, setState] = useState<AutosaveState>('idle')
  const [savedAt, setSavedAt] = useState<Date | null>(null)

  // Refs so the debounce timer and unmount flush always see the latest value.
  const latest = useRef(value)
  const timer = useRef<number | null>(null)
  const dirty = useRef(false)

  const write = useCallback(() => {
    try {
      localStorage.setItem(fullKey, JSON.stringify(latest.current))
      setState('saved')
      setSavedAt(new Date())
      dirty.current = false
    } catch {
      // Quota exceeded or storage disabled — surface it rather than pretending.
      setState('error')
    }
  }, [fullKey])

  const setValue = useCallback(
    (next: T | ((prev: T) => T)) => {
      setValueState((prev) => {
        const resolved =
          typeof next === 'function' ? (next as (p: T) => T)(prev) : next
        latest.current = resolved
        return resolved
      })

      dirty.current = true
      setState('saving')

      if (timer.current !== null) window.clearTimeout(timer.current)
      timer.current = window.setTimeout(() => {
        timer.current = null
        write()
      }, delayMs)
    },
    [delayMs, write],
  )

  const flush = useCallback(() => {
    if (timer.current !== null) {
      window.clearTimeout(timer.current)
      timer.current = null
    }
    if (dirty.current) write()
  }, [write])

  const clear = useCallback(() => {
    try {
      localStorage.removeItem(fullKey)
    } catch {
      /* ignore */
    }
    dirty.current = false
    setState('idle')
    setSavedAt(null)
  }, [fullKey])

  // Keep the latest value in a ref even when `initial` changes.
  useEffect(() => {
    latest.current = value
  }, [value])

  // Flush pending edits when the component unmounts or the tab is hidden/closed.
  useEffect(() => {
    const onHide = () => flush()
    window.addEventListener('beforeunload', onHide)
    document.addEventListener('visibilitychange', onHide)

    return () => {
      window.removeEventListener('beforeunload', onHide)
      document.removeEventListener('visibilitychange', onHide)
      flush()
    }
  }, [flush])

  return { value, setValue, flush, state, savedAt, clear }
}
