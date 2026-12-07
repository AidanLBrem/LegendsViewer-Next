<template>
  <div class="map-container">
    <div id="map" style="height: 100%;"></div>
    <div v-if="mapError" class="map-error" role="alert">{{ mapError }}</div>
    <div v-if="mapProgress" class="map-progress" role="status">{{ mapProgress }}</div>
    <div class="site-color-selector" :class="{ 'site-color-selector--collapsed': !siteColorsExpanded }">
      <button type="button" class="map-panel-toggle" aria-controls="site-color-panel-content"
        :aria-expanded="siteColorsExpanded" @click="siteColorsExpanded = !siteColorsExpanded">
        <strong>Map colors</strong>
        <span aria-hidden="true">{{ siteColorsExpanded ? '▾' : '▸' }}</span>
      </button>
      <div id="site-color-panel-content" v-show="siteColorsExpanded" class="site-color-selector__body">
        <div class="nation-color-buttons" role="group" aria-label="Color nations by">
          <button v-for="mode in nationColorModes" :key="mode" type="button" :disabled="!historyReady"
            :aria-pressed="nationColorMode === mode" @click="chooseNationMode(mode)">{{ mode }}</button>
        </div>
        <template v-if="nationColorMode === 'Nation'">
        <label for="site-color-mode">Site colors</label>
        <select id="site-color-mode" v-model="siteColorMode">
          <option value="current">Owner in selected year</option>
          <option value="origin">Origin nation</option>
        </select>
        </template>
        <template v-if="nationColorMode === 'Practice'">
          <label for="map-practice">Practice</label>
          <select id="map-practice" v-model="practice">
            <option v-for="option in practiceOptions" :key="option.key" :value="option.key">{{ option.label }}</option>
          </select>
          <small>World-export policies where available, otherwise vanilla estimates for known civilizations.
            Policies reflect the export date.</small>
        </template>
        <template v-if="nationColorMode === 'Diplomacy'">
          <label for="map-perspective">Relations with</label>
          <select id="map-perspective" v-model.number="selectedNationId">
            <option v-for="nation in sortedNationOptions" :key="nation.id" :value="nation.id">{{ nation.name }}</option>
          </select>
          <label for="map-perspective-sort">Sort nations</label>
          <select id="map-perspective-sort" v-model="nationSortKey">
            <option value="sites-desc">Most current sites</option>
          <option value="extent-desc">Maximum extent (land tiles)</option>
            <option value="population-desc">Population: highest first</option>
            <option value="population-asc">Population: lowest first</option>
            <option value="name-asc">Name: A–Z</option>
          </select>
          <small>As of year {{ selectedYear }}. Unmet means no recorded contact. Population order uses current site counts from the import.</small>
        </template>
        <template v-if="nationColorMode !== 'Nation'">
          <span v-if="nationDataMessage" role="status">{{ nationDataMessage }}</span>
          <div class="nation-color-legend" aria-label="Map color legend">
            <span v-for="item in colorLegend" :key="item.label"><i :style="{backgroundColor: item.color}" />{{ item.label }}</span>
          </div>
        </template>
        <div class="site-visibility-options" role="group" aria-label="Visible site types">
          <label><input type="checkbox" v-model="showMonasteries" :disabled="!historyReady" /> Monasteries</label>
          <label><input type="checkbox" v-model="showCamps" :disabled="!historyReady" /> Camps</label>
          <label><input type="checkbox" v-model="showCaves" :disabled="!historyReady" /> Caves</label>
          <label><input type="checkbox" v-model="showNecromancers" :disabled="!historyReady" /> Show necromancers</label>
        </div>
        <div class="site-visibility-options atlas-options" role="group" aria-label="Historical atlas overlays">
          <strong>Historical atlas</strong>
          <label><input type="checkbox" v-model="showEstimatedTerritories" :disabled="!historyReady" /> Estimated territories</label>
          <label><input type="checkbox" v-model="showBorderLines" :disabled="!historyReady || !showEstimatedTerritories" /> Show border lines</label>
          <label><input type="checkbox" v-model="filterMinorPowers" :disabled="!historyReady" /> Filter minor powers (≤1 site)</label>
          <label><input type="checkbox" v-model="showHistoricalBattles" :disabled="!historyReady" /> Battles / sieges</label>
          <label><input type="checkbox" v-model="showHistoricalCampaigns" :disabled="!historyReady" /> War campaigns</label>
          <label><input type="checkbox" v-model="showHistoricalSiteOutcomes" :disabled="!historyReady" /> Conquests / raids</label>
        </div>
      </div>
    </div>
    <section v-if="historyReady" class="history-stepper" aria-label="Map history">
      <div class="history-stepper__title">
        <strong>History</strong>
        <span>Year {{ selectedYear.toLocaleString() }}</span>
      </div>
      <div v-if="historicalStatus" class="text-caption" role="status">{{ historicalStatus }}</div>
      <div class="history-stepper__actions">
        <button type="button" title="Previous recorded event" aria-label="Previous recorded event"
          :disabled="selectedYear <= 0" @click="jumpToHistoryChange(-1)">⏮</button>
        <button type="button" title="Previous year" aria-label="Previous year"
          :disabled="selectedYear <= 0" @click="stepHistoryYear(-1)">−1</button>
        <button type="button" :aria-label="historyPlaying ? 'Pause history' : 'Play history'"
          :disabled="historyMaxYear === 0" @click="toggleHistoryPlayback">
          {{ historyPlaying ? 'Pause' : 'Play' }}
        </button>
        <button type="button" title="Next year" aria-label="Next year"
          :disabled="selectedYear >= historyMaxYear" @click="stepHistoryYear(1)">+1</button>
        <button type="button" title="Next recorded event" aria-label="Next recorded event"
          :disabled="selectedYear >= historyMaxYear" @click="jumpToHistoryChange(1)">⏭</button>
        <button type="button" title="Return to the latest year" aria-label="Return to present"
          :disabled="selectedYear >= historyMaxYear" @click="goToPresent">Present</button>
      </div>
      <input class="history-stepper__range" type="range" min="0" :max="historyMaxYear" step="1"
        :value="selectedYear" :aria-valuetext="'Year ' + selectedYear"
        aria-label="Historical year" @input="onHistorySliderInput" />
      <div class="history-stepper__limits">
        <span>0</span><span>{{ historyMaxYear.toLocaleString() }}</span>
      </div>
      <small v-if="historyMaxYear === 0">
        No dated site ownership records are available for this world.
      </small>
      <small v-else>
        Recorded battles, sieges, and site actions appear in their event year.
        Dashed campaign lines connect known faction locations, not recorded army movements.
        Shaded territory is estimated from settlement locations, not exact borders.
      </small>
    </section>
    <section v-if="historyReady && nationOptions.length" class="nation-expansion-panel"
      aria-label="Historical territorial expansion">
      <button type="button" class="map-panel-toggle" :aria-expanded="nationExpansionExpanded"
        aria-controls="nation-expansion-details" @click="nationExpansionExpanded = !nationExpansionExpanded">
        <strong>Territorial expansion</strong>
        <span aria-hidden="true">{{ nationExpansionExpanded ? '▾' : '▸' }}</span>
      </button>
      <div id="nation-expansion-details" v-show="nationExpansionExpanded" class="nation-expansion-panel__body">
        <label for="nation-expansion-selector">Civilization or faction</label>
        <select id="nation-expansion-selector" v-model.number="selectedNationId">
          <option v-for="nation in sortedNationOptions" :key="nation.id" :value="nation.id">
            {{ nation.name }}
          </option>
        </select>
        <label for="nation-expansion-sort">Sort nations</label>
        <select id="nation-expansion-sort" v-model="nationSortKey">
          <option value="sites-desc">Most current sites</option>
          <option value="population-desc">Population: highest first</option>
          <option value="population-asc">Population: lowest first</option>
          <option value="name-asc">Name: A–Z</option>
        </select>
        <small>Population order uses the imported populations of current sites, not historical estimates.</small>
        <div class="nation-expansion-panel__navigation">
          <button type="button" :disabled="extentBusy || !extentAvailable" @click="calculateMaximumExtent">
            {{ extentBusy ? 'Calculating…' : maximumExtents ? 'Recalculate maximum extent' : 'Calculate maximum extent' }}
          </button>
          <button v-if="extentBusy" type="button" @click="cancelMaximumExtent">Cancel</button>
        </div>
        <small v-if="extentStatus" role="status">{{ extentStatus }}</small>
        <div class="nation-expansion-panel__metrics">
          <div><span>Maximum extent (land tiles)</span>
            <strong>{{ maximumExtents ? (selectedMaximumExtent?.tiles ?? 0).toLocaleString() : '—' }}</strong></div>
          <div v-if="selectedMaximumExtent"><span>Maximum extent year</span>
            <strong>{{ selectedMaximumExtent.year }}</strong></div>
          <div><span>Owned sites in year {{ selectedYear }}</span>
            <strong>{{ nationSnapshot?.sites ?? 0 }}</strong></div>
          <div><span>Estimated land tiles</span>
            <strong>{{ selectedNationArea == null ? '—' : selectedNationArea.toLocaleString() }}</strong></div>
          <div><span>Peak owned sites</span>
            <strong>{{ nationHistory?.peakSites ?? 0 }} (year {{ nationHistory?.peakYear ?? 0 }})</strong></div>
          <div><span>Sites gained since year 0</span>
            <strong>+{{ nationSnapshot?.totalGained ?? 0 }}</strong></div>
          <div><span>Sites lost since year 0</span>
            <strong>−{{ nationSnapshot?.totalLost ?? 0 }}</strong></div>
        </div>
        <div v-if="nationSnapshot && (nationSnapshot.gained || nationSnapshot.lost)"
          class="nation-expansion-panel__change">
          Year {{ nationSnapshot.year }}: +{{ nationSnapshot.gained }} gained,
          −{{ nationSnapshot.lost }} lost
        </div>
        <div class="nation-expansion-panel__navigation">
          <button type="button" @click="jumpToNationChange(-1)">Previous change</button>
          <button type="button" @click="jumpToNationPeak">Peak sites</button>
          <button type="button" :disabled="!selectedMaximumExtent" @click="jumpToMaximumExtent">Peak extent</button>
          <button type="button" @click="jumpToNationChange(1)">Next change</button>
        </div>
        <div class="nation-expansion-panel__chart-heading">
          <strong>Historical site ownership</strong>
          <span>Peak: {{ nationHistory?.peakSites ?? 0 }}</span>
        </div>
        <svg viewBox="0 0 320 110" preserveAspectRatio="none" role="img"
          :aria-label="'Owned settlements by year for ' + (selectedNation?.name ?? 'selected nation')">
          <line x1="10" y1="100" x2="310" y2="100" stroke="currentColor" opacity="0.3" />
          <path :d="nationChartPath" fill="none" stroke="#7895f2" stroke-width="2.5"
            stroke-linejoin="round" />
          <line :x1="nationChartCursor" y1="7" :x2="nationChartCursor" y2="103"
            stroke="currentColor" stroke-width="1.3" stroke-dasharray="3 3" opacity="0.75" />
        </svg>
        <div class="nation-expansion-panel__axis">
          <span>Year 0</span><span>Year {{ historyMaxYear }}</span>
        </div>
        <small>Site counts come from recorded ownership changes. Land area is an estimate
          based on the map's connected, ocean-clipped influence model; no historical
          population is inferred.</small>
      </div>
    </section>
  </div>
</template>

<script lang="ts">
import { computed, defineComponent, onMounted, watch, ref, shallowRef, toRaw, onBeforeUnmount, type Ref } from 'vue';
import { useRouter, useRoute, type Router } from 'vue-router';
import { useWorldStore } from '../stores/worldStore';
import { useWorldMapStore } from '../stores/mapStore';
import L, { Map as LeafletMap, ImageOverlay, Layer, LayerGroup } from 'leaflet';
import 'leaflet/dist/leaflet.css';
import { nationColorModes, mapCategory, diplomaticStatus, type NationColorMode, type NationMapData, type Relation } from '../utils/nationMapColors';
import { practiceOptions } from '../utils/civilizationEthics';
import { territoryLabelSvg } from '../utils/territoryLabels';
import { components } from '../generated/api-schema'; // Import from the OpenAPI schema

import type { WarfareMapDto, WarMapOverlayDto, BattleMapMarkerDto, SiteConquestMapMarkerDto } from '../types/legends';
import {
  createTerritoryGrid,
  buildLandComponents,
  territoryGridToDataUrl,
  getTerritorySeeds,
  getNecromancerNationIds,
  getTerritoryNationAtTile,
  isOceanTile,
  type TerritoryGrid,
  getWarfareChangeYears,
  isBattleInYear,
  isWarInYear,
  isSiteConquestInYear,
} from '../utils/historicalAtlas';
import {
  getSiteOwnerAtYear,
  getOwnershipChangeYears,
  getTimelineMaxYear,
  stepOwnershipChange,
  type SiteWithOwnershipHistory,
} from '../utils/siteHistory';
import { isSiteTypeVisible } from '../utils/siteVisibility';
import {
  buildNationExpansionHistory,
  listHistoricalNations,
  nationExpansionAtYear,
  nationExpansionChartPath,
  type NationExpansionHistory,
  type NationOption,
  type NationSortKey,
  sortNationOptions,
} from '../utils/nationExpansion';

export type SiteType = components['schemas']['SiteType'];
type SiteMarker = components['schemas']['SiteMarkerDto'] & SiteWithOwnershipHistory;

export type MapTileItemType = 'site' | 'war' | 'battle' | 'conquest';

export interface MapTileItem {
  type: MapTileItemType;
  x: number;
  y: number;
  layerGroup: LayerGroup;
  marker: L.Layer;
  data: SiteAtCoordinate | WarMapOverlayDto | BattleMapMarkerDto | SiteConquestMapMarkerDto;
}

function formatEntityLinkWithBadge(id: number, name?: string, color?: string): string {
  const entityName = name || 'Unknown';
  const words = entityName.trim().split(/\s+/);
  const initials = words.length === 1 ? words[0].substring(0, 2).toUpperCase() : (words[0][0] + words[1][0]).toUpperCase();
  const bgColor = color && color !== '#666666' ? color : '#5c6bc0';
  const chipHtml = `<span style="background-color:${bgColor};color:#ffffff;margin-right:4px;" class="v-chip v-chip--label v-theme--dark v-chip--density-compact v-chip--size-default v-chip--variant-tonal soc" draggable="false"><span class="v-chip__underlay"></span><div class="v-chip__content" data-no-activator="">${initials}</div></span>`;
  return `${chipHtml}<a href="/entity/${id}">${entityName}</a>`;
}

