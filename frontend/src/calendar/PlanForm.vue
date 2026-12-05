<script setup lang="ts">
import { computed, nextTick, reactive, ref } from 'vue'
import { CalendarApiError, errorMessage } from './api'
import { toLocalInput, toUtc } from './time'
import type { Category, Plan, PlanDraft } from './types'

const props = defineProps<{
  plan?: Plan
  start: string
  categories: Category[]
  save: (draft: PlanDraft, plan?: Plan) => Promise<void>
}>()

const emit = defineEmits<{
  done: []
  close: []
  history: []
  confirmDelete: []
  reload: []
  busy: [value: boolean]
}>()
const allowedCategories = computed(() =>
  props.categories.filter(
    (category) => !category.archived || category.id === props.plan?.categoryId,
  ),
)
const defaultEnd = new Date(
  Date.parse(toUtc(props.start)) + 60 * 60_000,
).toISOString()
const draft = reactive({
  title: props.plan?.title ?? '',
  categoryId: props.plan?.categoryId ?? '',
  startsAt: props.plan ? toLocalInput(props.plan.startsAt) : props.start,
  endsAt: props.plan
    ? toLocalInput(props.plan.endsAt)
    : toLocalInput(defaultEnd),
  notes: props.plan?.notes ?? '',
})
const fieldErrors = ref<Record<string, string>>({})
const error = ref('')
const conflict = ref(false)
const saving = ref(false)
const form = ref<HTMLFormElement>()

function draftTime(value: string, original?: string) {
  if (original && value === toLocalInput(original)) return original
  return toUtc(value)
}

async function focusError() {
  await nextTick()
  form.value?.querySelector<HTMLElement>('[aria-invalid="true"]')?.focus()
}

async function submit() {
  if (saving.value || conflict.value) return
  fieldErrors.value = {}
  error.value = ''
  const fields = fieldErrors.value
  if (!draft.title.trim()) fields.title = 'กรอกชื่อแผน'
  else if (draft.title.trim().length > 200)
    fields.title = 'ชื่อแผนต้องไม่เกิน 200 ตัวอักษร'
  if (!draft.categoryId) fields.categoryId = 'เลือกหมวดหมู่'
  if (!draft.startsAt) fields.startsAt = 'เลือกวันและเวลาเริ่ม'
  if (!draft.endsAt) fields.endsAt = 'เลือกวันและเวลาจบ'
  if (draft.notes.trim().length > 4000)
    fields.notes = 'รายละเอียดต้องไม่เกิน 4,000 ตัวอักษร'
  const startsAt = draft.startsAt
    ? draftTime(draft.startsAt, props.plan?.startsAt)
    : ''
  const endsAt = draft.endsAt ? draftTime(draft.endsAt, props.plan?.endsAt) : ''
  if (startsAt && endsAt && Date.parse(endsAt) <= Date.parse(startsAt)) {
    fields.endsAt = 'เวลาจบต้องอยู่หลังเวลาเริ่ม'
  }
  if (Object.keys(fields).length) {
    await focusError()
    return
  }

  saving.value = true
  emit('busy', true)
  try {
    await props.save(
      {
        title: draft.title.trim(),
        categoryId: draft.categoryId,
        startsAt,
        endsAt,
        notes: draft.notes.trim() || null,
      },
      props.plan,
    )
    emit('done')
  } catch (failure) {
    if (failure instanceof CalendarApiError) {
      conflict.value = failure.conflict
      for (const [key, messages] of Object.entries(failure.fields)) {
        const field = Object.keys(draft).find(
          (name) => name.toLowerCase() === key.split('.').at(-1)?.toLowerCase(),
        )
        if (field && messages.length) fields[field] = messages.join(' ')
      }
    }
    error.value = conflict.value
      ? 'แผนนี้มีการเปลี่ยนแปลงแล้ว เปิดข้อมูลล่าสุดก่อนแก้ไขอีกครั้ง'
      : errorMessage(failure, 'บันทึกแผนไม่สำเร็จ ลองอีกครั้ง')
  } finally {
    saving.value = false
    emit('busy', false)
  }
  if (Object.keys(fields).length) await focusError()
}
</script>

