import { describe, expect, it } from 'vitest'
import { layoutDay, summarizeWeek } from './layout'
import { bangkokDate, isWeekStart, mondayOf, toUtc } from './time'
import type { Plan } from './types'

const week = '2026-11-30'

function plan(id: string, start: string, end: string): Plan {
  return {
    id,
    title: id,
    categoryId: 'work',
    rowVersion: '1',
    notes: null,
    deletedAt: null,
    startsAt: toUtc(start),
    endsAt: toUtc(end),
  }
}

describe('Bangkok calendar', () => {
  it('rolls over at Monday midnight in Bangkok', () => {
    expect(mondayOf(bangkokDate(new Date('2026-11-29T16:59:59Z')))).toBe(
      '2026-11-23',
    )
    expect(mondayOf(bangkokDate(new Date('2026-11-29T17:00:00Z')))).toBe(week)
    expect(isWeekStart('2026-02-30')).toBe(false)
    expect(isWeekStart('2026-12-01')).toBe(false)
  })

  it('clips week bounds, excludes deleted plans, and counts overlapping minutes once', () => {
    const plans = [
      plan('across start', '2026-11-29T23:00', '2026-11-30T01:00'),
      plan('overlap', '2026-11-30T00:30', '2026-11-30T01:15'),
      plan('across end', '2026-12-06T23:30', '2026-12-07T01:00'),
      plan('at end', '2026-12-07T00:00', '2026-12-07T01:00'),
      {
        ...plan('deleted', '2026-11-30T03:00', '2026-11-30T05:00'),
        deletedAt: '2026-12-01T03:00:00Z',
      },
    ]
    expect(summarizeWeek(plans, week)).toEqual({ count: 3, minutes: 105 })
  })

  it('splits an overnight plan and uses separate lanes only for overlapping cards', () => {
    const overnight = plan('overnight', '2026-11-30T23:30', '2026-12-01T01:00')
    const later = plan('later', '2026-12-01T00:30', '2026-12-01T01:00')
    const adjacent = plan('adjacent', '2026-12-01T01:00', '2026-12-01T02:00')
    expect(layoutDay([overnight], week)[0]).toMatchObject({
      startMinute: 1410,
      duration: 30,
    })
    expect(layoutDay([adjacent, later, overnight], '2026-12-01')).toMatchObject(
      [
        { startMinute: 0, duration: 60, lane: 0, laneCount: 2 },
        { startMinute: 30, duration: 30, lane: 1, laneCount: 2 },
        { startMinute: 60, duration: 60, lane: 0, laneCount: 1 },
      ],
    )
  })
})