function createWarPopupElement(war: WarMapOverlayDto): HTMLElement {
  const container = document.createElement('div');
  container.className = 'warfare-popup-item';

  const titleDiv = document.createElement('div');
  titleDiv.style.cssText = 'font-weight: 600; font-size: 14px; margin-bottom: 6px; display: flex; align-items: center; flex-wrap: wrap; gap: 4px;';

  if (war.link) {
    appendRichContent(titleDiv, war.link);
  } else {
    const color = war.attackerColor && war.attackerColor !== '#666666' ? war.attackerColor : '#E53935';
    titleDiv.innerHTML = `<i class="mdi mdi-sword-cross" style="color: ${color}; margin-right: 4px; font-size: 16px;"></i><a href="/war/${war.id}">${war.name}</a>`;
  }

  if (war.isActive) {
    const badge = document.createElement('span');
    badge.style.cssText = 'background: #e53935; color: white; border-radius: 4px; padding: 2px 6px; font-size: 10px; margin-left: 6px;';
    badge.textContent = 'Active';
    titleDiv.appendChild(badge);
  }
  container.appendChild(titleDiv);

  const attackerDiv = document.createElement('div');
  attackerDiv.style.cssText = 'font-size: 12px; margin-bottom: 4px; display: flex; align-items: center; flex-wrap: wrap;';
  const attackerLabel = document.createElement('strong');
  attackerLabel.textContent = 'Attacker:\u00A0';
  attackerDiv.appendChild(attackerLabel);
  if (war.attackerLink) {
    appendRichContent(attackerDiv, war.attackerLink);
  } else if (war.attackerId) {
    appendRichContent(attackerDiv, formatEntityLinkWithBadge(war.attackerId, war.attackerName, war.attackerColor));
  } else {
    attackerDiv.append(war.attackerName || 'Unknown');
  }
  container.appendChild(attackerDiv);

  const defenderDiv = document.createElement('div');
  defenderDiv.style.cssText = 'font-size: 12px; margin-bottom: 4px; display: flex; align-items: center; flex-wrap: wrap;';
  const defenderLabel = document.createElement('strong');
  defenderLabel.textContent = 'Defender:\u00A0';
  defenderDiv.appendChild(defenderLabel);
  if (war.defenderLink) {
    appendRichContent(defenderDiv, war.defenderLink);
  } else if (war.defenderId) {
    appendRichContent(defenderDiv, formatEntityLinkWithBadge(war.defenderId, war.defenderName, undefined));
  } else {
    defenderDiv.append(war.defenderName || 'Unknown');
  }
  container.appendChild(defenderDiv);

  const statsDiv = document.createElement('div');
  statsDiv.style.cssText = 'font-size: 11px; opacity: 0.8; margin-top: 4px;';
  statsDiv.innerHTML = `Years: ${war.startYear} - ${war.endYear === -1 ? 'Present' : war.endYear}<br/>Total Deaths: ${(war.deathCount ?? 0).toLocaleString()}`;
  container.appendChild(statsDiv);

  return container;
}

function createWarPopup(war: WarMapOverlayDto, router: Router): HTMLElement {
  const container = createWarPopupElement(war);
  wireInternalLinks(container, router);
  return container;
}

function createBattlePopupElement(battle: BattleMapMarkerDto): HTMLElement {
  const container = document.createElement('div');
  container.className = 'warfare-popup-item';

  const titleDiv = document.createElement('div');
  titleDiv.style.cssText = 'font-weight: 600; font-size: 14px; margin-bottom: 6px; display: flex; align-items: center; flex-wrap: wrap; gap: 4px;';

  if (battle.link) {
    appendRichContent(titleDiv, battle.link);
  } else {
    const color = battle.attackerColor && battle.attackerColor !== '#666666' ? battle.attackerColor : '#E53935';
    titleDiv.innerHTML = `<i class="mdi mdi-sword-cross" style="color: ${color}; margin-right: 4px; font-size: 16px;"></i><a href="/battle/${battle.id}">${battle.name}</a>`;
  }

  if (battle.isSiege) {
    const siegeBadge = document.createElement('span');
    siegeBadge.style.cssText = 'background: #475569; color: white; border-radius: 4px; padding: 2px 6px; font-size: 10px; margin-left: 6px;';
    siegeBadge.textContent = 'Site assault / siege';
    titleDiv.appendChild(siegeBadge);
  }

  if (battle.isActive) {
    const badge = document.createElement('span');
    badge.style.cssText = 'background: #e53935; color: white; border-radius: 4px; padding: 2px 6px; font-size: 10px; margin-left: 6px;';
    badge.textContent = 'Ongoing';
    titleDiv.appendChild(badge);
  }
  container.appendChild(titleDiv);

  if (battle.warId || battle.warName || battle.warLink) {
    const warDiv = document.createElement('div');
    warDiv.style.cssText = 'font-size: 12px; margin-bottom: 4px; display: flex; align-items: center; flex-wrap: wrap;';
    const warLabel = document.createElement('strong');
    warLabel.textContent = 'War:\u00A0';
    warDiv.appendChild(warLabel);
    if (battle.warLink) {
      appendRichContent(warDiv, battle.warLink);
    } else if (battle.warId) {
      warDiv.innerHTML += `<i class="mdi mdi-sword-cross" style="margin-right: 2px;"></i><a href="/war/${battle.warId}">${battle.warName}</a>`;
    } else {
      warDiv.append(battle.warName || '');
    }
    container.appendChild(warDiv);
  }

  const attackerDiv = document.createElement('div');
  attackerDiv.style.cssText = 'font-size: 12px; margin-bottom: 4px; display: flex; align-items: center; flex-wrap: wrap;';
  const attackerLabel = document.createElement('strong');
  attackerLabel.textContent = 'Attacker:\u00A0';
  attackerDiv.appendChild(attackerLabel);
  if (battle.attackerLink) {
    appendRichContent(attackerDiv, battle.attackerLink);
  } else if (battle.attackerId) {
    appendRichContent(attackerDiv, formatEntityLinkWithBadge(battle.attackerId, battle.attackerName, battle.attackerColor));
  } else {
    attackerDiv.append(battle.attackerName || 'Unknown');
  }
  if (battle.attackerDeathCount != null) {
    attackerDiv.append(`\u00A0(${battle.attackerDeathCount.toLocaleString()} dead)`);
  }
  container.appendChild(attackerDiv);

  const defenderDiv = document.createElement('div');
  defenderDiv.style.cssText = 'font-size: 12px; margin-bottom: 4px; display: flex; align-items: center; flex-wrap: wrap;';
  const defenderLabel = document.createElement('strong');
  defenderLabel.textContent = 'Defender:\u00A0';
  defenderDiv.appendChild(defenderLabel);
  if (battle.defenderLink) {
    appendRichContent(defenderDiv, battle.defenderLink);
  } else if (battle.defenderId) {
    appendRichContent(defenderDiv, formatEntityLinkWithBadge(battle.defenderId, battle.defenderName, undefined));
  } else {
    defenderDiv.append(battle.defenderName || 'Unknown');
  }
  if (battle.defenderDeathCount != null) {
    defenderDiv.append(`\u00A0(${battle.defenderDeathCount.toLocaleString()} dead)`);
  }
  container.appendChild(defenderDiv);

  if (battle.victorName || battle.victorId || battle.victorLink) {
    const victorDiv = document.createElement('div');
    victorDiv.style.cssText = 'font-size: 12px; margin-bottom: 4px; display: flex; align-items: center; flex-wrap: wrap;';
    const victorLabel = document.createElement('strong');
    victorLabel.textContent = 'Victor:\u00A0';
    victorDiv.appendChild(victorLabel);
    if (battle.victorLink) {
      appendRichContent(victorDiv, battle.victorLink);
    } else if (battle.victorId) {
      appendRichContent(victorDiv, formatEntityLinkWithBadge(battle.victorId, battle.victorName, undefined));
    } else {
      victorDiv.append(battle.victorName || '');
    }
    container.appendChild(victorDiv);
  }

  const statsDiv = document.createElement('div');
  statsDiv.style.cssText = 'font-size: 11px; opacity: 0.8; margin-top: 4px;';
  statsDiv.innerHTML = `Year: ${battle.startYear ?? ''}<br/>Total Deaths: ${(battle.deathCount ?? 0).toLocaleString()}`;
  container.appendChild(statsDiv);

  return container;
}

function createBattlePopup(battle: BattleMapMarkerDto, router: Router): HTMLElement {
  const container = createBattlePopupElement(battle);
  wireInternalLinks(container, router);
  return container;
}

function createSiteConquestPopupElement(event: SiteConquestMapMarkerDto): HTMLElement {
  const container = document.createElement('div');
  container.className = 'warfare-popup-item';
  const title = document.createElement('strong');
  title.textContent = `${event.outcome || 'Site action'} in year ${event.year}`;
  container.appendChild(title);
  const site = document.createElement('div');
  site.append('Site: ');
  if (event.siteLink) appendRichContent(site, event.siteLink);
  else site.append(event.siteName);
  container.appendChild(site);
  const action = document.createElement('div');
  if (event.link) appendRichContent(action, event.link);
  container.appendChild(action);
  const attacker = document.createElement('div');
  attacker.append('Attacker: ');
  if (event.attackerLink) appendRichContent(attacker, event.attackerLink);
  else attacker.append(event.attackerName || 'Unknown');
  container.appendChild(attacker);
  const defender = document.createElement('div');
  defender.append('Defender: ');
  if (event.defenderLink) appendRichContent(defender, event.defenderLink);
  else defender.append(event.defenderName || 'Unknown');
  container.appendChild(defender);
  if (event.battleId != null) {
    const battle = document.createElement('div');
    const link = document.createElement('a');
    link.href = `/battle/${event.battleId}`;
    link.textContent = 'Associated battle';
    battle.appendChild(link);
    container.appendChild(battle);
  }
  if (event.warId != null) {
    const war = document.createElement('div');
    const link = document.createElement('a');
    link.href = `/war/${event.warId}`;
    link.textContent = 'Associated war';
    war.appendChild(link);
    container.appendChild(war);
  }
  return container;
}

function createSiteConquestPopup(event: SiteConquestMapMarkerDto, router: Router): HTMLElement {
  const container = createSiteConquestPopupElement(event);
  wireInternalLinks(container, router);
  return container;
}

function renderSiteConquestMarker(
  event: SiteConquestMapMarkerDto,
  layer: LayerGroup,
  router: Router,
  toLatLng: (x: number, y: number) => L.LatLngTuple,
  registerItem: (item: MapTileItem) => void
): void {
  const coord = event.coordinates;
  if (coord?.x == null || coord.y == null) return;
  const destructive = event.outcome === 'Destruction';
  const plunder = event.outcome === 'Pillaging';
  const accent = destructive ? '#ef704f' : plunder ? '#f2be4b' : (event.attackerColor || '#d2d2d2');
  const mdi = destructive ? 'mdi-fire' : plunder ? 'mdi-currency-usd' :
    event.outcome === 'Invasion' ? 'mdi-shield-sword' : 'mdi-flag-variant';
  const icon = L.divIcon({
    className: 'atlas-outcome-marker',
    html: `<div style="border: 2px solid ${accent}; color: ${accent}; background: #1a1a1aee; border-radius: 6px; width: 24px; height: 24px; display: grid; place-items: center; box-shadow: 0 1px 5px #000c"><i class="mdi ${mdi}" style="font-size: 17px"></i></div>`,
    iconSize: [24, 24],
    iconAnchor: [12, 12],
  });
  const marker = L.marker(toLatLng(coord.x, coord.y), { icon, pane: 'markerPane' });
  marker.bindPopup(createSiteConquestPopup(event, router));
  layer.addLayer(marker);
  registerItem({
    type: 'conquest',
    x: coord.x,
    y: coord.y,
    layerGroup: layer,
    marker,
    data: event,
  });
}

function renderWarOverlay(
  war: WarMapOverlayDto,
  targetLayer: LayerGroup,
  router: Router,
  toLatLng: (x: number, y: number) => L.LatLngTuple,
  onRegisterItem?: (item: MapTileItem) => void,
  historical = false
): { points: L.LatLngTuple[]; mainMarker?: L.Marker } {
  const points: L.LatLngTuple[] = [];
  const popup = createWarPopup(war, router);
  let mainMarker: L.Marker | undefined = undefined;

  if (war.attackerCoordinates && war.defenderCoordinates) {
    const start = toLatLng(war.attackerCoordinates.x, war.attackerCoordinates.y);
    const end = toLatLng(war.defenderCoordinates.x, war.defenderCoordinates.y);
    points.push(start, end);

    const color = war.attackerColor && war.attackerColor !== '#666666' ? war.attackerColor : '#E53935';

    const polyline = L.polyline([start, end], {
      color: color,
      weight: historical ? 3 : 7,
      opacity: historical ? 0.65 : 0.9,
      dashArray: historical ? '6, 9' : (war.isActive ? undefined : '10, 10'),
      pane: 'overlayPane',
      // Historical connections are only approximations between known faction
      // settlements. Do not let them intercept site selection.
      interactive: !historical,
    });

    if (!historical) polyline.bindPopup(popup);
    targetLayer.addLayer(polyline as any);

    // Calculate correct rotation angle for UP-pointing (North = 0 deg) SVG arrowhead
    // dLat is Y (North/South), dLng is X (East/West)
    const dLat = end[0] - start[0];
    const dLng = end[1] - start[1];
    const angleDeg = Math.atan2(dLng, dLat) * (180 / Math.PI);

    const createArrowheadIcon = () => L.divIcon({
      className: 'war-arrow-head',
      html: `
        <div style="transform: rotate(${angleDeg}deg); color: ${color}; width: 38px; height: 38px; display: flex; align-items: center; justify-content: center; filter: drop-shadow(0 2px 6px rgba(0,0,0,0.85));">
          <svg viewBox="0 0 24 24" width="34" height="34" fill="currentColor" stroke="#000000" stroke-width="1.2">
            <path d="M12 2L2 22l2 1L12 18l8 5 2-1z"/>
          </svg>
        </div>
      `,
      iconSize: [38, 38],
      iconAnchor: [19, 19],
    });

    // End arrowhead marker at destination (defender capital)
    const arrowMarker = L.marker(end, {
      icon: createArrowheadIcon(),
      pane: 'markerPane',
    });
    arrowMarker.bindPopup(popup);
    targetLayer.addLayer(arrowMarker as any);
    mainMarker = arrowMarker;

    if (onRegisterItem && war.defenderCoordinates && war.defenderCoordinates.x != null && war.defenderCoordinates.y != null) {
      onRegisterItem({
        type: 'war',
        x: war.defenderCoordinates.x,
        y: war.defenderCoordinates.y,
        layerGroup: targetLayer,
        marker: arrowMarker,
        data: war,
      });
    }

    // If distance is large enough, add a midpoint arrowhead along the line for clarity
    const dist = Math.hypot(dLat, dLng);
    if (dist > 80) {
      const midPoint: L.LatLngTuple = [(start[0] + end[0]) / 2, (start[1] + end[1]) / 2];
      const midArrowMarker = L.marker(midPoint, {
        icon: createArrowheadIcon(),
        pane: 'markerPane',
      });
      midArrowMarker.bindPopup(popup);
      targetLayer.addLayer(midArrowMarker as any);
    }
  } else if (war.defenderCoordinates || war.attackerCoordinates) {
    const coord = war.defenderCoordinates ?? war.attackerCoordinates!;
    const latlng = toLatLng(coord.x, coord.y);
    points.push(latlng);
    const color = war.attackerColor && war.attackerColor !== '#666666' ? war.attackerColor : '#E53935';
    const icon = L.divIcon({
      className: 'war-single-marker',
      html: `
        <div style="background: rgba(18, 18, 18, 0.95); border: 3px solid ${color}; border-radius: 50%; width: 32px; height: 32px; display: flex; align-items: center; justify-content: center; box-shadow: 0 3px 8px rgba(0,0,0,0.85);">
          <i class="mdi mdi-sword-cross" style="font-size: 20px; color: ${color}; line-height: 1;"></i>
        </div>
      `,
      iconSize: [32, 32],
      iconAnchor: [16, 16],
    });
    const marker = L.marker(latlng, { icon, pane: 'markerPane' });
    marker.bindPopup(popup);
    targetLayer.addLayer(marker as any);
    mainMarker = marker;
  }

  return { points, mainMarker };
}

