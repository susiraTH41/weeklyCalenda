export interface Category {
  id: string
  name: string
  color: string
  archived: boolean
}

export interface PlanDraft {
  title: string
  categoryId: string
  startsAt: string
  endsAt: string
  notes: string | null
}

export interface Plan extends PlanDraft {
  id: string
  rowVersion: string
  deletedAt: string | null
}

export interface Revision {
  number: number
  action: 'created' | 'updated' | 'deleted'
  recordedAt: string
  snapshot: PlanDraft & { categoryName: string; categoryColor: string }
}

export interface CalendarApi {
  listPlans(weekStart: string, includeDeleted?: boolean): Promise<Plan[]>
  listCategories(): Promise<Category[]>
  createPlan(draft: PlanDraft): Promise<void>
  updatePlan(plan: Plan, draft: PlanDraft): Promise<void>
  deletePlan(plan: Plan): Promise<void>
  listRevisions(id: string): Promise<Revision[]>
}
