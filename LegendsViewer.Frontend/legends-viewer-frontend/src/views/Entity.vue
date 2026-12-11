<script setup lang="ts">
import { useEntityStore } from '../stores/worldObjectStores';
import { useEntityMapStore } from '../stores/mapStore';
import WorldObjectPage from '../components/WorldObjectPage.vue';
import LegendsCardList from '../components/LegendsCardList.vue';
import ExpandableCard from '../components/ExpandableCard.vue';
import WarfareGraph from '../components/WarfareGraph.vue';
import MonarchTimeline from '../components/MonarchTimeline.vue';
import EntityPopulationCard from '../components/EntityPopulationCard.vue';
import NationCultureCard from '../components/NationCultureCard.vue';
import { computed, ComputedRef } from 'vue';
import { LegendLinkListData } from '../types/legends';

const store = useEntityStore()
const mapStore = useEntityMapStore()

const showPopulation = computed(() => {
    const entity = store.object;
    return Boolean(
        entity?.isCiv ||
        entity?.type?.toLowerCase() === 'civilization' ||
        (entity?.populations?.length ?? 0) > 0 ||
        (entity?.entityPopulation?.count ?? 0) > 0
    );
});

const warsList: ComputedRef<LegendLinkListData> = computed(() => ({
    title: 'Wars', items: store.object?.warList ?? [], icon: "mdi-sword-cross", subtitle: "Wars shaping the realm’s history"
}));

const noblePositionsList: ComputedRef<LegendLinkListData> = computed(() => ({
    title: 'Noble Positions', items: store.object?.entityPositionAssignmentsList ?? [], icon: "mdi-seal", subtitle: "The ruling elite, guiding the fate of realms and people"
}));

const otherBeforeLists: ComputedRef<LegendLinkListData[]> = computed(() => [
    { title: 'Related Factions and Groups', items: store.object?.entityEntityLinkList ?? [], icon: "mdi-account-group", subtitle: "The organizations and groups connected to this entity" },
    { title: 'Current Sites', items: store.object?.currentSiteList ?? [], icon: "mdi-home-outline", subtitle: "The sites held by this entity, from settlements to strongholds of power" },
    { title: 'Lost Sites', items: store.object?.lostSiteList ?? [], icon: "mdi-home-off-outline", subtitle: "Former strongholds and settlements once under the control of this entity" },
    { title: 'Worshipped Deities', items: store.object?.worshippedLinks ?? [], icon: "mdi-weather-sunset", subtitle: "The divine beings revered across the lands" },
]);

const afterLists: ComputedRef<LegendLinkListData[]> = computed(() => [
    { title: 'Related Sites', items: store.object?.entitySiteLinkList ?? [], icon: "mdi-home-switch-outline", subtitle: "The locations tied to this entity, from settlements to strongholds of power" },
]);

</script>

