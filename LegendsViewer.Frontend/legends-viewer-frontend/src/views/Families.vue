<template>
  <v-card variant="text" prepend-icon="mdi-family-tree" :title="family?.summary.name || 'Families'">
    <v-card-text>
      <v-btn v-if="route.params.id" to="/families" variant="text" prepend-icon="mdi-arrow-left" class="mb-3">All families</v-btn>
      <v-alert v-if="error" type="error" variant="tonal">{{ error }}</v-alert>
      <v-progress-linear v-else-if="loading" indeterminate />
      <template v-else-if="family">
        <p class="mb-4">{{ family.summary.size }} recorded members · {{ family.summary.monarchs }} monarchs ·
          {{ family.summary.leaders }} civilization leaders · {{ family.summary.officeholders }} officeholders</p>
        <v-text-field v-model="memberSearch" label="Find a member or office" clearable hide-details />
        <v-data-table :headers="memberHeaders" :items="family.members" :search="memberSearch || ''" :items-per-page="25">
          <template #item.name="{ item }"><router-link :to="`/hf/${item.id}`">{{ item.name }}</router-link></template>
          <template #item.offices="{ item }">{{ item.offices.join(' · ') || '—' }}</template>
        </v-data-table>
      </template>
      <template v-else>
        <p class="mb-4">Each family connects at least two historical figures through recorded parent, child, or marriage ties, including past marriages.
          Families take their display name from a prominent member. Office counts include past holders and count each person once.</p>
        <v-row>
          <v-col cols="12" sm="6"><v-text-field v-model="search" label="Find a family by name" clearable hide-details /></v-col>
          <v-col cols="12" sm="6"><v-select v-model="filter" :items="filters" label="Show families" hide-details /></v-col>
        </v-row>
        <v-data-table class="mt-3" :headers="headers" :items="filtered" :sort-by="defaultSort" :items-per-page="25"
          no-data-text="No families match this selection.">
          <template #item.name="{ item }"><router-link :to="`/families/${item.id}`">{{ item.name }}</router-link></template>
        </v-data-table>
      </template>
    </v-card-text>
  </v-card>
</template>

<script setup lang="ts">
import { computed, ref, watch } from 'vue'
import { useRoute } from 'vue-router'
import { API_BASE_URL } from '../apiClient'
import { useWorldStore } from '../stores/worldStore'

interface Summary { id: number; name: string; size: number; monarchs: number; leaders: number; officeholders: number }
interface Family { summary: Summary; members: { id: number; name: string; offices: string[] }[] }

const route = useRoute()
const world = useWorldStore()
const families = ref<Summary[]>([])
const family = ref<Family>()
const search = ref('')
const memberSearch = ref('')
const filter = ref<'all' | 'monarchs' | 'leaders' | 'officeholders'>('all')
const filters = [
  { title: 'All families', value: 'all' }, { title: 'Royal families', value: 'monarchs' },
  { title: 'Civilization leaders', value: 'leaders' }, { title: 'Officeholding families', value: 'officeholders' }
]
const headers = [
  { title: 'Family', key: 'name' }, { title: 'Members', key: 'size' }, { title: 'Monarchs', key: 'monarchs' },
  { title: 'Civilization leaders', key: 'leaders' }, { title: 'Officeholders', key: 'officeholders' }
]
const memberHeaders = [{ title: 'Member', key: 'name' }, { title: 'Recorded offices', key: 'offices' }]
const defaultSort = [{ key: 'monarchs', order: 'desc' as const }, { key: 'leaders', order: 'desc' as const },
  { key: 'officeholders', order: 'desc' as const }, { key: 'size', order: 'desc' as const }]
const filtered = computed(() => families.value.filter(f =>
  (filter.value === 'all' || f[filter.value] > 0) && f.name.toLowerCase().includes((search.value || '').trim().toLowerCase())))
const error = ref('')
const loading = ref(false)

watch([() => route.params.id, () => world.world], async ([id], _, onCleanup) => {
  const controller = new AbortController()
  onCleanup(() => controller.abort())
  loading.value = true
  error.value = ''
  family.value = undefined
  memberSearch.value = ''
  try {
    const url = new URL(id ? `api/World/families/${encodeURIComponent(String(id))}` : 'api/World/families', API_BASE_URL)
    const response = await fetch(url, { signal: controller.signal })
    if (!response.ok) throw new Error(response.status === 404 ? 'Family not found in this world.' : 'Could not load families.')
    const data = await response.json()
    if (id) family.value = data
    else families.value = data
  } catch (e) {
    if (!controller.signal.aborted) error.value = e instanceof Error ? e.message : 'Could not load families.'
  } finally {
    if (!controller.signal.aborted) loading.value = false
  }
}, { immediate: true })
</script>