function renderBattleMarker(
  battle: BattleMapMarkerDto,
  targetLayer: LayerGroup,
  router: Router,
  toLatLng: (x: number, y: number) => L.LatLngTuple,
  onRegisterItem?: (item: MapTileItem) => void
): { latlng: L.LatLngTuple; marker: L.Marker } | null {
  if (!battle.coordinates) return null;

  const latlng = toLatLng(battle.coordinates.x, battle.coordinates.y);
  const color = battle.attackerColor && battle.attackerColor !== '#666666' ? battle.attackerColor : '#E53935';

  const icon = L.divIcon({
    className: 'battle-marker-icon',
    html: `
      <div style="background: rgba(18, 18, 18, 0.95); border: 3px solid ${color}; border-radius: 50%; width: 32px; height: 32px; display: flex; align-items: center; justify-content: center; box-shadow: 0 3px 8px rgba(0,0,0,0.85);">
        <i class="mdi ${battle.isSiege ? 'mdi-shield-sword' : 'mdi-sword-cross'}" style="font-size: 20px; color: #ffffff; line-height: 1;"></i>
      </div>
    `,
    iconSize: [32, 32],
    iconAnchor: [16, 16],
  });

  const marker = L.marker(latlng, {
    icon: icon,
    pane: 'markerPane',
  });

  const popup = createBattlePopup(battle, router);
  marker.bindPopup(popup);
  targetLayer.addLayer(marker as any);

  if (onRegisterItem && battle.coordinates && battle.coordinates.x != null && battle.coordinates.y != null) {
    onRegisterItem({
      type: 'battle',
      x: battle.coordinates.x,
      y: battle.coordinates.y,
      layerGroup: targetLayer,
      marker: marker,
      data: battle,
    });
  }

  return { latlng, marker };
}

interface SiteAtCoordinate {
  marker: SiteMarker;
  x: number;
  y: number;
}

interface MarkerConfig {
  shape: 'circle' | 'triangle' | 'square' | 'pentagon' | 'hexagon' | 'star';
  size?: number;
  color?: string;
}

const siteTypeMarkers: Record<SiteType, MarkerConfig> = {
  Unknown: { shape: 'circle' },

  // Dwarves
  Hillocks: { shape: 'square', size: 2 },
  Fortress: { shape: 'pentagon' },
  MountainHalls: { shape: 'hexagon', size: 4 },

  // Elves
  ForestRetreat: { shape: 'pentagon' },

  // Human
  Hamlet: { shape: 'square', size: 2 },
  Town: { shape: 'pentagon' },
  Castle: { shape: 'hexagon', size: 4 },

  // Goblins
  DarkPits: { shape: 'pentagon' },
  DarkFortress: { shape: 'hexagon' },

  // Main Civilizations
  Monastery: { shape: 'triangle' },
  Fort: { shape: 'triangle' },
  Tomb: { shape: 'triangle' },

  // Mysterious
  MysteriousLair: { shape: 'square', size: 2, color: '#AAAAFF' },
  MysteriousDungeon: { shape: 'pentagon', color: '#AAAAFF' },
  MysteriousPalace: { shape: 'hexagon', size: 4, color: '#AAAAFF' },

  // Nature (Kobolds often start there)
  Cave: { shape: 'circle' },

  // Monsters
  Lair: { shape: 'circle', size: 2 },

  // Demons
  Vault: { shape: 'star' },

  // Minotaur
  Labyrinth: { shape: 'star' },

  // Titan and Colossus
  Shrine: { shape: 'star' },

  // Necromancer
  Tower: { shape: 'star', size: 4 },

  // Others
  Camp: { shape: 'circle' },
  ImportantLocation: { shape: 'star' },
};

function createMarker(siteType: SiteType, siteColor: string | null | undefined, latlng: L.LatLngExpression, renderer: L.Renderer): L.Path {
  const config = siteTypeMarkers[siteType];
  const color = siteColor ?? config?.color ?? "#666"
  const size = config?.size ?? 3;
  const options = { pane: 'overlayPane', color: color, renderer, interactive: false };
  switch (config?.shape) {
    case 'circle':
      return L.circle(latlng, { ...options, radius: size });
    case 'triangle':
      return createPolygon(latlng, 3, size, color, renderer);
    case 'square':
      return createPolygon(latlng, 4, size, color, renderer);
    case 'pentagon':
      return createPolygon(latlng, 5, size, color, renderer);
    case 'hexagon':
      return createPolygon(latlng, 6, size, color, renderer);
    case 'star':
      return createStar(latlng, 5, size, size / 2, color, renderer);
    default:
      return L.circle(latlng, { ...options, radius: size / 2 });
  }
}

function createPolygon(center: L.LatLngExpression, sides: number, size: number, color: string, renderer: L.Renderer): L.Polygon {
  const vertices: L.LatLngExpression[] = [];
  for (let i = 0; i < sides; i++) {
    const angle = (i / sides) * 2 * Math.PI + Math.PI / 2; // Add 90 degrees (π/2 radians)
    const vertex: L.LatLngExpression = [
      (center as number[])[0] + size * Math.sin(angle),
      (center as number[])[1] + size * Math.cos(angle)
    ]
    vertices.push(vertex);
  }
  return L.polygon(vertices, { pane: 'overlayPane', color, renderer, interactive: false });
}

function createStar(center: L.LatLngExpression, points: number, outer: number, inner: number, color: string, renderer: L.Renderer): L.Polygon {
  const vertices: L.LatLngExpression[] = [];
  for (let i = 0; i < points * 2; i++) {
    const angle = (i / (points * 2)) * 2 * Math.PI + Math.PI / 2; // Add 90 degrees (π/2 radians)
    const radius = i % 2 === 0 ? outer : inner;
    const vertex: L.LatLngExpression = [
      (center as number[])[0] + radius * Math.sin(angle),
      (center as number[])[1] + radius * Math.cos(angle)
    ]
    vertices.push(vertex);
  }
  return L.polygon(vertices, { pane: 'overlayPane', color, renderer, interactive: false });
}

function coordinateKey(x: number, y: number): string {
  return `${x},${y}`;
}

function appendRichContent(container: HTMLElement, html: string | null | undefined): void {
  if (!html) return;

  const parsedDocument = new DOMParser().parseFromString(html, 'text/html');
  for (const child of [...parsedDocument.body.childNodes]) {
    container.appendChild(document.importNode(child, true));
  }
}

function wireInternalLinks(container: HTMLElement, router: Router): void {
  for (const link of container.querySelectorAll<HTMLAnchorElement>('a[href]')) {
    const href = link.getAttribute('href');
    if (!href?.startsWith('/')) continue;

    link.addEventListener('click', event => {
      event.preventDefault();
      void router.push(href);
    });
  }
}



interface NominalTerritoryInfo {
  ownerId: number | null;
  ownerLink?: string;
  colorMeaning?: string;
  ocean: boolean;
  evidence?: { settlement: string; strength: number; runner: string | null; runnerStrength: number; anchored: boolean };
}

function territorySummary(territory: NominalTerritoryInfo, year: number): HTMLElement {
  const header = document.createElement('div');
  header.className = 'nominal-territory-info';
  const title = document.createElement('strong');
  title.textContent = `Nominal controller (estimated, year ${year})`;
  header.appendChild(title);
  if (territory.ownerId == null) {
    header.append(territory.ocean ? 'Water (no estimated territory)' : 'No estimated controller');
    return header;
  }
  appendRichContent(header, territory.ownerLink ?? `Faction #${territory.ownerId}`);
  if (territory.colorMeaning) {
    const category = document.createElement('div');
    category.textContent = territory.colorMeaning;
    header.appendChild(category);
  }
  const e = territory.evidence;
  if (e) {
    const line = (label: string, link?: string) => {
      const row = document.createElement('div');
      row.append(label);
      if (link) appendRichContent(row, link);
      header.appendChild(row);
      return row;
    };
    if (e.anchored) line('Recorded settlement ownership takes precedence here.');
    line(`Combined influence: ${e.strength.toFixed(2)}`);
    line('Strongest settlement: ', e.settlement);
    if (e.runner) line('Runner-up: ', e.runner).append(` (${e.runnerStrength.toFixed(2)})`);
    else line('No competing claim');
  }
  return header;
}

function withNominalController(
  content: HTMLElement, territory: NominalTerritoryInfo | null, router: Router, year: number
): HTMLElement {
  if (!territory) return content;

  const header = territorySummary(territory, year);
  wireInternalLinks(header, router);
  content.prepend(header);
  return content;
}

function createUnifiedPickerPopup(
  items: MapTileItem[], router: Router, selectedYear: number, presentYear: number,
  territory: NominalTerritoryInfo | null = null
): HTMLElement {
  if (items.length === 1) {
    const single = items[0];
    if (single.type === 'battle') {
      return withNominalController(createBattlePopup(single.data as BattleMapMarkerDto, router),
        territory, router, selectedYear);
    }
    if (single.type === 'war') {
      return withNominalController(createWarPopup(single.data as WarMapOverlayDto, router),
        territory, router, selectedYear);
    }
    if (single.type === 'conquest') {
      return withNominalController(createSiteConquestPopup(single.data as SiteConquestMapMarkerDto, router),
        territory, router, selectedYear);
    }
  }

  const container = document.createElement('div');
  container.className = 'site-picker';

  if (items.length > 1) {
    container.classList.add('site-picker--multiple');
    const heading = document.createElement('strong');
    heading.className = 'site-picker__heading';
    heading.textContent = `${items.length} items at this location`;
    container.appendChild(heading);
  }

  for (const item of items) {
    const itemEl = document.createElement('div');
    itemEl.className = 'site-picker__item';

    if (item.type === 'site') {
      const siteData = item.data as SiteAtCoordinate;
      const marker = siteData.marker;
      if (marker.name) appendRichContent(itemEl, marker.name);
      else itemEl.append('Unknown site');
      itemEl.append(document.createElement('br'));
      itemEl.append(marker.typeAsString ?? 'Unknown');
      itemEl.append(document.createElement('br'));
      itemEl.append(document.createTextNode('Population (imported snapshot): '));
      const population = marker.populationCount;
      itemEl.append(population != null && Number.isFinite(population) && population >= 0
        ? Math.round(population).toLocaleString('en-US')
        : 'Unavailable (no site-population data)');
      itemEl.append(document.createElement('br'), document.createElement('br'));
      const owner = getSiteOwnerAtYear(marker, selectedYear, presentYear);
      itemEl.append(document.createTextNode(`Owner in year ${selectedYear}: `));
      appendRichContent(itemEl, owner.owner);
      if (owner.actualOwner && owner.currentOwnerId !== owner.ownerId) {
        itemEl.append(document.createElement('br'), 'Actual holder: ');
        appendRichContent(itemEl, owner.actualOwner);
      }
      if (owner.startCause) {
        itemEl.append(document.createElement('br'), `Change: ${owner.startCause}`);
      }
      if (marker.originOwnerId != null && marker.originOwnerId !== owner.ownerId) {
        itemEl.append(document.createElement('br'), 'Origin: ');
        appendRichContent(itemEl, marker.originOwner ?? marker.originOwnerText);
      }
    } else if (item.type === 'battle') {
      const battle = item.data as BattleMapMarkerDto;
      itemEl.appendChild(createBattlePopupElement(battle));
    } else if (item.type === 'war') {
      const war = item.data as WarMapOverlayDto;
      itemEl.appendChild(createWarPopupElement(war));
    } else if (item.type === 'conquest') {
      itemEl.appendChild(createSiteConquestPopupElement(item.data as SiteConquestMapMarkerDto));
    }

    wireInternalLinks(itemEl, router);
    container.appendChild(itemEl);
  }

  return withNominalController(container, territory, router, selectedYear);
}

function addCustomControl(
  map: L.Map,
  ownerLayers: Record<string, L.LayerGroup>,
  warfareLayerRef?: Ref<L.LayerGroup | null>,
  onToggleAll?: () => void
) {
  const customControl = L.Control.extend({
    options: {
      position: 'topright', // Position of the control on the map
    },
    onAdd: function () {
      const container = L.DomUtil.create('div', 'leaflet-bar leaflet-control leaflet-control-custom');

      // Activate All button
      const activateButton = L.DomUtil.create('a', '', container);
      activateButton.innerHTML = 'All';
      activateButton.style.width = '40px';
      activateButton.style.cursor = 'pointer';
      activateButton.style.padding = '0px';
      activateButton.style.background = '#333';
      activateButton.style.color = '#fff';
      activateButton.style.border = '2px solid #ccc';

      // Deactivate All button
      const deactivateButton = L.DomUtil.create('a', '', container);
      deactivateButton.innerHTML = 'None';
      deactivateButton.style.width = '40px';
      deactivateButton.style.cursor = 'pointer';
      deactivateButton.style.padding = '0px';
      deactivateButton.style.background = '#333';
      deactivateButton.style.color = '#fff';
      deactivateButton.style.border = '2px solid #ccc';
      deactivateButton.style.marginTop = '5px';
      deactivateButton.style.marginRight = '0px';

      // Activate all layers
      L.DomEvent.on(activateButton, 'click', () => {
        for (const owner in ownerLayers) {
          map.addLayer(ownerLayers[owner]); // Add each owner's layer to the map
        }
        if (warfareLayerRef?.value) {
          map.addLayer(warfareLayerRef.value as any);
        }
        onToggleAll?.();
      });

      // Deactivate all layers
      L.DomEvent.on(deactivateButton, 'click', () => {
        for (const owner in ownerLayers) {
          map.removeLayer(ownerLayers[owner]); // Remove each owner's layer from the map
        }
        if (warfareLayerRef?.value) {
          map.removeLayer(warfareLayerRef.value as any);
        }
        onToggleAll?.();
      });

      return container;
    },
  });

  // Add the custom control to the map
  map.addControl(new customControl());
}

