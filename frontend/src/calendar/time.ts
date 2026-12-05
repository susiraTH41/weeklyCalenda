const minute = 60_000
const dayLength = 24 * 60 * minute
const bangkok = 'Asia/Bangkok'
const dateInBangkok = new Intl.DateTimeFormat('sv-SE', { timeZone: bangkok })
const clockInBangkok = new Intl.DateTimeFormat('en-GB', {
  timeZone: bangkok,
  hour: '2-digit',
  minute: '2-digit',
  hourCycle: 'h23',
})
const dayLabel = new Intl.DateTimeFormat('th-TH', {
  timeZone: 'UTC',
  weekday: 'long',
})
const shortDayLabel = new Intl.DateTimeFormat('th-TH', {
  timeZone: 'UTC',
  weekday: 'short',
})
const monthDay = new Intl.DateTimeFormat('th-TH', {
  timeZone: 'UTC',
  day: 'numeric',
  month: 'short',
})
const fullDate = new Intl.DateTimeFormat('th-TH', {
  timeZone: 'UTC',
  day: 'numeric',
  month: 'short',
  year: 'numeric',
})
const timestamp = new Intl.DateTimeFormat('th-TH', {
  timeZone: bangkok,
  dateStyle: 'medium',
  timeStyle: 'short',
})

function dateOnly(value: string) {
  return new Date(value + 'T00:00:00Z')
}

export function bangkokDate(now = new Date()) {
  return dateInBangkok.format(now)
}

export function addDays(date: string, days: number) {
  return new Date(+dateOnly(date) + days * dayLength).toISOString().slice(0, 10)
}

export function mondayOf(date: string) {
  return addDays(date, -((dateOnly(date).getUTCDay() + 6) % 7))
}

export function isWeekStart(value: string | null): value is string {
  if (!value || !/^\d{4}-\d{2}-\d{2}$/.test(value)) return false
  const parsed = dateOnly(value)
  return parsed.getUTCDay() === 1 && parsed.toISOString().slice(0, 10) === value
}

export function toUtc(local: string) {
  return new Date(local + ':00+07:00').toISOString()
}

export function toLocalInput(utc: string) {
  const date = new Date(utc)
  return bangkokDate(date) + 'T' + clockInBangkok.format(date)
}

export function dayBounds(date: string, days = 1) {
  return [
    Date.parse(toUtc(date + 'T00:00')),
    Date.parse(toUtc(addDays(date, days) + 'T00:00')),
  ] as const
}

export function weekLabel(date: string) {
  const last = addDays(date, 6)
  const start = date.slice(0, 4) === last.slice(0, 4) ? monthDay : fullDate
  return start.format(dateOnly(date)) + ' – ' + fullDate.format(dateOnly(last))
}

export function weekday(date: string, abbreviated = false) {
  return (abbreviated ? shortDayLabel : dayLabel).format(dateOnly(date))
}

export function formatTimestamp(instant: string) {
  return timestamp.format(new Date(instant))
}

export function timeLabel(hour: number) {
  return String(hour).padStart(2, '0') + ':00'
}