<template>
    <WorldObjectPage :store="store" :mapStore="mapStore" :object-type="'entity'">
        <template v-slot:type-specific-before-table>
            <NationCultureCard
                v-if="store.object?.id != null && (store.object.isCiv || store.object.type?.toLowerCase() === 'civilization')"
                :entity-id="store.object.id" />
            <v-col v-if="store.object?.civilizationEconomy" cols="12" xl="6" lg="6" md="12">
                <v-card title="Economy — Historical Figures" subtitle="GDP-style wealth proxies, not annual output" variant="text" prepend-icon="mdi-cash-multiple">
                    <v-card-text>
                        <div class="text-h6">GDP proxy: {{ store.object.civilizationEconomy.totalWealth?.toLocaleString() ?? 'Unknown' }}</div>
                        <div class="text-h6">GDP/C proxy: {{ store.object.civilizationEconomy.wealthPerKnownFigure?.toLocaleString(undefined, { maximumFractionDigits: 2 }) ?? 'Unknown' }}</div>
                        <div>{{ store.object.civilizationEconomy.knownAccounts.toLocaleString() }} of {{ store.object.civilizationEconomy.livingFigures.toLocaleString() }} living historical figures with recorded balances.</div>
                        <div v-if="store.object.civilizationEconomy.moneyHistoryFigures > 0" class="mt-3">
                            <div>Recorded lifetime trade: +{{ store.object.civilizationEconomy.tradeGains.toLocaleString() }} / −{{ store.object.civilizationEconomy.tradeLosses.toLocaleString() }}</div>
                            <div>Recorded lifetime gambling: +{{ store.object.civilizationEconomy.gamblingGains.toLocaleString() }} / −{{ store.object.civilizationEconomy.gamblingLosses.toLocaleString() }}</div>
                        </div>
                        <div v-else class="mt-3">Trade/gambling history not exported for these figures.</div>
                        <div>Figures with illicit funding evidence: {{ store.object.civilizationEconomy.fundingEvidenceFigures.toLocaleString() }} (amounts unknown).</div>
                        <div class="text-caption mt-2">Current affiliation; lifetime events may predate membership. Missing accounts are excluded from the mean. Neither event gains nor illicit evidence can be reconciled to current wealth.</div>
                    </v-card-text>
                </v-card>
            </v-col>
            <v-col v-if="store.object?.accountBalance != null" cols="12" xl="4" lg="6" md="12">
                <v-card title="Raw entity account" subtitle="World-generation field; not reliably saved" variant="text" prepend-icon="mdi-cash">
                    <v-card-text>
                        <div class="text-h5">{{ store.object.accountBalance.toLocaleString() }}</div>
                        Not total civilization wealth. Zero can reflect world-generation data lost on reload.
                    </v-card-text>
                </v-card>
            </v-col>
            <v-col v-if="showPopulation" cols="12" xl="6" lg="6" md="12">
                <EntityPopulationCard
                    :populations="store.object?.populations"
                    :entity-population="store.object?.entityPopulation" />
            </v-col>
            <v-col v-if="store.object?.warGraphData != null" cols="12" xl="4" lg="6" md="12">
                <ExpandableCard title="War Graph" subtitle="Scaled representation of faction roles in war"
                    icon="mdi-sword-cross">
                    <template #compact-content>
                        <WarfareGraph :key="'wargraph' + store.object.id" :data="store.object.warGraphData ?? []" />
                    </template>
                    <template #expanded-content>
                        <WarfareGraph :key="'wargraph-full' + store.object.id" :data="store.object?.warGraphData ?? []" :fullscreen="true" />
                    </template>
                </ExpandableCard>
            </v-col>

            <v-col v-if="warsList.items.length" cols="12" xl="4" lg="6" md="12">
                <LegendsCardList :list="warsList" />
            </v-col>

            <v-col v-if="noblePositionsList.items.length" cols="12" xl="4" lg="6" md="12">
                <LegendsCardList :list="noblePositionsList" />
            </v-col>

            <MonarchTimeline
                v-if="store.object?.id != null"
                :entityId="store.object.id"
                :isCiv="Boolean(store.object.isCiv || store.object.type?.toLowerCase() === 'civilization')"
                mode="primaryOnly"
            />
            <MonarchTimeline
                v-if="store.object?.id != null"
                :entityId="store.object.id"
                :isCiv="Boolean(store.object.isCiv || store.object.type?.toLowerCase() === 'civilization')"
                mode="otherPositions"
            />

            <template v-for="(list, i) in otherBeforeLists" :key="i">
                <v-col v-if="list?.items.length" cols="12" xl="4" lg="6" md="12">
                    <LegendsCardList :list="list" />
                </v-col>
            </template>
        </template>
        <template v-slot:type-specific-after-table>
            <template v-for="(list, i) in afterLists" :key="i">
                <v-col v-if="list?.items.length" cols="12" xl="4" lg="6" md="12">
                    <LegendsCardList :list="list" />
                </v-col>
            </template>
        </template>
    </WorldObjectPage>
</template>

<style scoped></style>