// Displays every site owner with no cutoff, but renders only the visible
// checkbox rows. This also avoids Leaflet's standard Layers control repeatedly
// rebuilding a huge list on each layeradd/layerremove event.
function createOwnerLayerControl(
  map: L.Map,
  ownerLayers: Record<string, L.LayerGroup>,
  warfareLayer: L.LayerGroup | null,
  onVisibilityChanged: () => void,
  onWarfareEnabled: () => void,
  expanded: Ref<boolean>
): L.Control {
  const owners = Object.entries(ownerLayers).sort(([a], [b]) => a.localeCompare(b));
  const layerIds = new Set(owners.map(([, layer]) => L.stamp(layer)));
  const rowHeight = 29;
  const viewportHeight = 240;
  const overscan = 3;
  let detachEvents: (() => void) | null = null;

  const ControlClass = L.Control.extend({
    options: { position: 'topright' },
    onAdd() {
      const container = L.DomUtil.create('div', 'leaflet-control owner-layer-control');
      L.DomEvent.disableClickPropagation(container);
      L.DomEvent.disableScrollPropagation(container);

      const header = document.createElement('button');
      header.type = 'button';
      header.className = 'map-panel-toggle';
      header.setAttribute('aria-controls', 'site-owner-panel-content');
      const headerTitle = document.createElement('strong');
      headerTitle.textContent = 'Site owners';
      const chevron = document.createElement('span');
      chevron.setAttribute('aria-hidden', 'true');
      header.append(headerTitle, chevron);
      container.appendChild(header);

      const body = document.createElement('div');
      body.id = 'site-owner-panel-content';
      body.className = 'owner-layer-control__body';
      const updateExpanded = () => {
        header.setAttribute('aria-expanded', String(expanded.value));
        chevron.textContent = expanded.value ? '▾' : '▸';
        body.hidden = !expanded.value;
        container.classList.toggle('owner-layer-control--collapsed', !expanded.value);
      };
      header.addEventListener('click', () => {
        expanded.value = !expanded.value;
        updateExpanded();
      });
      updateExpanded();
      container.appendChild(body);

      const search = document.createElement('input');
      search.className = 'owner-layer-control__search';
      search.type = 'search';
      search.placeholder = `Search ${owners.length.toLocaleString()} owners`;
      search.setAttribute('aria-label', 'Search site owners');
      body.appendChild(search);

      const count = document.createElement('div');
      count.className = 'owner-layer-control__count';
      body.appendChild(count);

      const viewport = document.createElement('div');
      viewport.className = 'owner-layer-control__viewport';
      viewport.style.height = `${viewportHeight}px`;
      const contents = document.createElement('div');
      contents.className = 'owner-layer-control__contents';
      viewport.appendChild(contents);
      body.appendChild(viewport);

      const warLabel = document.createElement('label');
      warLabel.className = 'owner-layer-control__war';
      const warCheckbox = document.createElement('input');
      warCheckbox.type = 'checkbox';
      warCheckbox.checked = warfareLayer != null && map.hasLayer(warfareLayer);
      warLabel.append(warCheckbox, document.createTextNode(' Present-day wars & battles'));
      if (warfareLayer != null) {
        const warLayer = warfareLayer;
        body.appendChild(warLabel);
        warCheckbox.addEventListener('change', () => {
          if (warCheckbox.checked) {
            map.addLayer(warLayer);
            onWarfareEnabled();
          } else {
            map.removeLayer(warLayer);
          }
          onVisibilityChanged();
        });
      }

      let filtered = owners;
      let scheduled = false;
      let frameId = 0;
      const render = () => {
        count.textContent = `Showing ${filtered.length.toLocaleString()} of ${owners.length.toLocaleString()}`;
        contents.style.height = `${filtered.length * rowHeight}px`;
        const first = Math.max(0, Math.floor(viewport.scrollTop / rowHeight) - overscan);
        const last = Math.min(filtered.length, Math.ceil((viewport.scrollTop + viewportHeight) / rowHeight) + overscan);
        const fragment = document.createDocumentFragment();
        for (let i = first; i < last; i++) {
          const [name, layer] = filtered[i];
          const row = document.createElement('label');
          row.className = 'owner-layer-control__row';
          row.style.top = `${i * rowHeight}px`;
          const checkbox = document.createElement('input');
          checkbox.type = 'checkbox';
          checkbox.checked = map.hasLayer(layer);
          checkbox.addEventListener('change', () => {
            if (checkbox.checked) map.addLayer(layer);
            else map.removeLayer(layer);
            onVisibilityChanged();
          });
          const label = document.createElement('span');
          label.textContent = name;
          label.title = name;
          row.append(checkbox, label);
          fragment.appendChild(row);
        }
        contents.replaceChildren(fragment);
        if (warfareLayer) warCheckbox.checked = map.hasLayer(warfareLayer);
      };
      const scheduleRender = () => {
        if (scheduled) return;
        scheduled = true;
        frameId = requestAnimationFrame(() => {
          scheduled = false;
          render();
        });
      };
      const onMapLayerChange = (event: L.LeafletEvent) => {
        const layer = (event as L.LayerEvent).layer;
        if (layer && (layerIds.has(L.stamp(layer)) || layer === warfareLayer)) {
          scheduleRender();
        }
      };
      search.addEventListener('input', () => {
        const term = search.value.trim().toLocaleLowerCase();
        filtered = term
          ? owners.filter(([name]) => name.toLocaleLowerCase().includes(term))
          : owners;
        viewport.scrollTop = 0;
        render();
      });
      viewport.addEventListener('scroll', scheduleRender, { passive: true });
      map.on('layeradd layerremove', onMapLayerChange);
      detachEvents = () => {
        map.off('layeradd layerremove', onMapLayerChange);
        cancelAnimationFrame(frameId);
      };
      render();
      return container;
    },
    onRemove() {
      detachEvents?.();
      detachEvents = null;
    },
  });

  const control = new ControlClass();
  map.addControl(control);
  return control;
}

