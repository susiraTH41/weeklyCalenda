import { createPinia, setActivePinia } from 'pinia'
import { expect, it, vi } from 'vitest'
import { httpCalendarApi } from './api'
import { useCalendarStore } from './store'
import type { Plan } from './types'

it('keeps the newest week when a previous request finishes last', async () => {
  setActivePinia(createPinia())
  let finishPrevious!: (plans: Plan[]) => void
  const previousResponse = new Promise<Plan[]>((resolve) => {
    finishPrevious = resolve
  })
  const plan: Plan = {
    id: 'latest',
    title: 'Latest',
    categoryId: 'work',
    rowVersion: '1',
    deletedAt: null,
    notes: null,
    startsAt: '2026-12-07T02:00:00Z',
    endsAt: '2026-12-07T03:00:00Z',
  }
  const list = vi
    .spyOn(httpCalendarApi, 'listPlans')
    .mockReturnValueOnce(previousResponse)
    .mockResolvedValueOnce([plan])
  vi.spyOn(httpCalendarApi, 'listCategories').mockResolvedValue([])
  try {
    const store = useCalendarStore()
    const previous = store.load('2026-11-30')
    await store.load('2026-12-07')
    finishPrevious([])
    await previous
    expect(list).toHaveBeenLastCalledWith('2026-12-07', true)
    expect(store.activePlans).toEqual([plan])
    expect(store.summary).toEqual({ count: 1, minutes: 60 })
    expect(store.loading).toBe(false)
  } finally {
    vi.restoreAllMocks()
  }
})
