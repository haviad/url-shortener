import { useEffect, useState } from 'react'
import { fetchDetail, setEnabled, shortUrl, type Detail, type Link } from './api'
import { ClickChart } from './ClickChart'
import { clock, dateTime } from './format'
import { useNow } from './useNow'

interface Props {
  link: Link | null
  onChanged: (link: Link) => void
}

export function DetailPanel({ link, onChanged }: Props) {
  if (!link) {
    return (
      <section className="frame panel detail" aria-labelledby="detail-h">
        <h2 id="detail-h">Link detail</h2>
        <p className="note">Pick a link to see who is clicking it.</p>
      </section>
    )
  }
  // The key resets the panel state when another link is selected.
  return <Selected key={link.id} link={link} onChanged={onChanged} />
}

function Selected({ link, onChanged }: { link: Link; onChanged: (link: Link) => void }) {
  const [detail, setDetail] = useState<Detail | null>(null)
  const [loadError, setLoadError] = useState('')
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  const [copied, setCopied] = useState(false)
  // The chart moves on each minute, also when no click arrives.
  const minute = Math.floor(useNow() / 60_000)
  const address = shortUrl(link.code)

  useEffect(() => {
    let current = true
    fetchDetail(link.id).then(
      (d) => {
        if (!current) return
        setDetail(d)
        setLoadError('')
      },
      (e: unknown) => {
        if (current) setLoadError(e instanceof Error ? e.message : 'Could not load the clicks.')
      },
    )
    return () => {
      current = false
    }
  }, [link.id, link.clicks, minute])

  const copy = async () => {
    setError('')
    try {
      await navigator.clipboard.writeText(address)
      setCopied(true)
    } catch {
      setError('The browser did not allow the copy. Select the address and copy it.')
    }
  }

  const toggle = async () => {
    setBusy(true)
    setError('')
    try {
      onChanged(await setEnabled(link.id, !link.enabled))
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Could not change the link.')
    } finally {
      setBusy(false)
    }
  }

  return (
    <section className="frame panel detail" aria-labelledby="detail-h">
      <h2 id="detail-h">Link detail</h2>

      <div className="detail-title">
        <p>/r/{link.code}</p>
        <span className={`tag${link.enabled ? ' tag-ok' : ''}`}>{link.enabled ? 'Active' : 'Off'}</span>
      </div>

      <p className="short">
        <a className="mono" href={address} target="_blank" rel="noreferrer">
          {address}
        </a>
      </p>
      <div className="btn-row">
        <button type="button" className="btn btn-primary" onClick={() => void copy()}>
          {copied ? 'Copied' : 'Copy link'}
        </button>
        <button type="button" className="btn btn-quiet" disabled={busy} onClick={() => void toggle()}>
          {link.enabled ? 'Turn off' : 'Turn on'}
        </button>
      </div>
      {error && (
        <p className="form-error" role="alert">
          {error}
        </p>
      )}

      <dl className="facts">
        <dt>Goes to</dt>
        <dd className="mono">{link.url}</dd>
        <dt>Created</dt>
        <dd className="mono">{dateTime(link.createdAt)}</dd>
        <dt>All clicks</dt>
        <dd className="mono">{link.clicks}</dd>
      </dl>

      {loadError ? (
        <p className="form-error" role="alert">
          {loadError}
        </p>
      ) : !detail ? (
        <p className="note small" role="status">
          Loading clicks…
        </p>
      ) : (
        <>
          <ClickChart perMinute={detail.perMinute} />
          <h3>Recent clicks</h3>
          {detail.recent.length === 0 ? (
            <p className="note small">Nobody has followed this link yet.</p>
          ) : (
            <ol className="recent">
              {detail.recent.map((c) => (
                <li key={c.id}>
                  <span>{c.referrer ?? 'Direct visit'}</span>
                  <time className="mono muted" dateTime={c.at}>
                    {clock(c.at)}
                  </time>
                </li>
              ))}
            </ol>
          )}
        </>
      )}
    </section>
  )
}
