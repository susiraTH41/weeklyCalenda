<script setup lang="ts">
import { computed, nextTick, onMounted, onUnmounted, ref } from 'vue'
import {
  masterCategories,
  masterDays,
  masterLatest,
  masterTimeZone,
  masterWeekdays,
  useMasterSchedule,
  type MasterPlan,
  type MasterRecord,
  type MasterRevision,
} from './masterSchedule'
import { formatTimestamp, timeLabel } from './time'
import MasterPlanForm from './MasterPlanForm.vue'
import WeekBoard from './WeekBoard.vue'

type View = 'form' | 'confirm' | 'archive' | 'history'
const schedule = useMasterSchedule()
const selectedDay = ref(masterDays[0])
const dialog = ref<HTMLDialogElement>()
const heading = ref<HTMLElement>()
const addButton = ref<HTMLButtonElement>()
const view = ref<View>('form')
const record = ref<MasterRecord>()
const initial = ref<MasterPlan>()
const actionError = ref('')
const notice = ref('')
let opener: HTMLElement | null = null
let historyBack: 'archive' | 'form' = 'form'

const actions: Record<MasterRevision['action'], string> = {
  created: 'สร้างแผน',
  updated: 'แก้ไขแผน',
  deleted: 'ลบแผน',
}
const dialogTitle = computed(() => {
  if (view.value === 'archive') return 'แผนที่ลบแล้ว'
  if (view.value === 'history') return 'ประวัติการแก้ไข'
  if (view.value === 'confirm') return 'ยืนยันการลบแผน'
  return record.value ? 'แก้ไขแผน' : 'เพิ่มแผน'
})
const title = computed(
  () => record.value && masterLatest(record.value).plan.title,
)
const historyEntries = computed(
  () =>
    record.value?.revisions
      .map((revision, index) => ({ ...revision, number: index + 1 }))
      .reverse() ?? [],
)

function onStorage(event: StorageEvent) {
  if (event.storageArea === localStorage) schedule.refresh()
}
onMounted(() => window.addEventListener('storage', onStorage))
onUnmounted(() => window.removeEventListener('storage', onStorage))

async function show(next: View) {
  view.value = next
  actionError.value = ''
  if (dialog.value && !dialog.value.open) {
    opener =
      document.activeElement instanceof HTMLElement
        ? document.activeElement
        : null
    dialog.value.showModal()
  }
  await nextTick()
  if (next === 'form')
    dialog.value?.querySelector<HTMLElement>('#master-title')?.focus()
  else heading.value?.focus()
}

function openNew(dateTime = selectedDay.value + 'T09:00') {
  const [date, time] = dateTime.split('T')
  const hour = Number(time.slice(0, 2))
  record.value = undefined
  initial.value = {
    title: '',
    categoryId: '',
    isoWeekdays: [masterDays.indexOf(date) + 1],
    startLocalTime: time,
    endLocalTime: timeLabel((hour + 1) % 24),
    endDayOffset: hour === 23 ? 1 : 0,
    notes: '',
  }
  void show('form')
}

function edit(id: string) {
  const found = schedule.records.find((item) => item.id === id)
  if (!found) return
  record.value = found
  initial.value = masterLatest(found).plan
  void show('form')
}

function openHistory(item?: MasterRecord) {
  if (item) record.value = item
  historyBack = item ? 'archive' : 'form'
  void show('history')
}

function openArchive() {
  initial.value = undefined
  void show('archive')
}

function onClose() {
  record.value = undefined
  initial.value = undefined
  if (opener?.isConnected) opener.focus()
  else addButton.value?.focus()
  opener = null
}

function commit(action: MasterRevision['action'], draft?: MasterPlan) {
  actionError.value = ''
  try {
    schedule.commit(action, draft, record.value)
    notice.value = action === 'deleted' ? 'ลบแผนแล้ว' : 'บันทึกแผนแล้ว'
    dialog.value?.close()
  } catch (failure) {
    actionError.value =
      failure instanceof Error ? failure.message : 'บันทึกแผนไม่สำเร็จ'
  }
}

function daysLabel(plan: MasterPlan) {
  return masterWeekdays
    .filter((day) => plan.isoWeekdays.includes(day.number))
    .map((day) => day.name)
    .join(', ')
}
</script>

