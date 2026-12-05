<script
  setup
  lang="ts"
  generic="
    Entry extends Pick<
      Plan,
      'id' | 'title' | 'categoryId' | 'startsAt' | 'endsAt'
    > & { notes?: string | null }
  "
>
import { computed, onMounted, onUnmounted, ref, useTemplateRef } from 'vue'
import { layoutDay } from './layout'
import { timeLabel, weekday } from './time'
import type { Category, Plan } from './types'

const props = defineProps<{
  days: string[]
  selectedDay: string
  today?: string
  plans: Entry[]
  categories: Category[]
  hideDates?: boolean
  startHour?: number
}>()

const emit = defineEmits<{
  select: [day: string]
  add: [dateTime: string]
  edit: [plan: Entry]
}>()

const hours = Array.from({ length: 24 }, (_, hour) => timeLabel(hour))
const byCategory = computed(
  () => new Map(props.categories.map((category) => [category.id, category])),
)
const columns = computed(() =>
  props.days.map((date) => ({ date, cards: layoutDay(props.plans, date) })),
)
const scroll = useTemplateRef('scroll')
const scrollbarWidth = ref(0)
let observer: ResizeObserver | undefined

onMounted(() => {
  const area = scroll.value
  if (!area) return
  const firstHour = timeLabel(props.startHour ?? 7)
  const hourLabel = area.querySelector<HTMLElement>(
    `[data-hour="${firstHour}"]`,
  )
  area.scrollTop = hourLabel?.offsetTop ?? 0
  observer = new ResizeObserver(() => {
    scrollbarWidth.value = area.offsetWidth - area.clientWidth
  })
  observer.observe(area)
})
onUnmounted(() => observer?.disconnect())

function cardColor(categoryId: string) {
  const color = byCategory.value.get(categoryId)?.color
  return color && /^#[0-9a-f]{6}$/i.test(color) ? color : '#6e6280'
}
</script>

<template>
  <nav class="mobile-days" aria-label="เลือกวัน">
    <button
      v-for="day in days"
      :key="day"
      type="button"
      :aria-pressed="day === selectedDay"
      :aria-label="
        hideDates ? weekday(day) : weekday(day) + 'ที่ ' + Number(day.slice(-2))
      "
      @click="emit('select', day)"
    >
      <span>{{ weekday(day, true) }}</span>
      <strong v-if="!hideDates">{{ Number(day.slice(-2)) }}</strong>
    </button>
  </nav>

  <section
    class="board"
    :class="{ 'master-board': hideDates }"
    aria-label="ปฏิทินรายสัปดาห์"
    :style="{ '--scrollbar-width': scrollbarWidth + 'px' }"
  >
    <div class="board-grid board-heading">
      <div class="axis-heading">เวลา</div>
      <div
        v-for="day in days"
        :key="day"
        class="day-heading"
        :class="{ 'selected-day': day === selectedDay, today: day === today }"
        :aria-current="day === today ? 'date' : undefined"
      >
        <span>{{ weekday(day) }}</span>
        <strong v-if="!hideDates">{{ Number(day.slice(-2)) }}</strong>
      </div>
    </div>
    <div
      ref="scroll"
      class="board-scroll"
      tabindex="0"
      role="region"
      aria-label="ตารางเวลา 24 ชั่วโมง"
    >
      <div class="board-grid board-timeline">
        <div class="time-axis" aria-hidden="true">
          <div v-for="time in hours" :key="time" :data-hour="time">
            {{ time }}
          </div>
        </div>
        <div
          v-for="{ date, cards } in columns"
          :key="date"
          class="day-column"
          :class="{
            'selected-day': date === selectedDay,
            today: date === today,
          }"
        >
          <button
            v-for="time in hours"
            :key="time"
            class="time-slot"
            type="button"
            tabindex="-1"
            :aria-label="
              'เพิ่มแผน ' + (hideDates ? weekday(date) : date) + ' ' + time
            "
            @click="emit('add', date + 'T' + time)"
          >
            <span aria-hidden="true">+</span>
          </button>
          <button
            v-for="card in cards"
            :key="card.plan.id"
            type="button"
            class="plan-card"
            :class="{ compact: card.duration < 55 }"
            :style="{
              '--category': cardColor(card.plan.categoryId),
              top: (card.startMinute / 1440) * 100 + '%',
              height: (card.duration / 1440) * 100 + '%',
              left: (card.lane / card.laneCount) * 100 + '%',
              width: 100 / card.laneCount + '%',
            }"
            :title="
              card.plan.title +
              ' · ' +
              card.startLabel +
              '–' +
              card.endLabel +
              (card.plan.notes ? '\n' + card.plan.notes : '')
            "
            :aria-label="
              card.plan.title +
              ' · ' +
              weekday(date) +
              ' ' +
              card.startLabel +
              '–' +
              card.endLabel
            "
            @click="emit('edit', card.plan)"
          >
            <strong>{{ card.plan.title }}</strong>
            <span>{{ card.startLabel }}–{{ card.endLabel }}</span>
            <span v-if="card.plan.notes && card.duration >= 55">{{
              card.plan.notes
            }}</span>
          </button>
        </div>
      </div>
    </div>
  </section>
</template>
