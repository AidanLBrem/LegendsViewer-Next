<script setup lang="ts">
import { useWarStore } from '../stores/worldObjectStores';
import { useWarMapStore } from '../stores/mapStore';
import WorldObjectPage from '../components/WorldObjectPage.vue';
import LegendsCardList from '../components/LegendsCardList.vue';
import ExpandableCard from '../components/ExpandableCard.vue';
import DoughnutChart from '../components/DoughnutChart.vue';
import WarfareGraph from '../components/WarfareGraph.vue';
import WarfareOverviewCard from '../components/WarfareOverviewCard.vue';
import ArmyCompositionCard from '../components/ArmyCompositionCard.vue';
import { computed, ref, watch, ComputedRef } from 'vue';
import { LegendLinkListData } from '../types/legends';

const store = useWarStore()
const mapStore = useWarMapStore()


const coalitionGroups = computed(() => ['Attacking', 'Defending', 'Both sides', 'Unspecified'].map(side => ({
    side, members: (store.object?.coalitionMembers ?? []).filter(member => member.side === side)
})));
const selectedParticipant = ref<number | null>(null);
watch(() => store.object?.id, () => { selectedParticipant.value = null; });
const timeline = computed(() => {
    const member = store.object?.coalitionMembers?.find(m => m.id === selectedParticipant.value);
    return (store.object?.coalitionTimeline ?? []).filter(action =>
        !member || action.attackingLink === member.link || action.defendingLink === member.link);
});
const lists: ComputedRef<LegendLinkListData[]> = computed(() => [
    { title: 'War Overview', items: store.object?.miscList ?? [], icon: "mdi-swords-crossed", subtitle: "A summary of significant details of this war" },
    { title: 'Battles', items: store.object?.battleList ?? [], icon: "mdi-chess-bishop", subtitle: "Battles shaping the realm’s history" },
    { title: 'Notable Deaths', items: store.object?.notableDeathLinks ?? [], icon: "mdi-grave-stone", subtitle: "Key figures who died in this war" },
]);

</script>

