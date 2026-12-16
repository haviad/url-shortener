import { useState, type FormEvent } from 'react'
import { createLink, type Link } from './api'

export function NewLinkForm({ onCreated }: { onCreated: (link: Link) => void }) {
  const [url, setUrl] = useState('')
  const [alias, setAlias] = useState('')
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')

  const submit = async (e: FormEvent) => {
    e.preventDefault()
    setBusy(true)
    setError('')
    try {
      onCreated(await createLink(url.trim(), alias.trim()))
      setUrl('')
      setAlias('')
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Could not shorten the address.')
    } finally {
      setBusy(false)
    }
  }

  return (
    <form className="frame panel new-link" onSubmit={submit}>
      <div className="fields">
        <div>
          <label htmlFor="url">Long address</label>
          <input
            id="url"
            type="text"
            inputMode="url"
            autoComplete="off"
            placeholder="https://example.com/a/very/long/path"
            value={url}
            onChange={(e) => setUrl(e.target.value)}
            aria-describedby={error ? 'new-error' : undefined}
          />
        </div>
        <div>
          <label htmlFor="alias">Alias (optional)</label>
          <input id="alias" type="text" autoComplete="off" placeholder="my-link" value={alias} onChange={(e) => setAlias(e.target.value)} />
        </div>
        <button type="submit" className="btn btn-primary" disabled={busy || url.trim() === ''}>
          {busy ? 'Shortening…' : 'Shorten'}
        </button>
      </div>
      {error && (
        <p id="new-error" className="form-error" role="alert">
          {error}
        </p>
      )}
    </form>
  )
}
