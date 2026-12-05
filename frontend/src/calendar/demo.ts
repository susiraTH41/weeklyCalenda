import { CalendarApiError } from './api'
import { plansInRange } from './layout'
import { addDays, bangkokDate, mondayOf, toUtc } from './time'
import type { CalendarApi, Category, Plan, Revision } from './types'

const categories: Category[] = [
  { id: 'work', name: 'งาน', color: '#7259b3', archived: false },
  { id: 'health', name: 'สุขภาพ', color: '#43846b', archived: false },
  { id: 'personal', name: 'ส่วนตัว', color: '#a56036', archived: false },
  { id: 'learning', name: 'การเรียนรู้', color: '#426da5', archived: false },
]
const plans = new Map<string, Plan>()
const history = new Map<string, Revision[]>()

function record(plan: Plan, action: Revision['action']) {
  const entries = history.get(plan.id) ?? []
  const category = categories.find(({ id }) => id === plan.categoryId)!
  const { title, categoryId, startsAt, endsAt, notes } = plan
  const number = entries.length + 1
  entries.push({
    number,
    action,
    recordedAt: new Date().toISOString(),
    snapshot: {
      title,
      categoryId,
      startsAt,
      endsAt,
      notes,
      categoryName: category.name,
      categoryColor: category.color,
    },
  })
  history.set(plan.id, entries)
  plans.set(plan.id, { ...plan, rowVersion: String(number) })
}

function currentPlan(plan: Plan) {
  const latest = plans.get(plan.id)
  if (!latest || latest.rowVersion !== plan.rowVersion || latest.deletedAt) {
    throw new CalendarApiError(412, 'แผนนี้มีการเปลี่ยนแปลงแล้ว')
  }
  return latest
}

const seed: [number, string, string, string, string][] = [
  [0, 'วางแผนสัปดาห์', 'work', '09:00', '10:30'],
  [0, 'เดินเล่นหลังเลิกงาน', 'health', '17:30', '18:30'],
  [1, 'ทำงานแบบมีสมาธิ', 'work', '10:00', '12:00'],
  [1, 'อ่านหนังสือ', 'learning', '14:00', '15:30'],
  [2, 'ออกกำลังกาย', 'health', '07:30', '08:30'],
  [2, 'ทบทวนภาษาอังกฤษ', 'learning', '13:00', '14:30'],
  [3, 'เขียนสรุปงาน', 'work', '09:30', '11:00'],
  [3, 'เตรียมประชุม', 'work', '10:15', '11:45'],
  [4, 'นัดกินข้าว', 'personal', '12:00', '13:30'],
  [5, 'วิ่งในสวน', 'health', '08:30', '10:00'],
  [5, 'จัดบ้าน', 'personal', '11:00', '12:30'],
  [6, 'เตรียมตัวสำหรับสัปดาห์หน้า', 'personal', '15:00', '16:30'],
]

const monday = mondayOf(bangkokDate())
for (const [index, [day, title, categoryId, start, end]] of seed.entries()) {
  const date = addDays(monday, day)
  record(
    {
      id: 'sample-' + index,
      title,
      categoryId,
      startsAt: toUtc(date + 'T' + start),
      endsAt: toUtc(date + 'T' + end),
      notes: null,
      rowVersion: '',
      deletedAt: null,
    },
    'created',
  )
}

export const demoCalendarApi: CalendarApi = {
  async listPlans(weekStart, includeDeleted) {
    const available = [...plans.values()].filter(
      (plan) => includeDeleted || !plan.deletedAt,
    )
    return structuredClone(plansInRange(available, weekStart, 7))
  },
  async listCategories() {
    return structuredClone(categories)
  },
  async createPlan(draft) {
    record(
      { ...draft, id: crypto.randomUUID(), rowVersion: '', deletedAt: null },
      'created',
    )
  },
  async updatePlan(plan, draft) {
    record({ ...currentPlan(plan), ...draft }, 'updated')
  },
  async deletePlan(plan) {
    record(
      { ...currentPlan(plan), deletedAt: new Date().toISOString() },
      'deleted',
    )
  },
  async listRevisions(id) {
    return structuredClone(history.get(id) ?? [])
  },
}
