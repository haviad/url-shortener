import { plural } from './format'

/** One bar for each minute, oldest on the left. */
export function ClickChart({ perMinute }: { perMinute: number[] }) {
  const total = perMinute.reduce((sum, n) => sum + n, 0)
  const peak = Math.max(1, ...perMinute)
  const summary = `${plural(total, 'click')} in the last ${perMinute.length} minutes`
  return (
    <figure className="chart">
      <figcaption>{summary}</figcaption>
      <div className="bars" role="img" aria-label={`${summary}, at most ${peak} in one minute`}>
        {perMinute.map((n, i) => (
          <span key={i} className="slot" title={`${plural(n, 'click')}, ${perMinute.length - 1 - i} min ago`}>
            {n > 0 && <span style={{ height: `${(n / peak) * 100}%` }} />}
          </span>
        ))}
      </div>
      <div className="axis" aria-hidden="true">
        <span>{perMinute.length} min ago</span>
        {total > 0 && <span>peak {peak} a minute</span>}
        <span>now</span>
      </div>
    </figure>
  )
}
