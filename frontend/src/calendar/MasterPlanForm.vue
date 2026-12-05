<script setup lang="ts">
import { nextTick, reactive, ref } from 'vue'
import {
  masterCategories,
  masterWeekdays,
  type MasterPlan,
} from './masterSchedule'

const props = defineProps<{ initial: MasterPlan }>()
const emit = defineEmits<{ save: [plan: MasterPlan] }>()
const draft = reactive({
  ...props.initial,
  isoWeekdays: [...props.initial.isoWeekdays],
  notes: props.initial.notes ?? '',
})
const error = ref('')
const invalid = ref('')
const form = ref<HTMLFormElement>()

async function save() {
  error.value = ''
  invalid.value = ''
  if (!draft.title.trim()) {
    error.value = 'กรอกชื่อแผน'
    invalid.value = 'master-title'
  } else if (!draft.categoryId) {
    error.value = 'เลือกหมวดหมู่'
    invalid.value = 'master-category'
  } else if (!draft.isoWeekdays.length) {
    error.value = 'เลือกวันอย่างน้อยหนึ่งวัน'
    invalid.value = 'master-day-1'
  } else if (!draft.startLocalTime) {
    error.value = 'ระบุเวลาเริ่ม'
    invalid.value = 'master-start'
  } else if (
    !draft.endLocalTime ||
    (!draft.endDayOffset && draft.endLocalTime <= draft.startLocalTime)
  ) {
    error.value = 'ระบุเวลาจบหลังเวลาเริ่ม หรือเลือกว่าจบวันถัดไป'
    invalid.value = 'master-end'
  } else if (draft.notes.trim().length > 4000) {
    error.value = 'รายละเอียดต้องไม่เกิน 4,000 ตัวอักษร'
    invalid.value = 'master-notes'
  }

  if (error.value) {
    await nextTick()
    form.value?.querySelector<HTMLElement>('[aria-invalid="true"]')?.focus()
    return
  }

  emit('save', {
    ...draft,
    title: draft.title.trim(),
    notes: draft.notes.trim(),
    isoWeekdays: [...draft.isoWeekdays].sort((a, b) => a - b),
  })
}
</script>

<template>
  <form
    id="master-plan-form"
    ref="form"
    class="plan-form"
    novalidate
    @submit.prevent="save"
  >
    <label for="master-title">ชื่อแผน</label>
    <input
      id="master-title"
      v-model="draft.title"
      maxlength="200"
      required
      :aria-invalid="invalid === 'master-title'"
    />

    <label for="master-category">หมวดหมู่</label>
    <select
      id="master-category"
      v-model="draft.categoryId"
      required
      :aria-invalid="invalid === 'master-category'"
    >
      <option value="" disabled>เลือกหมวดหมู่</option>
      <option
        v-for="category in masterCategories"
        :key="category.id"
        :value="category.id"
      >
        {{ category.name }}
      </option>
    </select>

    <fieldset class="master-day-picker">
      <legend>วันที่ทำซ้ำ</legend>
      <div class="master-weekdays">
        <label v-for="day in masterWeekdays" :key="day.number">
          <input
            :id="'master-day-' + day.number"
            v-model="draft.isoWeekdays"
            type="checkbox"
            :value="day.number"
            :aria-invalid="invalid === 'master-day-' + day.number"
          />
          {{ day.name }}
        </label>
      </div>
    </fieldset>

    <div class="time-fields">
      <div>
        <label for="master-start">เวลาเริ่ม</label>
        <input
          id="master-start"
          v-model="draft.startLocalTime"
          type="time"
          required
          :aria-invalid="invalid === 'master-start'"
        />
      </div>
      <div>
        <label for="master-end">เวลาจบ</label>
        <input
          id="master-end"
          v-model="draft.endLocalTime"
          type="time"
          required
          :aria-invalid="invalid === 'master-end'"
        />
      </div>
    </div>
    <label class="master-overnight">
      <input
        v-model="draft.endDayOffset"
        type="checkbox"
        :true-value="1"
        :false-value="0"
      />
      จบวันถัดไป
    </label>

    <label for="master-notes">
      รายละเอียด <span class="muted">(ถ้ามี)</span>
    </label>
    <textarea
      id="master-notes"
      v-model="draft.notes"
      rows="3"
      maxlength="4000"
      :aria-invalid="invalid === 'master-notes'"
      aria-describedby="master-detail-hint"
    />
    <p id="master-detail-hint" class="muted">ใช้รายละเอียดนี้กับทุกวันที่มีกิจกรรมนี้</p>
    <p v-if="error" class="field-error" role="alert">{{ error }}</p>
  </form>
</template>