export default defineComponent({
  setup() {
    const worldStore = useWorldStore();
    const mapStore = useWorldMapStore();
    const router = useRouter();
    const route = useRoute();
    // Leaflet mutates deeply nested objects internally; Vue proxies are expensive
    // and can break Leaflet's identity-sensitive layer and map bookkeeping.
    const leafletMap = shallowRef<LeafletMap>();
    const currentOverlay = shallowRef<ImageOverlay | null>(null);
    const siteCountLayer = shallowRef<LayerGroup | null>(null);
    let territoryNames: L.SVGOverlay | null = null;
    const territoryOverlay = shallowRef<ImageOverlay | null>(null);
    const historicalWarfareLayer = shallowRef<LayerGroup | null>(null);
    const highlightLayer = shallowRef<LayerGroup | null>(null);
    const siteMarkersMap = new Map<number, { marker: L.Layer; popup: HTMLElement }>();
    const siteColorMode = ref<'current' | 'origin'>('current');
    const siteColorsExpanded = ref(true);
    const ownerPanelExpanded = ref(true);
    const showMonasteries = ref(true);
    const showCamps = ref(true);
    const showCaves = ref(true);
    const showNecromancers = ref(true);
    const filterMinorPowers = ref(false);
    const showEstimatedTerritories = ref(true);
    const showBorderLines = ref(true);
    const showHistoricalBattles = ref(true);
    const showHistoricalCampaigns = ref(true);
    const showHistoricalSiteOutcomes = ref(true);
    const historicalStatus = ref('');
    const mapError = ref('');
    const mapProgress = ref('');
    const historyReady = ref(false);
    const historyMaxYear = ref(0);
    const selectedYear = ref(0);
    const historyPlaying = ref(false);
    const historyBusy = ref(false);
    const nationExpansionExpanded = ref(true);
    const nationOptions = ref<NationOption[]>([]);
    const nationSortKey = ref<NationSortKey | 'extent-desc'>('sites-desc');
    const maximumExtents = shallowRef<Map<number, { tiles: number; year: number }> | null>(null);
    const extentBusy = ref(false);
    const extentAvailable = ref(false);
    const extentStatus = ref('');
    let extentGeneration = 0;
    const sortedNationOptions = computed(() => {
      const key = nationSortKey.value;
      if (key !== 'extent-desc') return sortNationOptions(nationOptions.value, key);
      if (!maximumExtents.value) return sortNationOptions(nationOptions.value, 'sites-desc');
      const peaks = maximumExtents.value;
      return [...nationOptions.value].sort((a, b) =>
        (peaks.get(b.id)?.tiles ?? 0) - (peaks.get(a.id)?.tiles ?? 0) ||
        a.name.localeCompare(b.name) || a.id - b.id);
    });
    const selectedNationId = ref(-1);
    const selectedMaximumExtent = computed(() => maximumExtents.value?.get(selectedNationId.value));
    const nationHistory = shallowRef<NationExpansionHistory | null>(null);
    const territoryLandTiles = shallowRef(new Map<number, number>());
    const selectedNation = computed(() =>
      nationOptions.value.find(nation => nation.id === selectedNationId.value));
    const nationSnapshot = computed(() =>
      nationHistory.value ? nationExpansionAtYear(nationHistory.value, selectedYear.value) : null);
    const selectedNationArea = computed(() =>
      territoryLandTiles.value.get(selectedNationId.value) ?? null);
    const nationChartPath = computed(() =>
      nationHistory.value ? nationExpansionChartPath(nationHistory.value, historyMaxYear.value) : '');
    const nationChartCursor = computed(() =>
      10 + 300 * selectedYear.value / Math.max(1, historyMaxYear.value));

    watch(selectedNationId, id => {
      if (id < 0 || !worldStore.world) {
        nationHistory.value = null;
        return;
      }
      nationHistory.value = buildNationExpansionHistory(
        toRaw(worldStore.world.siteMarkers ?? []) as SiteMarker[], id, historyMaxYear.value);
    });

    let ownershipChangeYears: number[] = [];
    let historyTimer: ReturnType<typeof setInterval> | null = null;
    let historyUpdateGeneration = 0;
    const siteLayers: Array<{ marker: L.Path; site: SiteMarker; item: MapTileItem }> = [];
    const siteRenderer = L.canvas({ padding: 0.3 });
    let renderGeneration = 0;
    let isRenderingSites = false;
    let disposed = false;
    let warfareLoaded = false;
    let warfareLoading = false;
    let historicalWarfareData: WarfareMapDto | null = null;
    let historicalDataLoading = false;
    let renderedCategories: Map<number, { label: string; color: string }> | null = null;
    let territorySnapshotKey = '';
    const territoryTip = L.tooltip({ direction: 'top', offset: [0, -8], interactive: false });
    let hoverKey = '';
    const clearTerritoryTip = () => { territoryTip.remove(); hoverKey = ''; };
    let activeTerritoryGrid: TerritoryGrid | null = null;
    let activeTerritoryOwners = new Map<number, string>();
    let necromancerNationIds = new Set<number>();
    let terrainTiles: Uint8Array | undefined;
    let oceanMask: Uint8Array | null = null;
    let landComponents: Int32Array | null = null;
    let territoryChangeYears: number[] = [];
    let ownerVisibilityVersion = 0;

    const yieldToBrowser = () => new Promise<void>(resolve => setTimeout(resolve, 0));

    const nationColorMode = ref<NationColorMode>('Nation');
    const practice = ref('SLAVERY');
    const nationData = shallowRef<NationMapData | null>(null);
    const nationDataMessage = ref('');
    const loadNationData = async () => {
      if (nationData.value || nationDataMessage.value === 'Loading nation records…') return;
      const generation = renderGeneration;
      nationDataMessage.value = 'Loading nation records…';
      try {
        const response = await fetch('http://localhost:15421/api/WorldMap/nation-colors');
        if (!response.ok) throw Error(String(response.status));
        const records: NationMapData = await response.json();
        if (!disposed && generation === renderGeneration) {
          nationData.value = records;
          nationDataMessage.value = '';
        }
      } catch {
        if (!disposed && generation === renderGeneration)
          nationDataMessage.value = 'Nation records unavailable. Select the mode again to retry.';
      }
    };
    const chooseNationMode = (mode: NationColorMode) => {
      nationColorMode.value = mode;
      if (mode !== 'Nation') void loadNationData();
    };
    const colorCategories = computed(() => {
      const categories = new Map<number, { label: string; color: string }>();
      const data = nationData.value;
      if (nationColorMode.value === 'Nation' || !data) return categories;
      const nations = new Map(data.nations.map(n => [n.id, n]));
      const pairs = new Map<number, Relation[]>();
      if (nationColorMode.value === 'Diplomacy') {
        const focus = selectedNationId.value;
        for (const r of data.relations) {
          if (r.a !== focus && r.b !== focus) continue;
          const peer = r.a === focus ? r.b : r.a;
          if (!pairs.has(peer)) pairs.set(peer, []);
          pairs.get(peer)!.push(r);
        }
      }
      for (const option of nationOptions.value) {
        let status = '';
        if (nationColorMode.value === 'Diplomacy')
          status = option.id === selectedNationId.value ? 'Selected nation' :
            diplomaticStatus(pairs.get(option.id) ?? [], selectedYear.value);
        categories.set(option.id, mapCategory(nationColorMode.value, nations.get(option.id),
          necromancerNationIds.has(option.id), practice.value, status, option.id));
      }
      return categories;
    });
    const colorLegend = computed(() => [...new Map([...colorCategories.value.values()]
      .map(item => [item.label, item])).values()].sort((a, b) => a.label.localeCompare(b.label)));
    const thematicColor = (id: number | null, fallback: string) =>
      nationColorMode.value === 'Nation' || !nationData.value || id == null
        ? fallback : colorCategories.value.get(id)?.color ?? '#808080';

    const siteTypeIsVisible = (site: SiteMarker): boolean =>
      isSiteTypeVisible(site.type, {
        showMonasteries: showMonasteries.value,
        showCamps: showCamps.value,
        showCaves: showCaves.value,
      });

    const siteOwnerIsVisible = (
      site: SiteMarker, owner: ReturnType<typeof getSiteOwnerAtYear>
    ): boolean =>
      siteTypeIsVisible(site) &&
      (showNecromancers.value || owner.ownerId == null || !necromancerNationIds.has(owner.ownerId));

    const colorForSite = (site: SiteMarker, ownerColor = site.color): string => {
      if (siteColorMode.value === 'origin') {
        return site.originColor || '#666';
      }
      return siteTypeMarkers[site.type ?? 'Unknown']?.color ?? ownerColor ?? '#666';
    };

    const stopHistoryPlayback = () => {
      if (historyTimer !== null) {
        clearInterval(historyTimer);
        historyTimer = null;
      }
      historyPlaying.value = false;
    };

    const stepHistoryYear = (direction: -1 | 1) => {
      stopHistoryPlayback();
      selectedYear.value = Math.max(0, Math.min(historyMaxYear.value, selectedYear.value + direction));
    };

    const jumpToHistoryChange = (direction: -1 | 1) => {
      stopHistoryPlayback();
      selectedYear.value = stepOwnershipChange(selectedYear.value, direction, ownershipChangeYears);
    };

    const goToPresent = () => {
      stopHistoryPlayback();
      selectedYear.value = historyMaxYear.value;
    };

    const jumpToNationPeak = () => {
      if (!nationHistory.value?.peakSites) return;
      stopHistoryPlayback();
      selectedYear.value = nationHistory.value.peakYear;
    };

    const jumpToNationChange = (direction: -1 | 1) => {
      const points = nationHistory.value?.points ?? [];
      const changes = points.filter(point => point.gained > 0 || point.lost > 0);
      const next = direction === 1
        ? changes.find(point => point.year > selectedYear.value)
        : [...changes].reverse().find(point => point.year < selectedYear.value);
      if (!next) return;
      stopHistoryPlayback();
      selectedYear.value = next.year;
    };

    const onHistorySliderInput = (event: Event) => {
      stopHistoryPlayback();
      selectedYear.value = Math.max(0, Math.min(historyMaxYear.value,
        Number((event.target as HTMLInputElement).value)));
    };

    const toggleHistoryPlayback = () => {
      if (historyPlaying.value) {
        stopHistoryPlayback();
        return;
      }
      if (selectedYear.value >= historyMaxYear.value) selectedYear.value = 0;
      historyPlaying.value = true;
      historyTimer = setInterval(() => {
        if (disposed || !historyReady.value) {
          stopHistoryPlayback();
          return;
        }
        if (historyBusy.value) return;
        const next = stepOwnershipChange(selectedYear.value, 1, ownershipChangeYears);
        if (next <= selectedYear.value) {
          stopHistoryPlayback();
        } else {
          selectedYear.value = next;
        }
      }, 650);
    };

    const atlasEventsEnabled = () =>
      showHistoricalBattles.value || showHistoricalCampaigns.value || showHistoricalSiteOutcomes.value;

    const territoryBoundaryYear = (year: number): number => {
      let low = 0;
      let high = territoryChangeYears.length;
      while (low < high) {
        const mid = Math.floor((low + high) / 2);
        if (territoryChangeYears[mid] <= year) low = mid + 1;
        else high = mid;
      }
      return territoryChangeYears[Math.max(0, low - 1)] ?? 0;
    };

    const cancelMaximumExtent = () => {
      extentGeneration++;
      extentBusy.value = false;
      extentStatus.value = 'Maximum extent calculation cancelled.';
    };

    const calculateMaximumExtent = async () => {
      if (extentBusy.value || !historyReady.value || !oceanMask || disposed) return;
      const width = worldStore.world?.width ?? 0;
      const height = worldStore.world?.height ?? 0;
      if (!width || !height) return;
      const mask = oceanMask;
      const generation = ++extentGeneration;
      const cancelled = () => disposed || generation !== extentGeneration;
      const sites = toRaw(worldStore.world?.siteMarkers ?? []) as SiteMarker[];
      const years = [...new Set([0, ...territoryChangeYears, historyMaxYear.value])].sort((a, b) => a - b);
      const present = historyMaxYear.value;
      const peaks = new Map<number, { tiles: number; year: number }>();
      extentBusy.value = true;
      try {
        for (let index = 0; index < years.length; index++) {
          if (cancelled()) return;
          const year = years[index];
          extentStatus.value = `Calculating maximum extent: ${index + 1}/${years.length} snapshots (year ${year})`;
          await yieldToBrowser();
          if (cancelled()) return;
          // Rankings are independent of temporary map visibility filters.
          const seeds = getTerritorySeeds(sites, year, present);
          const grid = await createTerritoryGrid(width, height, seeds, yieldToBrowser, cancelled,
            mask, landComponents ?? undefined, terrainTiles);
          if (cancelled()) return;
          if (!grid) throw new Error('Unable to build a historical territory snapshot.');
          const counts = new Map<number, number>();
          for (let y = 0; y < height; y++) {
            for (let x = 0; x < width; x++) {
              const id = getTerritoryNationAtTile(grid, width, height, x, y, mask);
              if (id != null) counts.set(id, (counts.get(id) ?? 0) + 1);
            }
            if (y % 32 === 31) {
              await yieldToBrowser();
              if (cancelled()) return;
            }
          }
          for (const [id, tiles] of counts) {
            if (tiles > (peaks.get(id)?.tiles ?? 0)) peaks.set(id, { tiles, year });
          }
        }
        if (cancelled()) return;
        maximumExtents.value = peaks;
        extentStatus.value = 'Maximum extent across all nations, including hidden map layers. Earliest year wins ties.';
      } catch (error) {
        if (!cancelled()) extentStatus.value = 'Maximum extent calculation failed: ' +
          (error instanceof Error ? error.message : String(error));
      } finally {
        if (!cancelled()) extentBusy.value = false;
      }
    };

    watch(nationSortKey, key => {
      if (key === 'extent-desc' && !maximumExtents.value) void calculateMaximumExtent();
    });

    const jumpToMaximumExtent = () => {
      const peak = selectedMaximumExtent.value;
      if (!peak) return;
      stopHistoryPlayback();
      showEstimatedTerritories.value = true;
      selectedYear.value = peak.year;
    };

    const refreshTerritories = async (generation: number) => {
      const map = leafletMap.value;
      if (!map || disposed) return;
      if (!showEstimatedTerritories.value) {
        territoryNames?.remove();
        if (territoryOverlay.value) map.removeLayer(territoryOverlay.value);
        clearTerritoryTip();
        activeTerritoryGrid = null;
        activeTerritoryOwners.clear();
        territoryLandTiles.value = new Map();
        territorySnapshotKey = '';
        return;
      }

      const width = worldStore.world?.width ?? 0;
      const height = worldStore.world?.height ?? 0;
      if (!width || !height || !oceanMask) {
        territoryNames?.remove();
        if (territoryOverlay.value) map.removeLayer(territoryOverlay.value);
        clearTerritoryTip();
        activeTerritoryGrid = null;
        activeTerritoryOwners.clear();
        territoryLandTiles.value = new Map();
        return;
      }
      const year = selectedYear.value;
      const key = [
        territoryBoundaryYear(year), ownerVisibilityVersion,
        showMonasteries.value, showCamps.value, showCaves.value,
        showNecromancers.value, filterMinorPowers.value, showBorderLines.value
      ].join(':');
      const paint = (grid: TerritoryGrid) => {
        const colors = new Map([...grid.colors].map(([id, original]) => [id, thematicColor(id, original)]));
        return territoryGridToDataUrl({ ...grid, colors }, oceanMask ?? undefined, width, height, showBorderLines.value);
      };
      if (key === territorySnapshotKey && territoryOverlay.value && activeTerritoryGrid) {
        if (renderedCategories !== colorCategories.value) {
          territoryOverlay.value.setUrl(paint(activeTerritoryGrid));
          renderedCategories = colorCategories.value;
          clearTerritoryTip();
        }
        if (!map.hasLayer(territoryOverlay.value)) territoryOverlay.value.addTo(map);
        if (territoryNames && !map.hasLayer(territoryNames)) territoryNames.addTo(map);
        return;
      }

      const sites = toRaw(worldStore.world?.siteMarkers ?? []) as SiteMarker[];
      const seeds = getTerritorySeeds(
        sites, year, historyMaxYear.value,
        site => {
          const owner = getSiteOwnerAtYear(site, year, historyMaxYear.value);
          const layer = ownerLayers[owner.ownerText];
          return siteOwnerIsVisible(site as SiteMarker, owner) && !!layer && map.hasLayer(layer);
        },
        {
          filterMinorPowers: filterMinorPowers.value,
          excludedNationIds: showNecromancers.value ? undefined : necromancerNationIds,
        }
      );
      const includedNationIds = new Set(seeds.map(seed => seed.nationId));
      const ownerNames = new Map<number, string>();
      const ownerLinks = new Map<number, string>();
      for (const site of sites) {
        const owner = getSiteOwnerAtYear(site, year, historyMaxYear.value);
        if (owner.ownerId != null && includedNationIds.has(owner.ownerId) &&
            !ownerLinks.has(owner.ownerId)) {
          ownerLinks.set(owner.ownerId, owner.owner);
          ownerNames.set(owner.ownerId, owner.ownerText);
        }
        if (ownerLinks.size === includedNationIds.size) break;
      }
      const grid = await createTerritoryGrid(
        width, height, seeds, yieldToBrowser,
        () => disposed || generation !== historyUpdateGeneration || !showEstimatedTerritories.value,
        oceanMask, landComponents ?? undefined, terrainTiles
      );
      if (!grid || disposed || generation !== historyUpdateGeneration) return;

      const image = paint(grid);
      // Count world tiles rather than downsampled raster cells, so the
      // selected year's area never includes ocean or unanchored claims.
      const landTiles = new Map<number, number>();
      for (let y = 0; y < height; y++) {
        for (let x = 0; x < width; x++) {
          const id = getTerritoryNationAtTile(grid, width, height, x, y, oceanMask);
          if (id != null) landTiles.set(id, (landTiles.get(id) ?? 0) + 1);
        }
        if (y % 32 === 31) {
          await yieldToBrowser();
          if (disposed || generation !== historyUpdateGeneration) return;
        }
      }
      territoryLandTiles.value = landTiles;
      clearTerritoryTip();
      activeTerritoryGrid = grid;
      activeTerritoryOwners = ownerLinks;
      if (!territoryOverlay.value) {
        const bounds: L.LatLngBoundsExpression = [[0, 0], [height * 8, width * 8]];
        territoryOverlay.value = L.imageOverlay(image, bounds, {
          pane: 'territoryPane', interactive: false, opacity: 0.90
        });
      } else {
        territoryOverlay.value.setUrl(image);
      }
      if (!map.hasLayer(territoryOverlay.value)) territoryOverlay.value.addTo(map);
      const element = territoryOverlay.value.getElement();
      if (element) {
        element.style.imageRendering = 'pixelated';
        element.style.pointerEvents = 'none';
      }
      const labels = territoryLabelSvg(grid, width, height, oceanMask, ownerNames);
      territoryNames?.remove();
      territoryNames = L.svgOverlay(labels, territoryOverlay.value.getBounds(), {
        pane: 'territoryPane', interactive: false,
      }).addTo(map);
      renderedCategories = colorCategories.value;
      territorySnapshotKey = key;
    };

    const refreshHistoricalWarfare = async (generation: number) => {
      const layer = historicalWarfareLayer.value;
      if (!layer || disposed) return;
      unregisterWarfareItems(layer);
      layer.clearLayers();
      const data = historicalWarfareData;
      if (!data || !atlasEventsEnabled()) {
        syncTileBadges();
        return;
      }

      const year = selectedYear.value;
      let drawn = 0;
      if (showHistoricalCampaigns.value) {
        for (const war of data.wars ?? []) {
          if (disposed || generation !== historyUpdateGeneration) return;
          if (!isWarInYear(war, year)) continue;
          // Lines connect known faction locations, not an observed army route.
          renderWarOverlay({ ...war, isActive: true }, layer, router, toLatLng, registerTileItem, true);
          if (++drawn % 75 === 0) await yieldToBrowser();
        }
      }
      if (showHistoricalBattles.value) {
        for (const battle of data.battles ?? []) {
          if (disposed || generation !== historyUpdateGeneration) return;
          if (!isBattleInYear(battle, year)) continue;
          renderBattleMarker({ ...battle, isActive: false }, layer, router, toLatLng, registerTileItem);
          if (++drawn % 75 === 0) await yieldToBrowser();
        }
      }
      if (showHistoricalSiteOutcomes.value) {
        for (const event of data.siteConquests ?? []) {
          if (disposed || generation !== historyUpdateGeneration) return;
          if (!isSiteConquestInYear(event, year)) continue;
          renderSiteConquestMarker(event, layer, router, toLatLng, registerTileItem);
          if (++drawn % 75 === 0) await yieldToBrowser();
        }
      }
      syncTileBadges();
    };

    const loadHistoricalWarfare = async () => {
      if (historicalDataLoading || historicalWarfareData || !historyReady.value ||
        !atlasEventsEnabled() || disposed) return;
      historicalDataLoading = true;
      const generation = renderGeneration;
      historicalStatus.value = 'Loading recorded wars, battles, and conquests...';
      try {
        const data = await mapStore.loadWarfareMap(false) as WarfareMapDto | null;
        if (disposed || generation !== renderGeneration || !data) {
          if (!disposed && generation === renderGeneration) {
            historicalStatus.value = 'Historical warfare data unavailable.';
          }
          return;
        }
        historicalWarfareData = data;
        const additionalDates = getWarfareChangeYears(data, historyMaxYear.value);
        ownershipChangeYears = [...new Set([...ownershipChangeYears, ...additionalDates])]
          .sort((a, b) => a - b);
        historicalStatus.value = '';
        await refreshHistoricalWarfare(historyUpdateGeneration);
      } catch (error) {
        console.error('Unable to load historical warfare:', error);
        historicalStatus.value = 'Unable to load historical warfare events.';
      } finally {
        historicalDataLoading = false;
      }
    };

    // Change existing Canvas marker colors/owner layers in place. Avoid
    // recreating the world map and cancel stale updates while scrubbing.
    const applyHistoryYear = async () => {
      if (!historyReady.value || disposed) return;
      const generation = ++historyUpdateGeneration;
      const year = selectedYear.value;
      historyBusy.value = true;
      leafletMap.value?.closePopup();
      let siteMembershipChanged = false;
      try {
        for (let i = 0; i < siteLayers.length; i++) {
          if (disposed || generation !== historyUpdateGeneration) return;
          const { marker, site, item } = siteLayers[i];
          const owner = getSiteOwnerAtYear(site, year, historyMaxYear.value);
          const ownerLayer = ownerLayers[owner.ownerText] ?? ownerLayers['Unclaimed'];
          if (!owner.visible || !ownerLayer || !siteOwnerIsVisible(site, owner)) {
            if (item.layerGroup.hasLayer(marker)) {
              item.layerGroup.removeLayer(marker);
              siteMembershipChanged = true;
            }
          } else {
            if (item.layerGroup !== ownerLayer) {
              if (item.layerGroup.hasLayer(marker)) {
                item.layerGroup.removeLayer(marker);
              }
              item.layerGroup = ownerLayer;
              siteMembershipChanged = true;
            }
            if (!ownerLayer.hasLayer(marker)) {
              ownerLayer.addLayer(marker);
              siteMembershipChanged = true;
            }
            const nextColor = thematicColor(owner.ownerId, colorForSite(site, owner.color));
            // Avoid redrawing unchanged Canvas shapes on each history step.
            if (marker.options.color !== nextColor) {
              marker.setStyle({ color: nextColor });
            }
          }
          if (i % 200 === 199) await yieldToBrowser();
        }
        if (disposed || generation !== historyUpdateGeneration) return;
        await refreshTerritories(generation);
        if (disposed || generation !== historyUpdateGeneration) return;
        await refreshHistoricalWarfare(generation);
      } catch (error) {
        console.error('Could not update historical atlas:', error);
        historicalStatus.value = 'Historical atlas rendering failed; check the console.';
      } finally {
        if (generation === historyUpdateGeneration) {
          historyBusy.value = false;
          // Leave count markers in place when the year only changed colors
          // or ownership details, avoiding visible badge blinking on replay.
          if (siteMembershipChanged) syncTileBadges();
        }
      }
    };

    watch(
      [
        selectedYear, siteColorMode, colorCategories, showMonasteries, showCamps, showCaves,
        showNecromancers, filterMinorPowers, showEstimatedTerritories, showBorderLines,
        showHistoricalBattles, showHistoricalCampaigns,
        showHistoricalSiteOutcomes
      ],
      () => { void applyHistoryYear(); }
    );

    // This will hold the LayerGroups for different owners
    const ownerLayers: Record<string, LayerGroup> = Object.create(null);
    const controlLayers = shallowRef<L.Control>();

    const warfareLayer = shallowRef<LayerGroup | null>(null);

    watch([showHistoricalBattles, showHistoricalCampaigns, showHistoricalSiteOutcomes],
      () => { if (atlasEventsEnabled()) void loadHistoricalWarfare(); });

    const tileItemsMap = new Map<string, MapTileItem[]>();

    const getNominalControllerAtTile = (x: number, y: number): NominalTerritoryInfo | null => {
      const map = leafletMap.value;
      const width = worldStore.world?.width ?? 0;
      const height = worldStore.world?.height ?? 0;
      if (!map || !showEstimatedTerritories.value || !territoryOverlay.value ||
          !map.hasLayer(territoryOverlay.value) || !activeTerritoryGrid || !width || !height) {
        return null;
      }

      const ownerId = getTerritoryNationAtTile(activeTerritoryGrid, width, height, x, y, oceanMask);
      const grid = activeTerritoryGrid;
      const cell = Math.floor(y * grid.height / height) * grid.width + Math.floor(x * grid.width / width);
      const e = grid.evidence;
      const seed = ownerId != null && e ? e.seeds[e.strongestSeed[cell]] : undefined;
      return {
        ownerId,
        evidence: seed && e ? {
          settlement: seed.siteName ?? `Site at (${seed.x}, ${seed.y})`,
          strength: e.strength[cell],
          runner: e.runner[cell] < 0 ? null : activeTerritoryOwners.get(e.runner[cell]) ?? `Faction #${e.runner[cell]}`,
          runnerStrength: e.runnerStrength[cell], anchored: !!e.anchors[cell],
        } : undefined,
        colorMeaning: ownerId == null ? undefined : colorCategories.value.get(ownerId)?.label,
        ownerLink: ownerId == null ? undefined : activeTerritoryOwners.get(ownerId),
        ocean: isOceanTile(oceanMask, width, x, y),
      };
    };

    const showTerritoryTip = (event: L.LeafletMouseEvent) => {
      const map = leafletMap.value;
      if (!map || !showEstimatedTerritories.value || historyBusy.value) {
        clearTerritoryTip();
        return;
      }
      const x = Math.floor(event.latlng.lng / 8);
      const y = Math.floor((worldStore.world?.height ?? 0) - event.latlng.lat / 8);
      const key = `${x},${y},${selectedYear.value}`;
      if (key !== hoverKey) {
        const info = getNominalControllerAtTile(x, y);
        clearTerritoryTip();
        hoverKey = key;
        if (info?.ownerId != null) {
          territoryTip.setLatLng(event.latlng).setContent(territorySummary(info, selectedYear.value)).addTo(map);
        }
      } else if (map.hasLayer(territoryTip)) territoryTip.setLatLng(event.latlng);
    };

    const getActiveItemsAtTile = (x: number, y: number): MapTileItem[] => {
      if (!leafletMap.value) return [];
      const key = coordinateKey(x, y);
      const items = tileItemsMap.get(key) ?? [];
      return items.filter(item =>
        leafletMap.value!.hasLayer(item.layerGroup) &&
        (item.type !== 'site' || item.layerGroup.hasLayer(item.marker))
      );
    };

    const bindTileMarkerPopup = (marker: L.Layer, x: number, y: number) => {
      if ('bindPopup' in marker && typeof (marker as any).bindPopup === 'function') {
        (marker as any).bindPopup(() => {
          const activeItems = getActiveItemsAtTile(x, y);
          return createUnifiedPickerPopup(activeItems, router, selectedYear.value, historyMaxYear.value,
            getNominalControllerAtTile(x, y));
        }, { minWidth: 220 });
      }
    };

    const registerTileItem = (item: MapTileItem) => {
      const key = coordinateKey(item.x, item.y);
      const items = tileItemsMap.get(key) ?? [];
      items.push(item);
      tileItemsMap.set(key, items);
      bindTileMarkerPopup(item.marker, item.x, item.y);
    };

    const unregisterWarfareItems = (layer: LayerGroup | null) => {
      if (!layer) return;
      for (const [key, items] of tileItemsMap.entries()) {
        const filtered = items.filter(i => i.layerGroup !== layer);
        if (filtered.length > 0) {
          tileItemsMap.set(key, filtered);
        } else {
          tileItemsMap.delete(key);
        }
      }
    };

    let syncingTileBadges = false;
    const syncTileBadges = () => {
      if (!leafletMap.value || isRenderingSites || syncingTileBadges || disposed) return;
      syncingTileBadges = true;
      try {
      const map = leafletMap.value;
      if (!siteCountLayer.value) {
        siteCountLayer.value = new L.LayerGroup();
      }
      const countLayer = siteCountLayer.value;
      countLayer.clearLayers();

      const isMaxZoom = map.getZoom() === map.getMaxZoom();
      const scale = 8;
      const height = worldStore.world.height ?? 0;

      if (isMaxZoom) {
        for (const items of tileItemsMap.values()) {
          const activeItems = items.filter(item =>
            map.hasLayer(item.layerGroup) &&
            (item.type !== 'site' || item.layerGroup.hasLayer(item.marker))
          );

          if (activeItems.length > 1) {
            const { x, y } = activeItems[0];
            const countBadge = L.marker(
              [(height - y) * scale - 0.5 * scale, x * scale + 0.5 * scale],
              {
                icon: L.divIcon({
                  className: 'site-count-marker',
                  html: `<span>${activeItems.length}</span>`,
                  iconSize: [12, 12],
                  iconAnchor: [6, 6],
                }),
                interactive: false,
                keyboard: false,
                zIndexOffset: 1000,
              }
            );
            countLayer.addLayer(countBadge);
          }
        }

        if (!map.hasLayer(countLayer as any)) {
          map.addLayer(countLayer as any);
        }
      } else {
        if (map.hasLayer(countLayer as any)) {
          map.removeLayer(countLayer as any);
        }
      }
      } finally {
        syncingTileBadges = false;
      }
    };

    const onWindowResize = () => {
      leafletMap.value?.invalidateSize({ pan: false, animate: false });
    };

    const initMap = async () => {
      if (!leafletMap.value) {
        leafletMap.value = L.map('map', {
          crs: L.CRS.Simple,
          zoom: 0,
          minZoom: -2,
          maxZoom: 2,
          preferCanvas: true
        });
        const territoryPane = leafletMap.value.createPane('territoryPane');
        territoryPane.style.zIndex = '350';
        territoryPane.style.pointerEvents = 'none';
        // Do not mutate marker layers in response to their own overlay events.
        // Visibility changes are handled explicitly by the owner controls.
        leafletMap.value.on('zoomend', syncTileBadges);
        leafletMap.value.on('click', selectSiteAtMapClick);
        leafletMap.value.on('mousemove', showTerritoryTip);
        leafletMap.value.on('mouseout zoomstart movestart popupopen', clearTerritoryTip);

        // ResizeObserver callbacks calling invalidateSize can create a
        // resize/invalidate/resize feedback cycle on some layouts.
        // A window resize listener cannot retrigger itself this way.
        window.addEventListener('resize', onWindowResize);
      }

      try {
        mapProgress.value = 'Loading world data...';
        await worldStore.loadWorld();
        if (disposed) return;
        // Older imports returned currentYear=0 even for ancient worlds.
        // Use all recorded site ownership dates as a fallback.
        const historySites = toRaw(worldStore.world?.siteMarkers ?? []) as SiteMarker[];
        historyMaxYear.value = getTimelineMaxYear(worldStore.world?.currentYear, historySites);
        selectedYear.value = historyMaxYear.value;

        const width = worldStore.world?.width ?? 0;
        const height = worldStore.world?.height ?? 0;
        if (!width || !height) {
          mapError.value = 'World dimensions are unavailable. Try reloading the world.';
          return;
        }

        // The water mask (oceans and lakes) comes from overworld regions,
        // not colors in the exported map image.
        oceanMask = null;
        terrainTiles = undefined;
        landComponents = null;
        try {
          const maskResponse = await fetch('http://localhost:15421/api/WorldMap/territory-terrain');
          if (!maskResponse.ok) {
            throw new Error('Unable to load the ocean terrain mask.');
          }
          const tiles = new Uint8Array(await maskResponse.arrayBuffer());
          if (tiles.length !== width * height) {
            throw new Error('The ocean terrain mask does not match the loaded world.');
          }
          if (disposed) return;
          terrainTiles = tiles;
          const mask = new Uint8Array(Math.ceil(tiles.length / 8));
          for (let i = 0; i < tiles.length; i++) {
            if (tiles[i] === 4 || tiles[i] === 10) mask[i >> 3] |= 1 << (i & 7);
          }
          oceanMask = mask;
          // Cache land connectivity once per imported world, rather than
          // reflooding every year of historical territory playback.
          landComponents = buildLandComponents(width, height, mask);
        } catch (error) {
          // Keep the rest of the map usable without showing misleading
          // territory over oceans when the terrain service is unavailable.
          console.error('Unable to load ocean terrain:', error);
          showEstimatedTerritories.value = false;
          mapError.value = 'Estimated territories are disabled because ocean terrain data is unavailable.';
        }

        // The large map uses 10 px per world tile. Limit image dimensions
        // to avoid allocating hundreds of megabytes for large DF worlds.
        const useLargeImage = width * height * 100 <= 16_000_000;
        mapProgress.value = 'Loading map image...';
        await mapStore.loadWorldMap(useLargeImage ? 'Large' : 'Default');
        if (disposed) return;

        const image = useLargeImage ? mapStore.worldMapMax : mapStore.worldMapMid;
        if (image) {
          await loadImageToMap(image);
        } else {
          mapError.value = 'Unable to load the map image. Check the server console for details.';
        }
      } catch (error) {
        console.error('Unable to initialize world map:', error);
        mapError.value = error instanceof Error ? error.message : String(error);
      } finally {
        if (!disposed) {
          if (leafletMap.value) {
            // Add the all/none control only after map initialization.
            addCustomControl(leafletMap.value, ownerLayers, warfareLayer as any, () => {
              syncTileBadges();
              ownerVisibilityVersion++;
              void applyHistoryYear();
              if (warfareLayer.value && leafletMap.value?.hasLayer(warfareLayer.value)) {
                void loadWarfareOverlay();
              }
            });
            leafletMap.value.invalidateSize();
          }
          if (!isRenderingSites) mapProgress.value = '';
        }
      }
    };

    const toLatLng = (x: number, y: number): L.LatLngTuple => {
      const scale = 8;
      const height = worldStore.world?.height ?? 0;
      return [(height - y) * scale - 0.5 * scale, x * scale + 0.5 * scale];
    };

    // Canvas-drawn sites are often smaller than a screen pixel at overview
    // zoom. Resolve clicks using the world tile grid, not vector hit testing.
    const selectSiteAtMapClick = (event: L.LeafletMouseEvent) => {
      const map = leafletMap.value;
      if (!map || isRenderingSites || disposed) return;

      // Let independently interactive warfare markers handle their own clicks.
      const source = (event as L.LeafletMouseEvent & { sourceTarget?: L.Evented }).sourceTarget;
      if (source && source !== map) return;

      const width = worldStore.world?.width ?? 0;
      const height = worldStore.world?.height ?? 0;
      const scale = 8;
      const tileX = Math.floor(event.latlng.lng / scale);
      const tileY = Math.floor(height - event.latlng.lat / scale);
      if (tileX < 0 || tileX >= width || tileY < 0 || tileY >= height) return;

      let selectedX = tileX;
      let selectedY = tileY;
      let items = getActiveItemsAtTile(tileX, tileY);

      // At low zoom, allow a short screen-space click tolerance around a
      // site rather than forcing the user to hit a 1-2 px world tile.
      if (items.length === 0) {
        const pixelsPerTile = scale * Math.pow(2, map.getZoom());
        const tileRadius = Math.min(10, Math.ceil(10 / pixelsPerTile));
        let closestDistance = Number.POSITIVE_INFINITY;
        for (let dy = -tileRadius; dy <= tileRadius; dy++) {
          for (let dx = -tileRadius; dx <= tileRadius; dx++) {
            const x = tileX + dx;
            const y = tileY + dy;
            if (x < 0 || x >= width || y < 0 || y >= height) continue;

            const candidates = getActiveItemsAtTile(x, y);
            if (candidates.length === 0) continue;

            const center = toLatLng(x, y);
            const distance = map.latLngToContainerPoint(center)
              .distanceTo(map.latLngToContainerPoint(event.latlng));
            if (distance <= 10 && distance < closestDistance) {
              closestDistance = distance;
              selectedX = x;
              selectedY = y;
              items = candidates;
            }
          }
        }
      }

      const territory = getNominalControllerAtTile(tileX, tileY);
      if (territory?.ownerId != null) selectedNationId.value = territory.ownerId;
      if (items.length === 0 && !territory) return;
      L.popup({ minWidth: 220 })
        .setLatLng(items.length ? toLatLng(selectedX, selectedY) : event.latlng)
        .setContent(createUnifiedPickerPopup(items, router, selectedYear.value, historyMaxYear.value,
          territory))
        .openOn(map);
    };

    const handleObjectFocus = async (type: string, id: number) => {
      if (!leafletMap.value) return;

      if (highlightLayer.value) {
        leafletMap.value.removeLayer(highlightLayer.value as unknown as Layer);
      }
      highlightLayer.value = new L.LayerGroup().addTo(leafletMap.value);

      const siteMarkers = worldStore.world.siteMarkers ?? [];

      const addPulseCircle = (x: number, y: number, radius = 18) => {
        const latlng = toLatLng(x, y);
        const circle = L.circle(latlng, {
          pane: 'overlayPane',
          color: '#ffcc00',
          fillColor: '#ff3300',
          fillOpacity: 0.4,
          radius: radius,
          weight: 4,
          interactive: false,
          className: 'target-highlight-pulse',
        });
        highlightLayer.value?.addLayer(circle);
      };

      const lowerType = type.toLowerCase();

      // 1. SITE
      if (lowerType === 'site') {
        const site = siteMarkers.find(s => s.id === id);
        if (site && site.coordinates?.length) {
          const { x, y } = site.coordinates[0];
          if (x != null && y != null) {
            const latlng = toLatLng(x, y);
            leafletMap.value.setView(latlng, 1);
            addPulseCircle(x, y, 16);

            const siteEntry = siteMarkersMap.get(id);
            if (siteEntry) {
              siteEntry.marker.openPopup();
            }
            return;
          }
        }
        await fetchAndFocusCoordinates(type, id);
      }
      // 2. ENTITY (Civilization / Faction / Group owning sites)
      else if (lowerType === 'entity') {
        // Find sites owned by entity ID (using ownerId or currentOwnerId)
        // @ts-ignore
        const matchingSites = siteMarkers.filter(s => s.ownerId === id || s.currentOwnerId === id);

        if (matchingSites.length > 0) {
          const points: L.LatLngTuple[] = [];

          // Make sure matching owner layers are active on the map
          for (const site of matchingSites) {
            const ownerText = site.ownerText ?? 'Unknown';
            if (ownerLayers[ownerText] && !leafletMap.value.hasLayer(ownerLayers[ownerText])) {
              leafletMap.value.addLayer(ownerLayers[ownerText]);
            }

            site.coordinates?.forEach(coord => {
              if (coord.x != null && coord.y != null) {
                points.push(toLatLng(coord.x, coord.y));
                addPulseCircle(coord.x, coord.y, 16);
              }
            });
          }

          if (points.length === 1) {
            leafletMap.value.setView(points[0], 1);
            const firstSite = matchingSites[0];
            const siteEntry = firstSite.id ? siteMarkersMap.get(firstSite.id) : undefined;
            if (siteEntry) {
              siteEntry.marker.openPopup();
            }
          } else if (points.length > 1) {
            const bounds = L.latLngBounds(points);
            leafletMap.value.fitBounds(bounds, { padding: [80, 80] });
          }
        } else {
          // Entity has no current sites in siteMarkers list -> fetch center/coords from API
          await fetchAndFocusCoordinates(type, id);
        }
      }
      // 3. WAR
      else if (lowerType === 'war') {
        if (!warfareLayer.value) {
          warfareLayer.value = new L.LayerGroup();
        }
        if (!leafletMap.value.hasLayer(warfareLayer.value as any)) {
          leafletMap.value.addLayer(warfareLayer.value as any);
        }

        const warfareDto: WarfareMapDto | null = await mapStore.loadWarOverlay(id);
        if (warfareDto && warfareDto.wars && warfareDto.wars.length > 0) {
          const warData = warfareDto.wars[0];
          const warRes = renderWarOverlay(warData, warfareLayer.value as any, router, toLatLng, registerTileItem);
          const points: L.LatLngTuple[] = [...warRes.points];

          if (warData.attackerCoordinates) {
            addPulseCircle(warData.attackerCoordinates.x, warData.attackerCoordinates.y, 20);
          }
          if (warData.defenderCoordinates) {
            addPulseCircle(warData.defenderCoordinates.x, warData.defenderCoordinates.y, 20);
          }

          if (warfareDto.battles && warfareDto.battles.length > 0) {
            for (const bData of warfareDto.battles) {
              const res = renderBattleMarker(bData, warfareLayer.value as any, router, toLatLng, registerTileItem);
              if (res) {
                points.push(res.latlng);
                if (bData.coordinates) {
                  addPulseCircle(bData.coordinates.x, bData.coordinates.y, 16);
                }
              }
            }
          }

          syncTileBadges();

          if (points.length === 1) {
            leafletMap.value.setView(points[0], 1);
          } else if (points.length > 1) {
            const bounds = L.latLngBounds(points);
            leafletMap.value.fitBounds(bounds, { padding: [80, 80] });
          }

          if (warRes.mainMarker) {
            warRes.mainMarker.openPopup();
          }
        }
      }
      // 4. BATTLE
      else if (lowerType === 'battle') {
        if (!warfareLayer.value) {
          warfareLayer.value = new L.LayerGroup();
        }
        if (!leafletMap.value.hasLayer(warfareLayer.value as any)) {
          leafletMap.value.addLayer(warfareLayer.value as any);
        }

        const warfareDto: WarfareMapDto | null = await mapStore.loadBattleMarker(id);
        if (warfareDto && warfareDto.battles && warfareDto.battles.length > 0) {
          const battleData = warfareDto.battles[0];
          const points: L.LatLngTuple[] = [];

          if (warfareDto.wars && warfareDto.wars.length > 0) {
            const warData = warfareDto.wars[0];
            const warRes = renderWarOverlay(warData, warfareLayer.value as any, router, toLatLng, registerTileItem);
            points.push(...warRes.points);
          }

          const res = renderBattleMarker(battleData, warfareLayer.value as any, router, toLatLng, registerTileItem);
          if (res) {
            points.push(res.latlng);
            if (battleData.coordinates) {
              addPulseCircle(battleData.coordinates.x, battleData.coordinates.y, 22);
            }
            leafletMap.value.setView(res.latlng, 1);
            res.marker.openPopup();
          } else if (points.length > 0) {
            if (points.length === 1) {
              leafletMap.value.setView(points[0], 1);
            } else {
              const bounds = L.latLngBounds(points);
              leafletMap.value.fitBounds(bounds, { padding: [80, 80] });
            }
          }

          syncTileBadges();
        }
      }
      // 5. OTHER OBJECT TYPES (Region, Landmass, River, Construction, Structure, MountainPeak, Artifact, etc.)
      else {
        await fetchAndFocusCoordinates(type, id);
      }
    };

    const fetchAndFocusCoordinates = async (type: string, id: number) => {
      if (!leafletMap.value) return;

      const scale = 8;
      const addPulseCircle = (x: number, y: number, radius = 18) => {
        const latlng = toLatLng(x, y);
        const circle = L.circle(latlng, {
          pane: 'overlayPane',
          color: '#ffcc00',
          fillColor: '#ff3300',
          fillOpacity: 0.4,
          radius: radius,
          weight: 4,
          interactive: false,
          className: 'target-highlight-pulse',
        });
        highlightLayer.value?.addLayer(circle);
      };

      try {
        const response = await fetch(`http://localhost:15421/api/WorldMap/coordinates/${type}/${id}`);
        if (!response.ok) return;
        const data = await response.json();

        if (data && data.coordinates && data.coordinates.length > 0) {
          const { minX, maxX, minY, maxY, centerX, centerY } = data;
          if (minX != null && maxX != null && minY != null && maxY != null) {
            if (minX === maxX && minY === maxY) {
              const latlng = toLatLng(centerX, centerY);
              leafletMap.value.setView(latlng, 1);
            } else {
              const southWest = toLatLng(minX, maxY);
              const northEast = toLatLng(maxX, minY);
              const bounds = L.latLngBounds(southWest, northEast);
              leafletMap.value.fitBounds(bounds, { padding: [80, 80] });
            }
          } else if (centerX != null && centerY != null) {
            const latlng = toLatLng(centerX, centerY);
            leafletMap.value.setView(latlng, 1);
          }

          if (centerX != null && centerY != null) {
            const radius = (maxX != null && minX != null) ? Math.max(16, (maxX - minX + 1) * scale * 0.6) : 18;
            addPulseCircle(centerX, centerY, isNaN(radius) ? 18 : radius);
          }
        }
      } catch (err) {
        console.error('Failed to fetch object coordinates for map focus:', err);
      }
    };

    const loadWarfareOverlay = async () => {
      if (warfareLoaded || warfareLoading || disposed || !warfareLayer.value) return;
      warfareLoading = true;
      const generation = renderGeneration;
      try {
        const data: WarfareMapDto | null = await mapStore.loadWarfareMap(true);
        if (!data || disposed || renderGeneration !== generation || !warfareLayer.value) return;

        unregisterWarfareItems(warfareLayer.value);
        warfareLayer.value.clearLayers();

        let processed = 0;
        for (const war of data.wars ?? []) {
          if (disposed || renderGeneration !== generation || !warfareLayer.value) return;
          renderWarOverlay(war, warfareLayer.value, router, toLatLng, registerTileItem);
          if (++processed % 150 === 0) await yieldToBrowser();
        }
        for (const battle of data.battles ?? []) {
          if (disposed || renderGeneration !== generation || !warfareLayer.value) return;
          renderBattleMarker(battle, warfareLayer.value, router, toLatLng, registerTileItem);
          if (++processed % 150 === 0) await yieldToBrowser();
        }

        warfareLoaded = true;
        syncTileBadges();
      } catch (error) {
        console.error('Failed to render the warfare overlay:', error);
      } finally {
        warfareLoading = false;
      }
    };

    const loadImageToMap = async (base64Image: string) => {
      if (!leafletMap.value) return;
      const width = worldStore.world?.width;
      const height = worldStore.world?.height;
      if (!width || !height || !base64Image) return;

      const generation = ++renderGeneration;
      nationData.value = null;
      nationDataMessage.value = '';
      if (nationColorMode.value !== 'Nation') void loadNationData();
      historyReady.value = false;
      extentGeneration++;
      extentBusy.value = false;
      extentAvailable.value = false;
      extentStatus.value = '';
      maximumExtents.value = null;
      historyUpdateGeneration++;
      stopHistoryPlayback();
      historyBusy.value = false;
      isRenderingSites = true;
      mapProgress.value = 'Preparing map markers...';
      mapError.value = '';
      try {
        if (currentOverlay.value) {
          leafletMap.value.removeLayer(currentOverlay.value as unknown as Layer);
          currentOverlay.value = null;
        }
        if (siteCountLayer.value) {
          leafletMap.value.removeLayer(siteCountLayer.value as unknown as Layer);
          siteCountLayer.value = null;
        }
        territoryNames?.remove();
        territoryNames = null;
        if (territoryOverlay.value) {
          leafletMap.value.removeLayer(territoryOverlay.value);
          territoryOverlay.value = null;
        }
        territorySnapshotKey = '';
        clearTerritoryTip();
        activeTerritoryGrid = null;
        activeTerritoryOwners.clear();
        territoryLandTiles.value = new Map();
        nationOptions.value = [];
        nationHistory.value = null;
        if (historicalWarfareLayer.value) {
          leafletMap.value.removeLayer(historicalWarfareLayer.value);
          historicalWarfareLayer.value.clearLayers();
          historicalWarfareLayer.value = null;
        }
        historicalWarfareData = null;
        if (warfareLayer.value && leafletMap.value.hasLayer(warfareLayer.value)) {
          leafletMap.value.removeLayer(warfareLayer.value);
        }
        warfareLayer.value?.clearLayers();
        warfareLoaded = false;

        for (const key in ownerLayers) {
          if (leafletMap.value.hasLayer(ownerLayers[key])) {
            leafletMap.value.removeLayer(ownerLayers[key]);
          }
          ownerLayers[key].clearLayers();
          delete ownerLayers[key];
        }
        if (controlLayers.value) {
          leafletMap.value.removeControl(controlLayers.value);
          controlLayers.value = undefined;
        }

        siteMarkersMap.clear();
        siteLayers.length = 0;
        tileItemsMap.clear();

        const scale = 8;
        const bounds: L.LatLngBoundsExpression = [[0, 0], [scale * height, scale * width]];
        const imageOverlay = L.imageOverlay(base64Image, bounds, {
          pane: 'tilePane',
          interactive: false,
        });

        imageOverlay.addTo(leafletMap.value);
        currentOverlay.value = imageOverlay;
        leafletMap.value.setMaxBounds(bounds);

        // Show the background immediately while markers are built incrementally.
        const queryType = route.query.type as string | undefined;
        const queryId = route.query.id ? parseInt(route.query.id as string, 10) : undefined;
        if (!queryType || !queryId || isNaN(queryId)) {
          leafletMap.value.fitBounds(bounds);
        }

        warfareLayer.value = new L.LayerGroup();
        historicalWarfareLayer.value = new L.LayerGroup().addTo(leafletMap.value);

        // Skip Vue's deep proxies while iterating over potentially tens of
        // thousands of exported sites and polygon coordinates.
        const markers = toRaw(worldStore.world.siteMarkers ?? []) as SiteMarker[];
        necromancerNationIds = getNecromancerNationIds(markers);
        nationOptions.value = listHistoricalNations(markers, historyMaxYear.value);
        selectedNationId.value = nationOptions.value[0]?.id ?? -1;
        nationHistory.value = selectedNationId.value < 0 ? null :
          buildNationExpansionHistory(markers, selectedNationId.value, historyMaxYear.value);
        territoryChangeYears = getOwnershipChangeYears(markers, historyMaxYear.value);
        ownershipChangeYears = [...territoryChangeYears];

        // An ownerless site remains selectable, so it needs its own
        // layer regardless of whether any current site is unclaimed.
        if (!ownerLayers['Unclaimed']) {
          ownerLayers['Unclaimed'] = new L.LayerGroup();
          ownerLayers['Unclaimed'].addTo(leafletMap.value);
        }

        let created = 0;
        for (const siteMarker of markers) {
          if (disposed || generation !== renderGeneration || !leafletMap.value) return;
          if (!siteMarker.coordinates || !siteMarker.owner) continue;

          const ownerText = siteMarker.ownerText ?? 'Others';
          if (!ownerLayers[ownerText]) {
            ownerLayers[ownerText] = new L.LayerGroup();
            ownerLayers[ownerText].addTo(leafletMap.value);
          }

          // These owner groups are also available when the selected year is
          // before their last known holding. The control never loses factions
          // simply because they have no sites in the current snapshot.
          for (const period of siteMarker.ownerHistory ?? []) {
            const historicName = period.ownerText ?? 'Unclaimed';
            if (!ownerLayers[historicName]) {
              ownerLayers[historicName] = new L.LayerGroup();
              ownerLayers[historicName].addTo(leafletMap.value);
            }
          }

          const initialOwner = getSiteOwnerAtYear(siteMarker, selectedYear.value, historyMaxYear.value);
          const initialLayer = ownerLayers[initialOwner.ownerText] ?? ownerLayers['Unclaimed'];

          for (const coordinate of siteMarker.coordinates) {
            if (coordinate.x == null || coordinate.y == null) continue;
            const marker = createMarker(
              siteMarker.type ?? 'Unknown',
              thematicColor(initialOwner.ownerId, colorForSite(siteMarker, initialOwner.color)),
              toLatLng(coordinate.x, coordinate.y),
              siteRenderer
            );
            const item: MapTileItem = {
              type: 'site',
              x: coordinate.x,
              y: coordinate.y,
              layerGroup: initialLayer,
              marker,
              data: { marker: siteMarker, x: coordinate.x, y: coordinate.y },
            };
            siteLayers.push({ marker, site: siteMarker, item });
            registerTileItem(item);
            if (initialOwner.visible && siteOwnerIsVisible(siteMarker, initialOwner)) {
              initialLayer.addLayer(marker);
            }

            if (siteMarker.id != null) {
              siteMarkersMap.set(siteMarker.id, { marker, popup: null as any });
            }

            if (++created % 150 === 0) {
              mapProgress.value = `Rendering map sites: ${created.toLocaleString()} markers`;
              await yieldToBrowser();
              if (disposed || generation !== renderGeneration) return;
            }
          }
        }

        // Every owner is available. Only the visible control rows are
        // mounted at once, so the layer chooser never needs an arbitrary cap.
        controlLayers.value = createOwnerLayerControl(
          leafletMap.value, ownerLayers, warfareLayer.value,
          () => {
            syncTileBadges();
            ownerVisibilityVersion++;
            void applyHistoryYear();
          },
          () => { void loadWarfareOverlay(); },
          ownerPanelExpanded
        );

        historyReady.value = true;
        extentAvailable.value = !!oceanMask;
        if (!extentAvailable.value) extentStatus.value = 'Maximum extent requires the territory terrain mask.';
        if (nationSortKey.value === 'extent-desc') void calculateMaximumExtent();

        // The warfare layer starts unchecked. Load its data only when a user
        // enables it rather than making a potentially huge request on every map open.
        if (queryType && queryId && !isNaN(queryId)) {
          void handleObjectFocus(queryType, queryId);
        }
      } catch (error) {
        console.error('Failed to render world map markers:', error);
        mapError.value = error instanceof Error ? error.message : String(error);
      } finally {
        if (generation === renderGeneration) {
          isRenderingSites = false;
          mapProgress.value = '';
          syncTileBadges();
          if (historyReady.value && !disposed) {
            void applyHistoryYear();
            void loadHistoricalWarfare();
          }
        }
      }
    };

    // The initial Promise.all loads the map once. Watching both asynchronous
    // responses used to build every marker twice when the view first opened.

    watch(() => [route.query.type, route.query.id], ([newType, newId]) => {
      if (newType && newId) {
        const typeStr = newType as string;
        const idNum = parseInt(newId as string, 10);
        if (!isNaN(idNum)) {
          void handleObjectFocus(typeStr, idNum);
        }
      }
    });

    onMounted(() => {
      initMap();
    });

    onBeforeUnmount(() => {
      disposed = true;
      extentGeneration++;
      renderGeneration++;
      historyUpdateGeneration++;
      stopHistoryPlayback();
      window.removeEventListener('resize', onWindowResize);
      if (leafletMap.value) {
        leafletMap.value.off('click', selectSiteAtMapClick);
        leafletMap.value.remove();
      }
    });

    return {
      mapStore,
      siteColorMode,
      siteColorsExpanded, nationColorModes, nationColorMode, chooseNationMode, colorLegend, practiceOptions, practice, nationDataMessage,
      showMonasteries,
      showCamps,
      showCaves,
      showNecromancers,
      filterMinorPowers,
      showEstimatedTerritories,
      showBorderLines,
      showHistoricalBattles,
      showHistoricalCampaigns,
      showHistoricalSiteOutcomes,
      historicalStatus,
      mapError,
      mapProgress,
      historyReady,
      historyMaxYear,
      selectedYear,
      historyPlaying,
      stepHistoryYear,
      jumpToHistoryChange,
      goToPresent,
      jumpToNationPeak,
      jumpToNationChange,
      onHistorySliderInput,
      toggleHistoryPlayback,
      nationExpansionExpanded,
      nationOptions,
      nationSortKey,
      sortedNationOptions,
      maximumExtents, selectedMaximumExtent, extentBusy, extentAvailable, extentStatus,
      calculateMaximumExtent, cancelMaximumExtent, jumpToMaximumExtent,
      selectedNationId,
      selectedNation,
      nationHistory,
      nationSnapshot,
      selectedNationArea,
      nationChartPath,
      nationChartCursor,
    };
  },
});
</script>

