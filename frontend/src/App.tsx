import { useEffect, useState } from 'react'
import { fetchInfo, type Link } from './api'
import { DetailPanel } from './DetailPanel'
import { plural } from './format'
import { LinkList } from './LinkList'
import { NewLinkForm } from './NewLinkForm'
import { ThemeToggle } from './ThemeToggle'
import { useLinks, type Connection } from './useLinks'

const CONNECTION_TEXT: Record<Connection, string> = {
  connecting: 'Connecting',
  live: 'Live',
  lost: 'Disconnected, retrying',
}

function headline(links: Link[]): string {
  const clicks = links.reduce((sum, l) => sum + l.clicks, 0)
  if (clicks === 0) return `${plural(links.length, 'link')}, no clicks yet.`
  return `${plural(clicks, 'click')} across ${plural(links.length, 'link')}.`
}

export function App() {
  const { links, load, loadError, connection, refresh, upsert } = useLinks()
  const [selectedId, setSelectedId] = useState<string | null>(null)
  const [simulator, setSimulator] = useState(false)

  useEffect(() => {
    fetchInfo().then((i) => setSimulator(i.simulator), () => undefined)
  }, [])

  const selected = links.find((l) => l.id === selectedId) ?? null

  return (
    <>
      <header className="top frame">
        <div className="wrap">
          <h1>URL Shortener</h1>
          <div className="top-right">
            {simulator && <span className="tag tag-warn">Simulator on: clicks are generated</span>}
            <span className={`conn conn-${connection}`} role="status">
              {CONNECTION_TEXT[connection]}
            </span>
            <ThemeToggle />
          </div>
        </div>
      </header>

      <main className="wrap">
        {load === 'ready' && links.length > 0 && <h2 className="headline">{headline(links)}</h2>}
        <NewLinkForm
          onCreated={(link) => {
            upsert([link])
            setSelectedId(link.id)
          }}
        />

        {load === 'loading' && (
          <p className="note" role="status">
            {connection === 'lost' ? 'Cannot reach the server. Retrying.' : 'Loading links…'}
          </p>
        )}
        {load === 'error' && (
          <div className="note" role="alert">
            <p>Cannot load links. {loadError}</p>
            <button type="button" className="btn btn-quiet" onClick={() => void refresh()}>
              Retry
            </button>
          </div>
        )}
        {load === 'ready' && (
          <div className="columns">
            <LinkList links={links} selectedId={selectedId} onSelect={setSelectedId} />
            <DetailPanel link={selected} onChanged={(l) => upsert([l])} />
          </div>
        )}
      </main>

      <footer className="wrap">Clicks reach every open browser as they are saved.</footer>
    </>
  )
}
