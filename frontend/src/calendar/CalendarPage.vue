<script setup lang="ts">
import { computed, nextTick, onMounted, onUnmounted, ref, watch } from 'vue'
import {
  addDays,
  bangkokDate,
  formatTimestamp,
  isWeekStart,
  mondayOf,
  weekLabel,
} from './time'
import { isDemo, useCalendarStore } from './store'
import { CalendarApiError, errorMessage } from './api'
import type { Plan } from './types'
import PlanForm from './PlanForm.vue'
import PlanHistory from './PlanHistory.vue'
import WeekBoard from './WeekBoard.vue'

type DialogView = 'form' | 'confirm' | 'history' | 'archive' | 'unavailable'

const store = useCalendarStore()
const today = bangkokDate()
const currentWeek = mondayOf(today)

function weekFromUrl() {
  const value = new URL(location.href).searchParams.get('weekStart')
  return isWeekStart(value) ? value : currentWeek
}
function updateUrl(week: string, replace = false) {
  const url = new URL(location.href)
  if (url.searchParams.get('weekStart') === week) return
  url.searchParams.set('weekStart', week)
  if (replace) history.replaceState(null, '', url)
  else history.pushState(null, '', url)
}

const week = ref(weekFromUrl())
const days = computed(() =>
  Array.from({ length: 7 }, (_, index) => addDays(week.value, index)),
)
const selectedDay = ref('')
watch(
  week,
  (value) => {
    selectedDay.value = value === currentWeek ? today : value
    void store.load(value)
  },
  { immediate: true, flush: 'sync' },
)

function goToWeek(value: string) {
  if (!isWeekStart(value)) return
  updateUrl(value)
  week.value = value
}
function onPopState() {
  week.value = weekFromUrl()
}
onMounted(() => {
  updateUrl(week.value, true)
  window.addEventListener('popstate', onPopState)
})
onUnmounted(() => window.removeEventListener('popstate', onPopState))

const plannedTime = computed(() => {
  const { minutes } = store.summary
  const hours = Math.floor(minutes / 60)
  const remainder = minutes % 60
  if (!hours) return remainder + ' นาที'
  return hours + ' ชม.' + (remainder ? ' ' + remainder + ' นาที' : '')
})

const dialog = ref<HTMLDialogElement>()
const heading = ref<HTMLElement>()
const addButton = ref<HTMLButtonElement>()
const view = ref<DialogView>('form')
const plan = ref<Plan>()
const start = ref('')
const editKey = ref(0)
const showForm = ref(false)
const busy = ref(false)
const actionError = ref('')
const conflict = ref(false)
const notice = ref('')
let opener: HTMLElement | null = null
let historyBack: 'form' | 'archive' | 'unavailable' = 'form'

const dialogTitle = computed(() => {
  if (view.value === 'confirm') return 'ยืนยันการลบแผน'
  if (view.value === 'archive') return 'แผนที่ลบแล้ว'
  if (view.value === 'history') return 'ประวัติการแก้ไข'
  if (view.value === 'unavailable') return 'ข้อมูลล่าสุดของแผน'
  return plan.value ? 'แก้ไขแผน' : 'เพิ่มแผน'
})

async function focusView() {
  await nextTick()
  if (view.value === 'form')
    dialog.value?.querySelector<HTMLElement>('#plan-title')?.focus()
  else heading.value?.focus()
}

function openDialog(next: DialogView) {
  opener =
    document.activeElement instanceof HTMLElement
      ? document.activeElement
      : null
  view.value = next
  dialog.value?.showModal()
  void focusView()
}

function addPlan(dateTime = selectedDay.value + 'T09:00') {
  plan.value = undefined
  start.value = dateTime
  showForm.value = true
  editKey.value++
  openDialog('form')
}

function editPlan(value: Plan) {
  plan.value = value
  start.value = selectedDay.value + 'T09:00'
  showForm.value = true
  editKey.value++
  openDialog('form')
}

function openArchive() {
  showForm.value = false
  openDialog('archive')
}

function changeView(next: DialogView) {
  actionError.value = ''
  conflict.value = false
  view.value = next
  void focusView()
}