<template>
  <form ref="form" class="plan-form" novalidate @submit.prevent="submit">
    <fieldset :disabled="saving">
      <label for="plan-title">ชื่อแผน</label>
      <input
        id="plan-title"
        v-model="draft.title"
        maxlength="200"
        required
        :aria-invalid="!!fieldErrors.title"
        :aria-describedby="fieldErrors.title ? 'error-title' : undefined"
      />
      <p v-if="fieldErrors.title" id="error-title" class="field-error">
        {{ fieldErrors.title }}
      </p>

      <label for="plan-category">หมวดหมู่</label>
      <select
        id="plan-category"
        v-model="draft.categoryId"
        required
        :aria-invalid="!!fieldErrors.categoryId"
        :aria-describedby="
          fieldErrors.categoryId ? 'error-category' : undefined
        "
      >
        <option value="" disabled>เลือกหมวดหมู่</option>
        <option
          v-for="category in allowedCategories"
          :key="category.id"
          :value="category.id"
        >
          {{ category.name }}{{ category.archived ? ' (เก็บเข้าคลัง)' : '' }}
        </option>
      </select>
      <p v-if="fieldErrors.categoryId" id="error-category" class="field-error">
        {{ fieldErrors.categoryId }}
      </p>

      <div class="time-fields">
        <div>
          <label for="plan-start">วันและเวลาเริ่ม</label>
          <input
            id="plan-start"
            v-model="draft.startsAt"
            type="datetime-local"
            required
            :aria-invalid="!!fieldErrors.startsAt"
            :aria-describedby="fieldErrors.startsAt ? 'error-start' : undefined"
          />
          <p v-if="fieldErrors.startsAt" id="error-start" class="field-error">
            {{ fieldErrors.startsAt }}
          </p>
        </div>
        <div>
          <label for="plan-end">วันและเวลาจบ</label>
          <input
            id="plan-end"
            v-model="draft.endsAt"
            type="datetime-local"
            required
            :aria-invalid="!!fieldErrors.endsAt"
            :aria-describedby="fieldErrors.endsAt ? 'error-end' : undefined"
          />
          <p v-if="fieldErrors.endsAt" id="error-end" class="field-error">
            {{ fieldErrors.endsAt }}
          </p>
        </div>
      </div>
      <label for="plan-notes">รายละเอียด <span class="muted">(ถ้ามี)</span></label>
      <textarea
        id="plan-notes"
        v-model="draft.notes"
        rows="3"
        maxlength="4000"
        :aria-invalid="!!fieldErrors.notes"
        :aria-describedby="fieldErrors.notes ? 'error-notes' : undefined"
      />
      <p v-if="fieldErrors.notes" id="error-notes" class="field-error">
        {{ fieldErrors.notes }}
      </p>
    </fieldset>
    <p v-if="error" class="field-error" role="alert">{{ error }}</p>
    <button
      v-if="conflict"
      type="button"
      class="button"
      @click="emit('reload')"
    >
      เปิดข้อมูลล่าสุด
    </button>

    <div class="dialog-actions">
      <template v-if="plan">
        <button
          type="button"
          class="button danger-text"
          :disabled="saving || conflict"
          @click="emit('confirmDelete')"
        >
          ลบแผน
        </button>
        <button
          type="button"
          class="button"
          :disabled="saving"
          @click="emit('history')"
        >
          ดูประวัติ
        </button>
      </template>
      <span class="spacer"></span>
      <button
        type="button"
        class="button"
        :disabled="saving"
        @click="emit('close')"
      >
        ยกเลิก
      </button>
      <button
        type="submit"
        class="button primary"
        :disabled="saving || conflict"
      >
        {{ saving ? 'กำลังบันทึก…' : 'บันทึกแผน' }}
      </button>
    </div>
  </form>
</template>
