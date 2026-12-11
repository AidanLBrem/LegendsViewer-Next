<template>
  <div class="d-flex flex-wrap ga-2 mb-4">
    <v-chip prepend-icon="mdi-account-group">{{ members.length }} members</v-chip>
    <v-chip color="success">{{ living }} living</v-chip>
    <v-chip>{{ members.length - living }} deceased</v-chip>
    <v-chip v-if="descent">{{ descent }} descent</v-chip>
  </div>
  <v-card variant="outlined" class="mb-4">
    <v-card-title><v-icon icon="mdi-family-tree" size="small" /> Family tree</v-card-title>
    <v-card-text>
      <v-autocomplete v-if="large" v-model="focus" :items="members" item-title="name" item-value="id"
        label="Explore a member’s branch" hide-details class="mb-2" />
      <p class="text-caption">
        Arrows point from parent to child. Dashed lines show marriages, including past marriages.
        Gold borders mark notable members. Select a name to open its historical figure.
      </p>
      <p v-if="large" class="text-caption">Showing {{ visible.size }} of {{ members.length }} members closest to {{ focusName }}.</p>
      <FamilyTree :key="focus" :data="graph" />
    </v-card-text>
  </v-card>
  <v-card variant="outlined" class="mb-4">
    <v-card-title><v-icon icon="mdi-star-outline" size="small" /> Notable members</v-card-title>
    <v-card-text>
      <p v-if="!notable.length">No recorded rulers, officeholders, or slayers of historical figures.</p>
      <v-row v-else dense>
        <v-col v-for="member in notable.slice(0, 6)" :key="member.id" cols="12" sm="6" lg="4">
          <v-card height="100%" variant="tonal" :to="`/hf/${member.id}`">
            <v-card-text>
              <strong>{{ member.name }}</strong>
              <div>{{ distinction(member) }}</div>
              <div class="text-caption">{{ lifespan(member) }}</div>
            </v-card-text>
          </v-card>
        </v-col>
      </v-row>
      <v-btn v-if="notable.length > 6" variant="text" class="mt-2" @click="showNotable">Show all {{ notable.length }} notable members</v-btn>
    </v-card-text>
  </v-card>
  <v-card ref="directory" variant="outlined">
    <v-card-title>Member directory</v-card-title>
    <v-card-text>
      <v-row dense>
        <v-col cols="12" sm="8"><v-text-field v-model="search" label="Find a member or office" clearable hide-details /></v-col>
        <v-col cols="12" sm="4"><v-select v-model="filter" :items="['All members', 'Living', 'Deceased', 'Notable']" label="Show" hide-details /></v-col>
      </v-row>
      <v-data-table :headers="headers" :items="filtered" :items-per-page="25">
        <template #item.name="{ item }"><router-link :to="`/hf/${item.id}`">{{ item.name }}</router-link></template>
        <template #item.deathYear="{ item }">{{ lifespan(item) }}</template>
        <template #item.offices="{ item }">{{ item.offices.join(' · ') || '—' }}</template>
      </v-data-table>
    </v-card-text>
  </v-card>
</template>

<script setup lang="ts">
import { computed, ref } from 'vue'
import { useRouter } from 'vue-router'
import FamilyTree from './FamilyTree.vue'

export interface FamilyMember {
  id: number; name: string; offices: string[]; relationship: string; royal: boolean; civLeader: boolean
  birthYear: number; deathYear: number; notableKills: number
}
export interface FamilyLink { source: number; target: number; isMarriage: boolean }
const props = defineProps<{ members: FamilyMember[]; links: FamilyLink[]; living: number; descent?: string }>()
const router = useRouter()
const focus = ref(props.members.find(m => m.relationship === 'Founder')?.id ?? props.members[0]?.id)
const focusName = computed(() => props.members.find(m => m.id === focus.value)?.name)
const large = computed(() => props.members.length > 80)
const isNotable = (m: FamilyMember) => m.royal || m.civLeader || m.offices.length > 0 || m.notableKills > 0
const notable = computed(() => props.members.filter(isNotable).sort((a, b) =>
  Number(b.royal) - Number(a.royal) || Number(b.civLeader) - Number(a.civLeader) ||
  b.offices.length - a.offices.length || b.notableKills - a.notableKills || a.id - b.id))
function distinction(m: FamilyMember) {
  const title = m.royal ? 'Monarch' : m.civLeader ? 'Civilization leader' : ''
  const kills = m.notableKills ? `${m.notableKills} notable kill${m.notableKills === 1 ? '' : 's'}` : ''
  return [title, m.offices[0], kills].filter(Boolean).join(' · ')
}
function lifespan(m: FamilyMember) {
  return [m.deathYear === -1 ? 'Living' : 'Deceased', m.birthYear !== -1 && `born ${m.birthYear}`,
    m.deathYear !== -1 && `died ${m.deathYear}`].filter(Boolean).join(' · ')
}
const neighbors = computed(() => {
  const index = new Map(props.members.map(m => [m.id, [] as number[]]))
  for (const { source, target } of props.links) {
    index.get(source)?.push(target)
    index.get(target)?.push(source)
  }
  return index
})
const visible = computed(() => {
  if (!large.value) return new Set(props.members.map(m => m.id))
  const queue = [focus.value]
  const ids = new Set(queue)
  for (let i = 0; i < queue.length && ids.size < 40; i++) {
    for (const id of neighbors.value.get(queue[i]) ?? []) {
      if (ids.has(id)) continue
      ids.add(id)
      queue.push(id)
      if (ids.size === 40) break
    }
  }
  return ids
})
const graph = computed(() => ({
  nodes: props.members.filter(m => visible.value.has(m.id)).map(m => ({
    data: { id: String(m.id), label: `${m.name}\n${m.deathYear === -1 ? 'Living' : 'Deceased'}`, href: router.resolve(`/hf/${m.id}`).href },
    classes: [m.deathYear === -1 ? 'livingMember' : 'deceasedMember', isNotable(m) ? 'distinguished' : ''].join(' ')
  })),
  edges: props.links.filter(l => visible.value.has(l.source) && visible.value.has(l.target)).map(l => ({
    data: { source: String(l.source), target: String(l.target) }, classes: l.isMarriage ? 'marriage' : 'descent'
  }))
}))
const headers = [{ title: 'Member', key: 'name' }, { title: 'Life', key: 'deathYear' },
  { title: 'Membership', key: 'relationship' }, { title: 'Recorded offices', key: 'offices' }]
const directory = ref<{ $el: HTMLElement }>()
const search = ref('')
const filter = ref('All members')
const filtered = computed(() => {
  const query = (search.value || '').trim().toLowerCase()
  return props.members.filter(m => (filter.value !== 'Notable' || isNotable(m)) &&
    (filter.value !== 'Living' || m.deathYear === -1) && (filter.value !== 'Deceased' || m.deathYear !== -1) &&
    (!query || [m.name, ...m.offices].some(value => value.toLowerCase().includes(query))))
})
function showNotable() {
  search.value = ''
  filter.value = 'Notable'
  directory.value?.$el.scrollIntoView({ block: 'start' })
}
</script>
