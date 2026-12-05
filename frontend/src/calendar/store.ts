import { defineStore } from 'pinia'
import { computed, ref } from 'vue'
import { errorMessage, httpCalendarApi } from './api'
import { summarizeWeek } from './layout'
import type { Category, Plan, PlanDraft } from './types'

export const isDemo = import.meta.env.VITE_CALENDAR_MODE === 'demo'
const calendarApi = isDemo
  ? import('./demo').then(({ demoCalendarApi }) => demoCalendarApi)
  : Promise.resolve(httpCalendarApi)

export const useCalendarStore = defineStore('calendar', () => {
  const week = ref('')
  const plans = ref<Plan[]>([])
  const categories = ref<Category[]>([])
  const loading = ref(false)
  const error = ref('')
  let requestId = 0

  const activePlans = computed(() =>
    plans.value.filter((plan) => !plan.deletedAt),
  )
  const deletedPlans = computed(() =>
    plans.value.filter((plan) => plan.deletedAt),
  )
  const summary = computed(() => summarizeWeek(activePlans.value, week.value))

  async function load(weekStart = week.value) {
    const id = ++requestId
    if (weekStart !== week.value) plans.value = []
    week.value = weekStart
    loading.value = true
    error.value = ''
    try {
      const api = await calendarApi
      const [nextPlans, nextCategories] = await Promise.all([
        api.listPlans(weekStart, true),
        api.listCategories(),
      ])
      if (id !== requestId) return false
      plans.value = nextPlans
      categories.value = nextCategories
      return true
    } catch (failure) {
      if (id === requestId)
        error.value = errorMessage(failure, 'โหลดตารางไม่สำเร็จ')
      return false
    } finally {
      if (id === requestId) loading.value = false
    }
  }

  async function save(draft: PlanDraft, plan?: Plan) {
    const api = await calendarApi
    if (plan) await api.updatePlan(plan, draft)
    else await api.createPlan(draft)
    await load()
  }

  async function remove(plan: Plan) {
    const api = await calendarApi
    await api.deletePlan(plan)
    await load()
  }

  return {
    activePlans,
    deletedPlans,
    categories,
    loading,
    error,
    summary,
    load,
    save,
    remove,
    async listRevisions(id: string) {
      return (await calendarApi).listRevisions(id)
    },
  }
})
