<script setup lang="ts">
import { ref, watch } from 'vue'
import { errorMessage } from './api'
import { formatTimestamp } from './time'
import type { Revision } from './types'

const props = defineProps<{
  id: string
  load: (id: string) => Promise<Revision[]>
}>()
const loading = ref(false)
const error = ref('')
const entries = ref<Revision[]>([])
const actions: Record<Revision['action'], string> = {
  created: 'สร้างแผน',
  updated: 'แก้ไขแผน',
  deleted: 'ลบแผน',
}
let requestId = 0

async function loadHistory() {
  const request = ++requestId
  loading.value = true
  error.value = ''
  entries.value = []
  try {
    const history = await props.load(props.id)
    if (request === requestId)
      entries.value = [...history].sort((a, b) => b.number - a.number)
  } catch (failure) {
    if (request === requestId)
      error.value = errorMessage(failure, 'โหลดประวัติไม่สำเร็จ')
  } finally {
    if (request === requestId) loading.value = false
  }
}

watch(() => props.id, loadHistory, { immediate: true })
</script>

<template>
  <p v-if="loading" role="status">กำลังโหลดประวัติ…</p>
  <div v-else-if="error" role="alert">
    <p>{{ error }}</p>
    <button type="button" class="button" @click="loadHistory">ลองใหม่</button>
  </div>
  <p v-else-if="!entries.length">ยังไม่มีประวัติ</p>
  <ol v-else class="history-list">
    <li v-for="entry in entries" :key="entry.number">
      <div class="history-heading">
        <strong>ฉบับ {{ entry.number }} · {{ actions[entry.action] }}</strong>
        <time :datetime="entry.recordedAt">{{
          formatTimestamp(entry.recordedAt)
        }}</time>
      </div>
      <p>{{ entry.snapshot.title }} · {{ entry.snapshot.categoryName }}</p>
      <p class="muted">
        {{ formatTimestamp(entry.snapshot.startsAt) }} –
        {{ formatTimestamp(entry.snapshot.endsAt) }}
      </p>
      <p v-if="entry.snapshot.notes" class="history-notes">
        <strong>รายละเอียด</strong>{{ '\n' + entry.snapshot.notes }}
      </p>
    </li>
  </ol>
</template>