<style>
.territory-names {
  pointer-events: none;
}
.territory-names text {
  font-family: Georgia, serif;
  font-weight: bold;
  text-anchor: middle;
  dominant-baseline: central;
  fill: #fff9e9;
  stroke: #211b18;
  stroke-width: 0.12em;
  stroke-linejoin: round;
  paint-order: stroke fill;
}
.nominal-territory-info {
  border-bottom: 1px solid #7775;
  margin-bottom: 8px;
  padding-bottom: 8px;
}
.nominal-territory-info strong {
  display: block;
  margin-bottom: 4px;
}
.map-container {
  height: 880px;
  width: 100%;
  position: relative;
  /* Ensure the map and controls are positioned properly */
}

/* The two map controls collapse independently without unloading layers. */
.map-panel-toggle {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
  width: 100%;
  padding: 2px 0;
  min-height: 24px;
  border: 0;
  background: transparent;
  color: inherit;
  font: inherit;
  text-align: left;
  cursor: pointer;
}
.map-panel-toggle:focus-visible {
  outline: 2px solid currentColor;
  outline-offset: 2px;
}
.map-panel-toggle span {
  font-size: 15px;
}
.owner-layer-control {
  box-sizing: border-box;
  width: 250px;
  padding: 10px;
  background: rgb(var(--v-theme-surface));
  color: rgb(var(--v-theme-on-surface));
  box-shadow: 0 1px 5px rgba(0, 0, 0, 0.4);
  border-radius: 4px;
}
.owner-layer-control--collapsed {
  width: 160px;
}
.owner-layer-control__body[hidden] {
  display: none;
}
.owner-layer-control__search {
  display: block;
  width: 100%;
  margin: 8px 0 5px;
  padding: 4px;
  border: 1px solid currentColor;
  border-radius: 3px;
  background: rgb(var(--v-theme-background));
  color: inherit;
}
.owner-layer-control__count {
  font-size: 11px;
  margin-bottom: 5px;
  opacity: 0.8;
}
.owner-layer-control__viewport {
  position: relative;
  overflow-y: auto;
  overscroll-behavior: contain;
}
.owner-layer-control__contents {
  position: relative;
}
.owner-layer-control__row {
  position: absolute;
  left: 0;
  right: 0;
  height: 29px;
  display: flex;
  align-items: center;
  gap: 7px;
  font-size: 12px;
  cursor: pointer;
}
.owner-layer-control__row span {
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}
.owner-layer-control__war {
  display: block;
  margin-top: 8px;
  font-size: 12px;
  cursor: pointer;
}

