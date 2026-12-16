import { useState } from 'react'
import type { Link } from './api'
import { ago, plural } from './format'
import { useNow } from './useNow'

const FILTERS = ['All', 'Active', 'Off'] as const
type Filter = (typeof FILTERS)[number]

const matches: Record<Filter, (l: Link) => boolean> = {
  All: () => true,
  Active: (l) => l.enabled,
  Off: (l) => !l.enabled,
}

interface Props {
  links: Link[]
  selectedId: string | null
  onSelect: (id: string) => void
}

export function LinkList({ links, selectedId, onSelect }: Props) {
  const [filter, setFilter] = useState<Filter>('All')
  const now = useNow()

  // Newest first. Clicks do not reorder the list, so a row never moves under the pointer.
  const shown = links.filter(matches[filter]).sort((a, b) => Date.parse(b.createdAt) - Date.parse(a.createdAt))

  return (
    <section className="frame panel list" aria-labelledby="links-h">
      <div className="list-head">
        <h2 id="links-h">Links</h2>
        <div className="filters" role="group" aria-label="Filter links">
          {FILTERS.map((f) => (
            <button key={f} type="button" className="filter" aria-pressed={filter === f} onClick={() => setFilter(f)}>
              {f} <span className="count">{links.filter(matches[f]).length}</span>
            </button>
          ))}
        </div>
      </div>

      {links.length === 0 ? (
        <p className="note">No links yet. Shorten an address above.</p>
      ) : shown.length === 0 ? (
        <p className="note">No links in this group.</p>
      ) : (
        <ul className="rows">
          {shown.map((l) => (
            <li key={l.id}>
              <button type="button" className="row" aria-current={l.id === selectedId ? 'true' : undefined} onClick={() => onSelect(l.id)}>
                <span className="row-main">
                  <span className="row-title">/r/{l.code}</span>
                  <span className="row-sub">{l.url}</span>
                </span>
                <span className="row-meta">
                  {/* The key restarts the short highlight each time a click arrives. */}
                  <span key={l.clicks} className={`row-count${l.clicks > 0 ? ' flash' : ''}`}>
                    {plural(l.clicks, 'click')}
                  </span>
                  {l.enabled ? (
                    <span className="mono muted">{l.lastClickAt ? ago(l.lastClickAt, now) : 'not clicked'}</span>
                  ) : (
                    <span className="tag">Off</span>
                  )}
                </span>
              </button>
            </li>
          ))}
        </ul>
      )}
    </section>
  )
}