function openHistory(value?: Plan) {
  historyBack = value
    ? 'archive'
    : view.value === 'unavailable'
      ? 'unavailable'
      : 'form'
  if (value) plan.value = value
  changeView('history')
}

function closeDialog() {
  dialog.value?.close()
}
function onClosed() {
  showForm.value = false
  plan.value = undefined
  if (opener?.isConnected && opener.getClientRects().length) opener.focus()
  else addButton.value?.focus()
  opener = null
}

function saved() {
  notice.value = plan.value ? 'บันทึกการแก้ไขแล้ว' : 'เพิ่มแผนแล้ว'
  closeDialog()
}

async function remove() {
  if (!plan.value || busy.value || conflict.value) return
  busy.value = true
  actionError.value = ''
  try {
    await store.remove(plan.value)
    notice.value = 'ลบแผนแล้ว'
    closeDialog()
  } catch (failure) {
    conflict.value = failure instanceof CalendarApiError && failure.conflict
    actionError.value = conflict.value
      ? 'แผนนี้มีการเปลี่ยนแปลงแล้ว เปิดข้อมูลล่าสุดก่อนลบอีกครั้ง'
      : errorMessage(failure, 'ลบแผนไม่สำเร็จ ลองอีกครั้ง')
  } finally {
    busy.value = false
  }
}

async function reloadPlan() {
  if (!plan.value || busy.value) return
  busy.value = true
  actionError.value = ''
  try {
    if (!(await store.load(week.value))) {
      actionError.value = store.error
      return
    }
    const id = plan.value.id
    const latest = store.activePlans.find((item) => item.id === id)
    if (latest) {
      plan.value = latest
      editKey.value++
      changeView('form')
      return
    }
    const deleted = store.deletedPlans.find((item) => item.id === id)
    if (deleted) openHistory(deleted)
    else changeView('unavailable')
  } finally {
    busy.value = false
  }
}
</script>

