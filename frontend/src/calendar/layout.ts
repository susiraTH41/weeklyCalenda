import { dayBounds } from './time'
import type { Plan } from './types'

const minute = 60_000
type TimedEntry = Pick<Plan, 'startsAt' | 'endsAt'>

export function plansInRange(plans: Plan[], date: string, days: number) {
  const [from, to] = dayBounds(date, days)
  return plans.filter(
    (plan) => Date.parse(plan.startsAt) < to && Date.parse(plan.endsAt) > from,
  )
}

function clippedIntervals<T extends TimedEntry>(
  plans: T[],
  from: number,
  to: number,
) {
  return plans
    .map((plan) => ({
      plan,
      start: Math.max(Date.parse(plan.startsAt), from),
      end: Math.min(Date.parse(plan.endsAt), to),
    }))
    .filter(({ start, end }) => start < end)
    .sort((a, b) => a.start - b.start || b.end - a.end)
}

export function summarizeWeek(plans: Plan[], weekStart: string) {
  const [from, to] = dayBounds(weekStart, 7)
  const intervals = clippedIntervals(
    plans.filter((plan) => !plan.deletedAt),
    from,
    to,
  )
  let coveredUntil = from
  let milliseconds = 0
  for (const { start, end } of intervals) {
    milliseconds += Math.max(0, end - Math.max(start, coveredUntil))
    coveredUntil = Math.max(coveredUntil, end)
  }
  return { count: intervals.length, minutes: Math.floor(milliseconds / minute) }
}

interface CalendarCard<T extends TimedEntry> {
  plan: T
  startMinute: number
  duration: number
  lane: number
  laneCount: number
  startLabel: string
  endLabel: string
}

function minuteLabel(value: number) {
  const hours = String(Math.floor(value / 60)).padStart(2, '0')
  const minutes = String(Math.floor(value % 60)).padStart(2, '0')
  return hours + ':' + minutes
}

export function layoutDay<T extends TimedEntry>(
  plans: T[],
  date: string,
): CalendarCard<T>[] {
  const [from, to] = dayBounds(date)
  const cards: CalendarCard<T>[] = []
  let group: CalendarCard<T>[] = []
  let laneEnds: number[] = []
  let groupEnd = from

  function finishGroup() {
    for (const card of group) card.laneCount = laneEnds.length
    group = []
    laneEnds = []
  }

  for (const { plan, start, end } of clippedIntervals(plans, from, to)) {
    if (start >= groupEnd) finishGroup()
    const freeLane = laneEnds.findIndex((laneEnd) => laneEnd <= start)
    const lane = freeLane < 0 ? laneEnds.length : freeLane
    laneEnds[lane] = end
    groupEnd = Math.max(groupEnd, end)
    const startMinute = (start - from) / minute
    const card = {
      plan,
      startMinute,
      duration: (end - start) / minute,
      lane,
      laneCount: 1,
      startLabel: minuteLabel(startMinute),
      endLabel: minuteLabel((end - from) / minute),
    }
    cards.push(card)
    group.push(card)
  }
  finishGroup()
  return cards
}
