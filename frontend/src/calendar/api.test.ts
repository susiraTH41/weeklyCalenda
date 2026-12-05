import { afterEach, expect, it, vi } from 'vitest'
import { httpCalendarApi } from './api'
import type { Plan } from './types'

const plan: Plan = {
  id: 'calendar-id',
  title: 'เดินเล่น',
  categoryId: 'health',
  startsAt: '2026-12-07T02:00:00Z',
  endsAt: '2026-12-07T03:00:00Z',
  notes: null,
  rowVersion: 'AQIDBA==',
  deletedAt: null,
}

afterEach(() => vi.unstubAllGlobals())

it('requests the week and history using the HTTP contract', async () => {
  const fetch = vi
    .fn()
    .mockResolvedValueOnce(Response.json([plan]))
    .mockResolvedValueOnce(Response.json([]))
    .mockResolvedValueOnce(Response.json([]))
  vi.stubGlobal('fetch', fetch)

  expect(await httpCalendarApi.listPlans('2026-12-07', true)).toEqual([plan])
  await httpCalendarApi.listCategories()
  await httpCalendarApi.listRevisions(plan.id)
  expect(fetch.mock.calls.map(([url]) => url)).toEqual([
    '/api/plans?weekStart=2026-12-07&includeDeleted=true',
    '/api/categories',
    '/api/plans/calendar-id/revisions',
  ])
})

it('sends UTC timestamps and uses If-Match when changing an existing plan', async () => {
  const fetch = vi.fn().mockResolvedValue(new Response(null, { status: 204 }))
  vi.stubGlobal('fetch', fetch)
  const draft = {
    title: plan.title,
    categoryId: plan.categoryId,
    startsAt: plan.startsAt,
    endsAt: plan.endsAt,
    notes: plan.notes,
  }

  await httpCalendarApi.createPlan(draft)
  await httpCalendarApi.updatePlan(plan, draft)
  await httpCalendarApi.deletePlan(plan)

  expect(
    fetch.mock.calls.map(([url, options]) => [
      url,
      options.method,
      options.headers.get('If-Match'),
    ]),
  ).toEqual([
    ['/api/plans', 'POST', null],
    ['/api/plans/calendar-id', 'PUT', '"AQIDBA=="'],
    ['/api/plans/calendar-id', 'DELETE', '"AQIDBA=="'],
  ])
  expect(JSON.parse(fetch.mock.calls[0][1].body)).toEqual(draft)
})

it('exposes a stale version as a conflict that the form can handle', async () => {
  vi.stubGlobal(
    'fetch',
    vi
      .fn()
      .mockResolvedValue(
        Response.json({ detail: 'stale version' }, { status: 412 }),
      ),
  )
  await expect(httpCalendarApi.deletePlan(plan)).rejects.toMatchObject({
    status: 412,
    conflict: true,
    message: 'stale version',
  })
})
