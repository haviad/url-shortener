import { useCallback, useEffect, useState } from 'react'
import * as signalR from '@microsoft/signalr'
import { fetchLinks, parseClicked, parseLink, type Link } from './api'

export type Connection = 'connecting' | 'live' | 'lost'
export type Load = 'loading' | 'ready' | 'error'

const sleep = (ms: number) => new Promise((r) => setTimeout(r, ms))

const later = (a: string | null, b: string | null) => (a && b ? (Date.parse(a) > Date.parse(b) ? a : b) : (a ?? b))

// Holds the link list. It loads once over HTTP, then stays current from the SignalR hub.
// After each reconnect it loads again, so events missed in the gap are repaired.
export function useLinks() {
  const [links, setLinks] = useState<Map<string, Link>>(new Map())
  const [load, setLoad] = useState<Load>('loading')
  const [loadError, setLoadError] = useState('')
  const [connection, setConnection] = useState<Connection>('connecting')

  // Click counts only grow, so a late message can never lower one.
  const upsert = useCallback((incoming: Link[]) => {
    setLinks((current) => {
      const next = new Map(current)
      for (const l of incoming) {
        const old = next.get(l.id)
        next.set(l.id, old ? { ...l, clicks: Math.max(old.clicks, l.clicks), lastClickAt: later(old.lastClickAt, l.lastClickAt) } : l)
      }
      return next
    })
  }, [])

  const refresh = useCallback(async () => {
    try {
      upsert(await fetchLinks())
      setLoad('ready')
      setLoadError('')
    } catch (e) {
      setLoadError(e instanceof Error ? e.message : 'Could not load links.')
      setLoad((l) => (l === 'ready' ? l : 'error'))
    }
  }, [upsert])

  useEffect(() => {
    let stopped = false
    const hub = new signalR.HubConnectionBuilder()
      .withUrl('/hubs/links')
      .withAutomaticReconnect([0, 2000, 5000, 10000, 30000])
      .build()

    const changed = (x: unknown) => {
      try {
        upsert([parseLink(x)])
      } catch {
        // Ignore a message with an unexpected shape.
      }
    }
    hub.on('LinkCreated', changed)
    hub.on('LinkChanged', changed)
    hub.on('LinkClicked', (x: unknown) => {
      try {
        const m = parseClicked(x)
        setLinks((current) => {
          const old = current.get(m.linkId)
          if (!old) return current
          return new Map(current).set(m.linkId, {
            ...old,
            clicks: Math.max(old.clicks, m.clicks),
            lastClickAt: later(old.lastClickAt, m.click.at),
          })
        })
      } catch {
        // Ignore a message with an unexpected shape.
      }
    })

    const connect = async () => {
      while (!stopped) {
        try {
          await hub.start()
          if (stopped) return
          setConnection('live')
          await refresh()
          return
        } catch {
          if (stopped) return
          setConnection('lost')
          await sleep(3000)
        }
      }
    }

    hub.onreconnecting(() => setConnection('connecting'))
    hub.onreconnected(() => {
      setConnection('live')
      void refresh()
    })
    hub.onclose(() => {
      if (stopped) return
      setConnection('lost')
      void connect()
    })

    void connect()
    return () => {
      stopped = true
      void hub.stop()
    }
  }, [refresh, upsert])

  return { links: [...links.values()], load, loadError, connection, refresh, upsert }
}