<template>
  <main class="calendar-page">
    <header class="page-heading">
      <h1>ตารางชีวิต</h1>
      <button
        ref="addButton"
        type="button"
        class="button primary add-button"
        @click="openNew()"
      >
        <span aria-hidden="true">+</span> เพิ่มแผน
      </button>
    </header>
    <div class="board-tools">
      <ul class="legend" aria-label="หมวดหมู่">
        <li
          v-for="category in masterCategories"
          :key="category.id"
          :style="{ '--category': category.color }"
        >
          <span class="legend-dot" aria-hidden="true"></span>{{ category.name }}
        </li>
      </ul>
      <button type="button" class="text-button" @click="openArchive">
        แผนที่ลบแล้ว<span v-if="schedule.deleted.length">
          ({{ schedule.deleted.length }})</span
        >
      </button>
    </div>
    <p v-if="schedule.loadError" class="calendar-state" role="alert">
      {{ schedule.loadError }}
    </p>
    <p class="sr-only" aria-live="polite">{{ notice }}</p>
    <WeekBoard
      :days="masterDays"
      :selected-day="selectedDay"
      :plans="schedule.entries"
      :categories="masterCategories"
      :start-hour="5"
      hide-dates
      @select="selectedDay = $event"
      @add="openNew"
      @edit="edit($event.masterId)"
    />
    <p class="timezone">เวลาไทย ({{ masterTimeZone }})</p>

    <dialog
      ref="dialog"
      class="calendar-dialog"
      aria-labelledby="master-dialog-title"
      @close="onClose"
    >
      <div class="dialog-content">
        <header class="dialog-heading">
          <h2 id="master-dialog-title" ref="heading" tabindex="-1">
            {{ dialogTitle }}
          </h2>
          <button
            type="button"
            class="button square"
            aria-label="ปิด"
            @click="dialog?.close()"
          >
            ×
          </button>
        </header>

        <MasterPlanForm
          v-if="initial"
          v-show="view === 'form'"
          :initial="initial"
          @save="commit(record ? 'updated' : 'created', $event)"
        />
        <p v-if="actionError" class="field-error" role="alert">
          {{ actionError }}
        </p>

        <div v-if="view === 'form'" class="dialog-actions">
          <template v-if="record">
            <button
              type="button"
              class="button danger-text"
              @click="show('confirm')"
            >
              ลบแผน
            </button>
            <button type="button" class="button" @click="openHistory()">
              ดูประวัติ
            </button>
          </template>
          <span class="spacer"></span>
          <button type="button" class="button" @click="dialog?.close()">
            ยกเลิก
          </button>
          <button type="submit" form="master-plan-form" class="button primary">
            บันทึกแผน
          </button>
        </div>

        <template v-if="view === 'confirm'">
          <p>ลบแผน “{{ title }}” จากทุกวันที่เลือกหรือไม่</p>
          <div class="dialog-actions">
            <button type="button" class="button" @click="show('form')">
              ยกเลิก
            </button>
            <button
              type="button"
              class="button danger"
              @click="commit('deleted')"
            >
              ยืนยันลบแผน
            </button>
          </div>
        </template>

        <template v-if="view === 'archive'">
          <p v-if="!schedule.deleted.length">ยังไม่มีแผนที่ลบแล้ว</p>
          <ul v-else class="archive-list">
            <li v-for="item in schedule.deleted" :key="item.id">
              <button
                type="button"
                class="archive-item"
                @click="openHistory(item)"
              >
                <strong>{{ masterLatest(item).plan.title }}</strong>
              </button>
            </li>
          </ul>
        </template>

        <template v-if="view === 'history'">
          <p class="history-title">{{ title }}</p>
          <ol class="history-list">
            <li v-for="entry in historyEntries" :key="entry.number">
              <div class="history-heading">
                <strong
                  >ฉบับ {{ entry.number }} · {{ actions[entry.action] }}</strong
                >
                <time v-if="entry.recordedAt" :datetime="entry.recordedAt">{{
                  formatTimestamp(entry.recordedAt)
                }}</time>
              </div>
              <p>
                {{ entry.plan.title }} ·
                {{
                  masterCategories.find(
                    (category) => category.id === entry.plan.categoryId,
                  )?.name
                }}
              </p>
              <p class="muted">{{ daysLabel(entry.plan) }}</p>
              <p>
                {{ entry.plan.startLocalTime }}–{{ entry.plan.endLocalTime
                }}{{ entry.plan.endDayOffset ? ' (จบวันถัดไป)' : '' }}
              </p>
              <p v-if="entry.plan.notes" class="history-notes">
                <strong>รายละเอียด</strong>{{ '\n' + entry.plan.notes }}
              </p>
            </li>
          </ol>
          <div class="dialog-actions">
            <button type="button" class="button" @click="show(historyBack)">
              ย้อนกลับ
            </button>
          </div>
        </template>
      </div>
    </dialog>
  </main>
</template>