<template>
  <main class="calendar-page">
    <header class="page-heading">
      <div>
        <p v-if="isDemo" class="demo-label">โหมดสาธิต</p>
        <h1>ตารางชีวิต</h1>
      </div>
      <button
        ref="addButton"
        type="button"
        class="button primary add-button"
        :disabled="!store.categories.length"
        @click="addPlan()"
      >
        <span aria-hidden="true">+</span> เพิ่มแผน
      </button>
    </header>
    <section class="week-bar" aria-label="สรุปสัปดาห์">
      <div class="week-control">
        <h2>{{ weekLabel(week) }}</h2>
        <nav aria-label="เปลี่ยนสัปดาห์" class="week-nav">
          <button
            class="button square"
            type="button"
            aria-label="สัปดาห์ก่อนหน้า"
            @click="goToWeek(addDays(week, -7))"
          >
            ‹
          </button>
          <button class="button" type="button" @click="goToWeek(currentWeek)">
            สัปดาห์นี้
          </button>
          <button
            class="button square"
            type="button"
            aria-label="สัปดาห์ถัดไป"
            @click="goToWeek(addDays(week, 7))"
          >
            ›
          </button>
        </nav>
      </div>
      <dl class="week-stats" :aria-busy="store.loading">
        <div>
          <dt>จำนวนแผน</dt>
          <dd>
            {{
              store.loading || store.error ? '—' : store.summary.count + ' แผน'
            }}
          </dd>
        </div>
        <div>
          <dt>เวลาที่วางแผนไว้</dt>
          <dd>{{ store.loading || store.error ? '—' : plannedTime }}</dd>
        </div>
      </dl>
    </section>
    <div class="board-tools">
      <ul class="legend" aria-label="หมวดหมู่">
        <li
          v-for="category in store.categories"
          :key="category.id"
          :style="{ '--category': category.color }"
        >
          <span class="legend-dot" aria-hidden="true"></span>{{ category.name }}
        </li>
      </ul>
      <button
        type="button"
        class="text-button"
        :disabled="store.loading || !!store.error"
        @click="openArchive"
      >
        แผนที่ลบแล้ว<span v-if="store.deletedPlans.length">
          ({{ store.deletedPlans.length }})</span
        >
      </button>
    </div>

    <p class="sr-only" aria-live="polite">{{ notice }}</p>
    <p v-if="store.loading" class="calendar-state" role="status">
      กำลังโหลดตาราง…
    </p>
    <div v-else-if="store.error" class="calendar-state" role="alert">
      {{ store.error }}
      <button class="button" type="button" @click="store.load(week)">
        ลองใหม่
      </button>
    </div>
    <p v-else-if="!store.activePlans.length" class="calendar-state">
      สัปดาห์นี้ยังไม่มีแผน
    </p>
    <WeekBoard
      :days="days"
      :today="today"
      :selected-day="selectedDay"
      :plans="store.activePlans"
      :categories="store.categories"
      @select="selectedDay = $event"
      @add="store.categories.length && addPlan($event)"
      @edit="editPlan"
    />
    <p class="timezone">เวลาไทย (Asia/Bangkok)</p>

    <dialog
      ref="dialog"
      class="calendar-dialog"
      aria-labelledby="dialog-title"
      @close="onClosed"
      @cancel="busy && $event.preventDefault()"
    >
      <div class="dialog-content">
        <header class="dialog-heading">
          <h2 id="dialog-title" ref="heading" tabindex="-1">
            {{ dialogTitle }}
          </h2>
          <button
            type="button"
            class="button square"
            aria-label="ปิด"
            :disabled="busy"
            @click="closeDialog"
          >
            ×
          </button>
        </header>
        <PlanForm
          v-if="showForm"
          v-show="view === 'form'"
          :key="editKey"
          :plan="plan"
          :start="start"
          :categories="store.categories"
          :save="store.save"
          @done="saved"
          @close="closeDialog"
          @busy="busy = $event"
          @history="openHistory()"
          @confirm-delete="changeView('confirm')"
          @reload="reloadPlan"
        />
        <template v-if="view === 'confirm'">
          <p>ลบแผน “{{ plan?.title }}” จากปฏิทินหรือไม่</p>
          <p v-if="actionError" class="field-error" role="alert">
            {{ actionError }}
          </p>
          <div class="dialog-actions">
            <button
              type="button"
              class="button"
              :disabled="busy"
              @click="changeView('form')"
            >
              ยกเลิก
            </button>
            <button
              v-if="conflict"
              type="button"
              class="button"
              :disabled="busy"
              @click="reloadPlan"
            >
              เปิดข้อมูลล่าสุด
            </button>
            <button
              v-else
              type="button"
              class="button danger"
              :disabled="busy"
              @click="remove"
            >
              {{ busy ? 'กำลังลบ…' : 'ยืนยันลบแผน' }}
            </button>
          </div>
        </template>
        <template v-if="view === 'archive'">
          <p v-if="!store.deletedPlans.length">
            ไม่มีแผนที่ลบแล้วในช่วง {{ weekLabel(week) }}
          </p>
          <ul v-else class="archive-list">
            <li v-for="item in store.deletedPlans" :key="item.id">
              <button
                type="button"
                class="archive-item"
                @click="openHistory(item)"
              >
                <strong>{{ item.title }}</strong>
                <span v-if="item.deletedAt"
                  >ลบเมื่อ {{ formatTimestamp(item.deletedAt) }}</span
                >
              </button>
            </li>
          </ul>
        </template>
        <template v-if="view === 'history' && plan">
          <p class="history-title">{{ plan.title }}</p>
          <PlanHistory :id="plan.id" :load="store.listRevisions" />
          <div class="dialog-actions">
            <button
              type="button"
              class="button"
              @click="changeView(historyBack)"
            >
              ย้อนกลับ
            </button>
          </div>
        </template>
        <template v-if="view === 'unavailable'">
          <p>ไม่พบแผนนี้ในสัปดาห์ที่เปิดอยู่ แผนอาจถูกย้ายไปสัปดาห์อื่น</p>
          <div class="dialog-actions">
            <button type="button" class="button" @click="openHistory()">
              ดูประวัติและฉบับล่าสุด
            </button>
          </div>
        </template>
        <p
          v-if="view === 'form' && actionError"
          class="field-error"
          role="alert"
        >
          {{ actionError }}
        </p>
      </div>
    </dialog>
  </main>
</template>
