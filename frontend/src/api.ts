export interface Link {
  id: string
  code: string
  url: string
  enabled: boolean
  createdAt: string
  clicks: number
  lastClickAt: string | null
}

export interface Click {
  id: number
  at: string
  referrer: string | null
}

export interface Detail {
  link: Link
  /** Click counts for each of the last minutes, oldest first. */
  perMinute: number[]
  recent: Click[]
}

export interface Clicked {
  linkId: string
  clicks: number
  click: Click
}

export const shortUrl = (code: string) => `${location.origin}/r/${code}`

// Data from the server crosses a trust boundary, so check its shape before use.
const obj = (x: unknown): Record<string, unknown> => {
  if (typeof x !== 'object' || x === null) throw new Error('Expected an object')
  return x as Record<string, unknown>
}
const str = (x: unknown, name: string): string => {
  if (typeof x !== 'string') throw new Error(`Expected "${name}" to be text`)
  return x
}
const num = (x: unknown, name: string): number => {
  if (typeof x !== 'number') throw new Error(`Expected "${name}" to be a number`)
  return x
}
const optStr = (x: unknown, name: string): string | null => (x == null ? null : str(x, name))
const list = (x: unknown, name: string): unknown[] => {
  if (!Array.isArray(x)) throw new Error(`Expected "${name}" to be a list`)
  return x
}

export function parseLink(x: unknown): Link {
  const o = obj(x)
  return {
    id: str(o.id, 'id'),
    code: str(o.code, 'code'),
    url: str(o.url, 'url'),
    enabled: o.enabled === true,
    createdAt: str(o.createdAt, 'createdAt'),
    clicks: num(o.clicks, 'clicks'),
    lastClickAt: optStr(o.lastClickAt, 'lastClickAt'),
  }
}

const parseClick = (x: unknown): Click => {
  const o = obj(x)
  return { id: num(o.id, 'id'), at: str(o.at, 'at'), referrer: optStr(o.referrer, 'referrer') }
}

export const parseClicked = (x: unknown): Clicked => {
  const o = obj(x)
  return { linkId: str(o.linkId, 'linkId'), clicks: num(o.clicks, 'clicks'), click: parseClick(o.click) }
}

export const parseDetail = (x: unknown): Detail => {
  const o = obj(x)
  return {
    link: parseLink(o.link),
    perMinute: list(o.perMinute, 'perMinute').map((n) => num(n, 'perMinute')),
    recent: list(o.recent, 'recent').map(parseClick),
  }
}

async function send(path: string, init?: RequestInit): Promise<unknown> {
  let res: Response
  try {
    res = await fetch(path, init)
  } catch {
    throw new Error('Cannot reach the server.')
  }
  if (!res.ok) {
    let detail = ''
    try {
      const body = obj(await res.json())
      detail = typeof body.detail === 'string' ? body.detail : ''
    } catch {
      // The body was not a problem document. Use the generic message.
    }
    throw new Error(detail || `The server answered ${res.status}.`)
  }
  return res.json()
}

const post = (path: string, body: unknown) =>
  send(path, { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(body) })

export const fetchLinks = async (): Promise<Link[]> => list(await send('/api/links'), 'links').map(parseLink)

export const fetchDetail = async (id: string): Promise<Detail> => parseDetail(await send(`/api/links/${id}`))

export const createLink = async (url: string, alias: string): Promise<Link> =>
  parseLink(await post('/api/links', { url, alias: alias || null }))

export const setEnabled = async (id: string, enabled: boolean): Promise<Link> =>
  parseLink(await post(`/api/links/${id}/enabled`, { enabled }))

export const fetchInfo = async (): Promise<{ simulator: boolean }> => {
  const o = obj(await send('/api/info'))
  return { simulator: o.simulator === true }
}
