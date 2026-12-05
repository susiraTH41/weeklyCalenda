import { defineStore } from 'pinia'
import { computed, ref } from 'vue'
import routine from '../../../routine-master-data.json'
import { addDays, toUtc, weekday } from './time'
import type { Category } from './types'

export interface MasterPlan {
  title: string
  categoryId: string
  isoWeekdays: number[]
  startLocalTime: string
  endLocalTime: string
  endDayOffset: number
  notes: string
}

export interface MasterRevision {
  action: 'created' | 'updated' | 'deleted'
  recordedAt: string | null
  plan: MasterPlan
}

export interface MasterRecord {
  id: string
  revisions: [MasterRevision, ...MasterRevision[]]
}

// This anchor is internal to the layout. Plans are stored by weekday and time.
const monday = '2000-01-03'
export const masterDays = Array.from({ length: 7 }, (_, index) =>
  addDays(monday, index),
)
export const masterWeekdays = masterDays.map((day, index) => ({
  number: index + 1,
  name: weekday(day),
}))
export const masterTimeZone = routine.timeZone
export const masterCategories: Category[] = [
  {
    id: '019ab000-0000-7000-8000-000000000001',
    name: 'งาน',
    color: '#5363C5',
    archived: false,
  },
  {
    id: '019ab000-0000-7000-8000-000000000002',
    name: 'สุขภาพ',
    color: '#247C59',
    archived: false,
  },
  {
    id: '019ab000-0000-7000-8000-000000000003',
    name: 'ส่วนตัว',
    color: '#A34375',
    archived: false,
  },
  {
    id: '019ab000-0000-7000-8000-000000000004',
    name: 'การเรียนรู้',
    color: '#9A531D',
    archived: false,
  },
]

const storageKey = 'weekly-calendar.master.v1'
const seeds = (): MasterRecord[] =>
  routine.activities.map(({ key, ...plan }) => ({
    id: key,
    revisions: [
      { action: 'created', recordedAt: null, plan: { ...plan, notes: '' } },
    ],
  }))

export function masterLatest(record: MasterRecord): MasterRevision {
  return record.revisions[record.revisions.length - 1]
}

function loadRecords(): MasterRecord[] {
  const json = localStorage.getItem(storageKey)
  if (json === null) return seeds()
  const data: unknown = JSON.parse(json)
  if (
    !Array.isArray(data) ||
    data.some(
      (record) =>
        !record ||
        typeof record.id !== 'string' ||
        !Array.isArray(record.revisions) ||
        !record.revisions.length,
    )
  ) {
    throw new Error('Invalid master schedule')
  }
  return data
}

export const useMasterSchedule = defineStore('masterSchedule', () => {
  const records = ref<MasterRecord[]>([])
  const loadError = ref('')

  function refresh() {
    try {
      records.value = loadRecords()
      loadError.value = ''
    } catch {
      loadError.value = 'อ่านตารางแม่แบบในเบราว์เซอร์ไม่สำเร็จ'
    }
  }
  refresh()

  const deleted = computed(() =>
    records.value.filter((record) => masterLatest(record).action === 'deleted'),
  )
  const entries = computed(() =>
    records.value.flatMap((record) => {
      const latest = masterLatest(record)
      if (latest.action === 'deleted') return []
      const plan = latest.plan
      const offsets = plan.isoWeekdays.map((day) => day - 1)
      if (plan.isoWeekdays.includes(7) && plan.endDayOffset > 0)
        offsets.push(-1)
      return offsets.map((offset) => ({
        id: record.id + ':' + offset,
        masterId: record.id,
        title: plan.title,
        categoryId: plan.categoryId,
        notes: plan.notes,
        startsAt: toUtc(addDays(monday, offset) + 'T' + plan.startLocalTime),
        endsAt: toUtc(
          addDays(monday, offset + plan.endDayOffset) + 'T' + plan.endLocalTime,
        ),
      }))
    }),
  )

  function commit(
    action: MasterRevision['action'],
    draft?: MasterPlan,
    original?: MasterRecord,
  ) {
    let next: MasterRecord[]
    try {
      next = loadRecords()
    } catch {
      throw new Error('อ่านข้อมูลเดิมไม่สำเร็จ ข้อมูลที่กรอกยังอยู่ในฟอร์ม')
    }
    if (original) {
      const current = next.find((record) => record.id === original.id)
      if (
        !current ||
        current.revisions.length !== original.revisions.length ||
        masterLatest(current).action === 'deleted'
      ) {
        records.value = next
        throw new Error('แผนนี้ถูกเปลี่ยนแล้ว ปิดฟอร์มและเปิดแผนอีกครั้งเพื่อดูข้อมูลล่าสุด')
      }
      current.revisions.push({
        action,
        recordedAt: new Date().toISOString(),
        plan: draft ?? masterLatest(current).plan,
      })
    } else if (draft) {
      next.push({
        id: crypto.randomUUID(),
        revisions: [
          {
            action: 'created',
            recordedAt: new Date().toISOString(),
            plan: draft,
          },
        ],
      })
    }
    try {
      localStorage.setItem(storageKey, JSON.stringify(next))
    } catch {
      throw new Error('บันทึกในเบราว์เซอร์ไม่สำเร็จ ลองอีกครั้ง')
    }
    records.value = next
  }

  return { records, deleted, entries, loadError, refresh, commit }
})