<template>
    <WorldObjectPage :store="store" :mapStore="mapStore" :object-type="'war'">
        <template v-slot:type-specific-before-table>
            <v-col v-if="store.object" cols="12">
                <v-card title="Opposing coalitions" prepend-icon="mdi-swords-crossed" variant="text">
                    <v-card-text>
                        <p class="text-body-2 mb-3">The war roster establishes sides, while the first recorded battle or site action establishes when a faction was demonstrably fighting. An alliance pledge alone is not proof of joining this war.</p>
                        <v-row>
                            <v-col v-for="group in coalitionGroups.filter(g => g.members.length || g.side === 'Attacking' || g.side === 'Defending')" :key="group.side" cols="12" md="6">
                                <div class="coalition-heading" :class="group.side.toLowerCase()">{{ group.side }} coalition · {{ group.members.length }}</div>
                                <v-table density="compact">
                                    <thead><tr><th>Faction</th><th>First recorded action</th><th>Actions</th></tr></thead>
                                    <tbody>
                                        <tr v-for="member in group.members" :key="member.id">
                                            <td><span v-html="member.link"></span><div class="text-caption">{{ member.principal ? 'Named belligerent' : 'Other participant' }}</div></td>
                                            <td><template v-if="member.firstYear != null">Year {{ member.firstYear }}<div class="text-caption" v-html="member.firstAction"></div></template><span v-else>Unknown</span></td>
                                            <td>{{ member.engagements }}</td>
                                        </tr>
                                    </tbody>
                                </v-table>
                            </v-col>
                        </v-row>
                    </v-card-text>
                </v-card>
            </v-col>
            <v-col v-if="store.object" cols="12">
                <v-card title="War participation timeline" prepend-icon="mdi-timeline-clock-outline" variant="text">
                    <v-card-text>
                        <v-select v-model="selectedParticipant" :items="store.object.coalitionMembers ?? []" item-value="id"
                            :item-title="(m) => m.link.replace(/<[^>]*>/g, '')" label="Filter by faction" clearable density="compact" />
                        <div class="text-body-2 mb-2">Military actions identify the local attacker and defender, not necessarily their original war roles. Pledges show the parties promising support.</div>
                        <v-table density="compact" fixed-header height="420">
                            <thead><tr><th>Year</th><th>Event</th><th>Attacker / initiator</th><th>Defender / ally</th><th>Evidence</th></tr></thead>
                            <tbody>
                                <tr v-for="(action, index) in timeline" :key="index">
                                    <td>{{ action.year }}</td><td>{{ action.kind }}</td>
                                    <td v-html="action.attackingLink"></td><td v-html="action.defendingLink"></td>
                                    <td v-html="action.evidence"></td>
                                </tr>
                                <tr v-if="!timeline.length"><td colspan="5">No dated participation records found.</td></tr>
                            </tbody>
                        </v-table>
                    </v-card-text>
                </v-card>
            </v-col>
            <v-col cols="12" xl="6" lg="12" md="12">
                <WarfareOverviewCard
                    :attacker-deaths="store.object?.attackerDeathCount"
                    :defender-deaths="store.object?.defenderDeathCount"
                    :total-deaths="store.object?.deathCount"
                    :attacker-deployed="store.object?.attackerBattleDeployments"
                    :defender-deployed="store.object?.defenderBattleDeployments"
                    :site-outcomes="store.object?.siteOutcomes" />
            </v-col>
            <v-col v-if="store.object" cols="12" xl="6" lg="12" md="12">
                <v-card title="Lead-up to War" prepend-icon="mdi-timeline-clock-outline" variant="text">
                    <v-card-text>
                        <p class="text-body-2 mb-3">
                            Documented interactions between opposing coalitions over the preceding
                            {{ store.object.leadUpYears ?? 50 }} years. Opening events are shown only
                            when explicitly associated with this war.
                        </p>
                        <v-list v-if="store.object.leadUp?.length" max-height="360" class="overflow-y-auto">
                            <v-list-item v-for="(entry, index) in store.object.leadUp" :key="index">
                                <div class="text-subtitle-2">{{ entry.title }}</div>
                                <div class="text-body-2" v-html="entry.subtitle"></div>
                            </v-list-item>
                        </v-list>
                        <p v-else class="text-body-2">No identifiable pre-war encounters were found between these factions. Check the evidence audit below to see what was filtered out.</p>
                    </v-card-text>
                </v-card>
            </v-col>
            <v-col v-if="store.object" cols="12" xl="6" lg="12" md="12">
                <v-card title="Possible Causes and Historical Context" prepend-icon="mdi-magnify-scan" variant="text">
                    <v-card-text>
                        <p class="text-body-2 mb-3">
                            Clues from recorded events, not confirmed motives.
                            The Legends export does not provide a diplomatic-relations score,
                            cultural-ethics comparison or reliable declaration-of-war reason.
                        </p>
                        <v-list v-if="store.object.leadUpContext?.length" max-height="360" class="overflow-y-auto">
                            <v-list-item v-for="(entry, index) in store.object.leadUpContext" :key="index">
                                <div class="text-subtitle-2">{{ entry.title }}</div>
                                <div class="text-body-2" v-html="entry.subtitle"></div>
                            </v-list-item>
                        </v-list>
                    </v-card-text>
                </v-card>
            </v-col>
            <v-col v-if="store.object" cols="12">
                <v-expansion-panels variant="accordion">
                    <v-expansion-panel title="War lead-up evidence audit">
                        <v-expansion-panel-text>
                            <p class="text-body-2 mb-2">
                                Counts below describe the events attached to the factions and their identifiable governments, not every event in the world.
                                Unresolved faction links and unsupported event types are shown separately.
                            </p>
                            <v-list density="compact">
                                <v-list-item v-for="(entry, index) in store.object.leadUpDiagnostics ?? []" :key="index">
                                    <div class="text-subtitle-2">{{ entry.title }}</div>
                                    <div class="text-body-2" v-html="entry.subtitle"></div>
                                </v-list-item>
                            </v-list>
                        </v-expansion-panel-text>
                    </v-expansion-panel>
                </v-expansion-panels>
            </v-col>
            <v-col v-if="store.object?.attackerDeploymentsByRace?.labels?.length"
                cols="12" xl="4" lg="6" md="12">
                <ArmyCompositionCard
                    title="Attacker Deployments by Race"
                    subtitle="Summed battle deployments; repeated troops count multiple times"
                    :total="store.object?.attackerBattleDeployments ?? 0"
                    :chart-data="store.object.attackerDeploymentsByRace" />
            </v-col>
            <v-col v-if="store.object?.defenderDeploymentsByRace?.labels?.length"
                cols="12" xl="4" lg="6" md="12">
                <ArmyCompositionCard
                    title="Defender Deployments by Race"
                    subtitle="Summed battle deployments; repeated troops count multiple times"
                    :total="store.object?.defenderBattleDeployments ?? 0"
                    :chart-data="store.object.defenderDeploymentsByRace" />
            </v-col>
            <v-col v-if="store.object?.battleGraphData != null" cols="12" xl="4" lg="6" md="12">
                <ExpandableCard title="Battle Graph" subtitle="Scaled representation of faction roles in battle"
                    icon="mdi-chess-bishop">
                    <template #compact-content>
                        <WarfareGraph :key="'battlegraph' + store.object.id" :data="store.object.battleGraphData ?? []" />
                    </template>
                    <template #expanded-content>
                        <WarfareGraph :key="'battlegraph-full' + store.object.id" :data="store.object?.battleGraphData ?? []" :fullscreen="true" />
                    </template>
                </ExpandableCard>
            </v-col>
            <template v-for="(list, i) in lists" :key="i">
                <v-col v-if="list?.items.length" cols="12" xl="4" lg="6" md="12">
                    <LegendsCardList :list="list" />
                </v-col>
            </template>
           <v-col v-if="store.object?.deathsByRace?.labels != null && store.object?.deathsByRace?.labels?.length > 0"
                cols="12" xl="4" lg="6" md="12">
                <v-card title="Deaths by Race" :subtitle="'How many deaths were in this war, grouped by the race'"
                    height="400" variant="text">
                    <template v-slot:prepend>
                        <v-icon class="mr-2" icon="mdi-grave-stone" size="32px"></v-icon>
                    </template>
                    <v-card-text>
                        <DoughnutChart :chart-data="store.object?.deathsByRace" />
                    </v-card-text>
                </v-card>
            </v-col>
        </template>
    </WorldObjectPage>
</template>

<style scoped>
.coalition-heading { font-weight: 600; padding: 8px 12px; border-inline-start: 4px solid #888; }
.coalition-heading.attacking { border-color: #c95c5c; }
.coalition-heading.defending { border-color: #648fd6; }
</style>