.history-stepper {
  position: absolute;
  bottom: 14px;
  left: 50%;
  transform: translateX(-50%);
  z-index: 1000;
  box-sizing: border-box;
  width: min(600px, calc(100% - 28px));
  padding: 12px 16px;
  border-radius: 7px;
  background: rgb(var(--v-theme-surface));
  color: rgb(var(--v-theme-on-surface));
  box-shadow: 0 2px 12px rgba(0, 0, 0, 0.45);
}
.history-stepper__title {
  display: flex;
  justify-content: space-between;
  align-items: baseline;
  margin-bottom: 8px;
  font-size: 14px;
}
.history-stepper__actions {
  display: flex;
  flex-wrap: wrap;
  gap: 5px;
  justify-content: center;
}
.history-stepper__actions button {
  min-width: 44px;
  border: 1px solid currentColor;
  border-radius: 4px;
  padding: 4px 9px;
  cursor: pointer;
  background: rgb(var(--v-theme-background));
  color: inherit;
  font-size: 12px;
}
.history-stepper__actions button:disabled {
  opacity: 0.35;
  cursor: default;
}
.history-stepper__actions button:not(:disabled):hover {
  filter: brightness(1.15);
}
.history-stepper__range {
  display: block;
  margin-top: 10px;
  width: 100%;
  cursor: pointer;
  accent-color: #7895f2;
}
.history-stepper__limits {
  display: flex;
  justify-content: space-between;
  font-size: 11px;
  opacity: 0.75;
}
.history-stepper small {
  display: block;
  font-size: 10px;
  opacity: 0.75;
  text-align: center;
  margin-top: 4px;
}

