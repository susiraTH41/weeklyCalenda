import type { CalendarApi, Category, Plan, PlanDraft, Revision } from './types'

export class CalendarApiError extends Error {
  constructor(
    readonly status: number,
    message: string,
    readonly fields: Record<string, string[]> = {},
  ) {
    super(message)
  }

  get conflict() {
    return this.status === 409 || this.status === 412
  }
}

async function request<T>(path: string, options?: RequestInit): Promise<T> {
  const response = await fetch('/api' + path, options)
  const json = response.headers.get('content-type')?.includes('json')
  if (!response.ok) {
    const problem = json ? await response.json().catch(() => ({})) : {}
    const message =
      problem?.detail ||
      problem?.title ||
      'ทำรายการไม่สำเร็จ (HTTP ' + response.status + ')'
    throw new CalendarApiError(response.status, message, problem?.errors)
  }
  if (options?.method) return undefined as T
  if (!json) throw new CalendarApiError(response.status, 'API ไม่ได้ส่งข้อมูล JSON')
  return response.json()
}

function planPath(plan: Pick<Plan, 'id'>) {
  return '/plans/' + encodeURIComponent(plan.id)
}

function writePlan(
  path: string,
  method: 'POST' | 'PUT' | 'DELETE',
  draft?: PlanDraft,
  plan?: Plan,
) {
  const headers = new Headers()
  if (draft) headers.set('Content-Type', 'application/json')
  if (plan) {
    const tag = plan.rowVersion
    headers.set('If-Match', tag.startsWith('"') ? tag : '"' + tag + '"')
  }
  return request<void>(path, {
    method,
    headers,
    body: draft && JSON.stringify(draft),
  })
}

export const httpCalendarApi: CalendarApi = {
  listPlans(weekStart, includeDeleted = false) {
    const params = new URLSearchParams({ weekStart })
    if (includeDeleted) params.set('includeDeleted', 'true')
    return request<Plan[]>('/plans?' + params)
  },
  listCategories: () => request<Category[]>('/categories'),
  createPlan: (draft) => writePlan('/plans', 'POST', draft),
  updatePlan: (plan, draft) => writePlan(planPath(plan), 'PUT', draft, plan),
  deletePlan: (plan) => writePlan(planPath(plan), 'DELETE', undefined, plan),
  listRevisions: (id) => request<Revision[]>(planPath({ id }) + '/revisions'),
}

export function errorMessage(error: unknown, fallback: string) {
  return error instanceof CalendarApiError ? error.message : fallback
}
