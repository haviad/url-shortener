import { useEffect, useState } from 'react'

// Re-renders once a second, so "5 s ago" and running times stay true.
export function useNow(): number {
  const [now, setNow] = useState(() => Date.now())
  useEffect(() => {
    const id = setInterval(() => setNow(Date.now()), 1000)
    return () => clearInterval(id)
  }, [])
  return now
}