.nation-expansion-panel {
  position: absolute;
  right: 12px;
  bottom: 154px;
  z-index: 1000;
  box-sizing: border-box;
  width: min(290px, calc(100% - 24px));
  padding: 9px 12px;
  background: rgb(var(--v-theme-surface));
  color: rgb(var(--v-theme-on-surface));
  border-radius: 5px;
  box-shadow: 0 1px 6px rgba(0, 0, 0, 0.4);
  font-size: 12px;
}
.nation-expansion-panel__body {
  display: flex;
  flex-direction: column;
  gap: 7px;
  max-height: 320px;
  overflow-y: auto;
}
.nation-expansion-panel select {
  width: 100%;
  padding: 4px;
  border: 1px solid currentColor;
  border-radius: 3px;
  background: rgb(var(--v-theme-background));
  color: inherit;
}
.nation-expansion-panel__metrics {
  display: flex;
  flex-direction: column;
  gap: 5px;
}
.nation-expansion-panel__metrics > div,
.nation-expansion-panel__chart-heading,
.nation-expansion-panel__axis {
  display: flex;
  align-items: baseline;
  justify-content: space-between;
  gap: 8px;
}
.nation-expansion-panel__metrics strong {
  text-align: right;
}
.nation-expansion-panel__change {
  opacity: 0.85;
}
.nation-expansion-panel__navigation {
  display: flex;
  gap: 4px;
}
.nation-expansion-panel__navigation button {
  flex: 1;
  border: 1px solid currentColor;
  border-radius: 3px;
  padding: 4px 2px;
  background: rgb(var(--v-theme-background));
  color: inherit;
  cursor: pointer;
  font-size: 11px;
}
.nation-expansion-panel__navigation button:hover {
  filter: brightness(1.15);
}
.nation-expansion-panel svg {
  display: block;
  width: 100%;
  height: 90px;
}
.nation-expansion-panel__axis {
  font-size: 10px;
  opacity: 0.7;
}
.nation-expansion-panel small {
  font-size: 10px;
  opacity: 0.75;
}
.map-progress {
  position: absolute;
  bottom: 20px;
  left: 20px;
  z-index: 1100;
  padding: 8px 12px;
  background: rgba(30, 30, 30, 0.85);
  color: white;
  border-radius: 4px;
  pointer-events: none;
}

.map-error {
  position: absolute;
  top: 12px;
  left: 60px;
  z-index: 1100;
  padding: 10px 14px;
  color: #ffffff;
  background: #a12626;
  border-radius: 4px;
}

.site-color-selector {
  position: absolute;
  top: 84px;
  left: 10px;
  z-index: 1000;
  display: flex;
  flex-direction: column;
  gap: 4px;
  padding: 8px;
  border-radius: 4px;
  background: rgb(var(--v-theme-surface));
  color: rgb(var(--v-theme-on-surface));
  box-shadow: 0 1px 5px rgba(0, 0, 0, 0.4);
  font-size: 12px;
}

.site-color-selector--collapsed {
  width: 160px;
}
.nation-color-buttons, .nation-color-legend { display: flex; flex-wrap: wrap; gap: 4px 8px; }
.nation-color-buttons button { padding: 3px 6px; border: 1px solid currentColor; border-radius: 3px; }
.nation-color-buttons button[aria-pressed="true"] { background: rgb(var(--v-theme-primary)); color: rgb(var(--v-theme-on-primary)); }
.nation-color-legend span { display: inline-flex; align-items: center; gap: 4px; }
.nation-color-legend i { width: 10px; height: 10px; border-radius: 2px; }
.site-color-selector__body {
  max-width: min(280px, 65vw);
  max-height: 58vh;
  overflow-y: auto;
  display: flex;
  flex-direction: column;
  gap: 4px;
}
.site-color-selector select {
  background: rgb(var(--v-theme-background));
  color: inherit;
  border: 1px solid currentColor;
  border-radius: 3px;
  padding: 4px;
}

.site-visibility-options {
  display: flex;
  flex-direction: column;
  gap: 5px;
  padding-top: 5px;
  border-top: 1px solid rgba(127, 127, 127, 0.3);
}

.site-visibility-options label {
  display: flex;
  align-items: center;
  gap: 6px;
  cursor: pointer;
}

.site-visibility-options input {
  cursor: pointer;
}

.leaflet-image-layer {
  max-width: none !important;
  max-height: none !important;
  image-rendering: pixelated;
  image-rendering: crisp-edges;
}

.leaflet-control-layers,
.leaflet-container {
  background: rgb(var(--v-theme-background));
  color: rgb(var(--v-theme-foreground));
}

.leaflet-control-zoom-in,
.leaflet-control-zoom-out,
.leaflet-control-attribution,
.leaflet-popup {
  filter: invert(100%) hue-rotate(180deg) brightness(95%) contrast(90%);
}

.leaflet-control-layers-overlays label {
  margin-top: 4px;
}

.site-picker__heading {
  display: block;
  margin-bottom: 10px;
}

.site-picker--multiple .site-picker__item {
  padding: 8px 0;
}

.site-picker--multiple .site-picker__item + .site-picker__item {
  border-top: 1px solid rgba(127, 127, 127, 0.35);
}

.site-count-marker {
  pointer-events: none;
}

.site-count-marker span {
  display: flex;
  width: 12px;
  height: 12px;
  align-items: center;
  justify-content: center;
  border: 1px solid rgba(255, 255, 255, 0.8);
  border-radius: 50%;
  background: rgba(25, 25, 25, 0.72);
  box-shadow: 0 1px 2px rgba(0, 0, 0, 0.45);
  color: rgba(255, 255, 255, 0.9);
  font-size: 8px;
  font-weight: 600;
  line-height: 1;
}

@keyframes map-target-pulse {
  0% {
    stroke-width: 3px;
    stroke-opacity: 1;
    fill-opacity: 0.5;
  }
  50% {
    stroke-width: 7px;
    stroke-opacity: 0.7;
    fill-opacity: 0.2;
  }
  100% {
    stroke-width: 3px;
    stroke-opacity: 1;
    fill-opacity: 0.5;
  }
}

.target-highlight-pulse {
  animation: map-target-pulse 1.5s infinite ease-in-out;
}
</style>

