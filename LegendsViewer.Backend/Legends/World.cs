using System.Data;
using System.Diagnostics;
using System.Drawing;
using System.Text;
using LegendsViewer.Backend.Contracts;
using LegendsViewer.Backend.Extensions;
using LegendsViewer.Backend.Legends.Enums;
using LegendsViewer.Backend.Legends.EventCollections;
using LegendsViewer.Backend.Legends.Events;
using LegendsViewer.Backend.Legends.Extensions;
using LegendsViewer.Backend.Legends.Interfaces;
using LegendsViewer.Backend.Legends.Parser;
using LegendsViewer.Backend.Legends.Various;
using LegendsViewer.Backend.Legends.WorldLinks;
using LegendsViewer.Backend.Legends.WorldObjects;
using LegendsViewer.Backend.Utilities;

namespace LegendsViewer.Backend.Legends;

public class World : IDisposable, IWorld
{
    public Dictionary<CreatureInfo, Color> MainRaces { get; } = [];

    public string Name { get; set; } = string.Empty;
    public string AlternativeName { get; set; } = string.Empty;

    public List<WorldRegion> Regions { get; } = [];
    public List<UndergroundRegion> UndergroundRegions { get; } = [];
    public List<Landmass> Landmasses { get; } = [];
    public List<MountainPeak> MountainPeaks { get; } = [];
    public List<Identity> Identities { get; } = [];
    public List<River> Rivers { get; } = [];
    public List<Site> Sites { get; } = [];
    public List<HistoricalFigure> HistoricalFigures { get; } = [];
    public List<Entity> Entities { get; } = [];
    public List<Era> Eras { get; } = [];
    public List<Artifact> Artifacts { get; } = [];
    public List<WorldConstruction> WorldConstructions { get; } = [];
    public List<PoeticForm> PoeticForms { get; } = [];
    public List<MusicalForm> MusicalForms { get; } = [];
    public List<DanceForm> DanceForms { get; } = [];
    public List<WrittenContent> WrittenContents { get; } = [];
    public List<Structure> Structures { get; } = [];

    public List<EventCollection> EventCollections { get; } = [];
    public List<War> Wars => EventCollections.OfType<War>().ToList();
    public List<Battle> Battles => EventCollections.OfType<Battle>().ToList();
    public List<Duel> Duels => EventCollections.OfType<Duel>().ToList();
    public List<Raid> Raids => EventCollections.OfType<Raid>().ToList();
    public List<SiteConquered> SiteConquerings => EventCollections.OfType<SiteConquered>().ToList();

    public List<Insurrection> Insurrections => EventCollections.OfType<Insurrection>().ToList();
    public List<Persecution> Persecutions => EventCollections.OfType<Persecution>().ToList();
    public List<Purge> Purges => EventCollections.OfType<Purge>().ToList();
    public List<EntityOverthrownCollection> Coups => EventCollections.OfType<EntityOverthrownCollection>().ToList();

    public List<BeastAttack> BeastAttacks => EventCollections.OfType<BeastAttack>().ToList();
    public List<Abduction> Abductions => EventCollections.OfType<Abduction>().ToList();
    public List<Theft> Thefts => EventCollections.OfType<Theft>().ToList();

    public List<ProcessionCollection> Processions => EventCollections.OfType<ProcessionCollection>().ToList();
    public List<PerformanceCollection> Performances => EventCollections.OfType<PerformanceCollection>().ToList();
    public List<Journey> Journeys => EventCollections.OfType<Journey>().ToList();
    public List<CompetitionCollection> Competitions => EventCollections.OfType<CompetitionCollection>().ToList();
    public List<CeremonyCollection> Ceremonies => EventCollections.OfType<CeremonyCollection>().ToList();
    public List<Occasion> Occasions => EventCollections.OfType<Occasion>().ToList();

    public List<EntityPopulation> EntityPopulations { get; } = [];
    public List<Population> SitePopulations { get; } = [];
    public List<Population> CivilizedPopulations { get; } = [];
    public List<Population> OutdoorPopulations { get; } = [];
    public List<Population> UndergroundPopulations { get; } = [];

    public List<WorldEvent> Events { get; } = [];

    public int Width { get; set; }
    public int Height { get; set; }
    public int CurrentYear { get; set; }
    public int CurrentMonth { get; set; }
    public int CurrentDay { get; set; }

    public List<WorldObject> PlayerRelatedObjects { get; } = [];

    public Dictionary<int, WorldEvent> SpecialEventsById { get; } = [];
    public Dictionary<Location, WorldRegion> WorldGrid { get; } = [];

    public List<CreatureInfo> CreatureInfos { get; } = [];
    private readonly Dictionary<string, CreatureInfo> _creatureInfosById = [];

    public Dictionary<string, List<HistoricalFigure>> Breeds { get; } = [];

    public StringBuilder Log { get; } = new StringBuilder();
    public ParsingErrors ParsingErrors { get; } = new ParsingErrors();

    private readonly Dictionary<(FamilyKind, FamilyInheritance), Dictionary<int, HistoricalFamily>> _familyCache = [];
    public IReadOnlyDictionary<int, HistoricalFamily> GetFamilies(FamilyKind kind = FamilyKind.Dynasty,
        FamilyInheritance? inheritance = null)
    {
        var mode = FamilyAnalysis.ResolveInheritance(kind, inheritance);
        lock (_familyCache)
        {
            if (!_familyCache.TryGetValue((kind, mode), out var families))
                _familyCache[(kind, mode)] = families = FamilyAnalysis.Calculate(this, kind, mode);
            return families;
        }
    }

    public InheritanceRecords? Inheritance { get; private set; }
    private WorldRecordsDto? _cachedWorldRecords;
    private IReadOnlyList<DarkForceDto>? _cachedDarkForces;
    public IReadOnlyList<DarkForceDto> GetOrComputeDarkForces() =>
        _cachedDarkForces ??= DarkForcesAnalysis.Calculate(this);


    public WorldRecordsDto GetOrComputeWorldRecords()
    {
        return _cachedWorldRecords ??= WorldRecordsCalculator.Calculate(this);
    }


    private readonly List<HistoricalFigure> _hFtoHfLinkHFs = [];
    private readonly List<Property> _hFtoHfLinks = [];

    private readonly List<HistoricalFigure> _hFtoEntityLinkHFs = [];
    private readonly List<Property> _hFtoEntityLinks = [];

    private readonly List<HistoricalFigure> _hFtoSiteLinkHFs = [];
    private readonly List<Property> _hFtoSiteLinks = [];

    private readonly List<HistoricalFigure> _reputationHFs = [];
    private readonly List<Property> _reputations = [];

    private readonly List<Entity> _entityEntityLinkEntities = [];// legends_plus.xml
    private readonly List<Property> _entityEntityLinks = [];// legends_plus.xml

    public World()
    {
        MainRaces.Clear();
        Log.Clear();
        ParsingErrors.Clear();
    }

    private void ReadCivilizationEthics(string xmlFile)
    {
        const string suffix = "-legends.xml";
        if (!xmlFile.EndsWith(suffix, StringComparison.OrdinalIgnoreCase)) return;
        string file = xmlFile[..^suffix.Length] + "-civ-ethics.tsv";
        if (!File.Exists(file)) return;
        try
        {
            var rows = File.ReadAllLines(file);
            if (rows.FirstOrDefault() != "entity_id\tethic\tresponse")
            {
                ParsingErrors.Report("Unrecognized civilization ethics file", file);
                return;
            }
            foreach (string row in rows.Skip(1))
            {
                string[] fields = row.Split('\t');
                if (fields.Length == 3 && int.TryParse(fields[0], out int id)
                    && fields[1].Length > 0 && fields[2].Length > 0 && GetEntity(id) is Entity entity)
                {
                    entity.ExportedEthics[fields[1]] = fields[2];
                }
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            ParsingErrors.Report("Could not read civilization ethics", ex.Message);
        }
    }

    public async Task ParseAsync(string xmlFile, string? xmlPlusFile, string? historyFile, string? sitesAndPopulationsFile, string? mapFile)
    {
        Stopwatch sw = new();
        sw.Start();

        XmlParser xmlParser = new(this, xmlFile, xmlPlusFile);
        await xmlParser.ParseAsync();
        // Match the exact Legends export prefix; never auto-load a generic JSON from another world.
        const string legendsSuffix = "-legends.xml";
        if (xmlFile.EndsWith(legendsSuffix, StringComparison.OrdinalIgnoreCase))
        {
            string statsFile = xmlFile[..^legendsSuffix.Length] + "-creature-stats.json";
            if (File.Exists(statsFile))
            {
                try
                {
                    string statsJson = await File.ReadAllTextAsync(statsFile);
                    int imported = CreatureStatsImport.Apply(statsJson, CreatureInfos);
                    Log.AppendLine($"Imported DFHack creature statistics for {imported} races.");
                    try
                    {
                        int profiles = HistoricalEquipmentImport.Apply(statsJson, HistoricalFigures);
                        Log.AppendLine($"Imported {profiles} historical figure equipment profiles.");
                    }
                    catch (System.Text.Json.JsonException ex)
                    {
                        Log.AppendLine($"Equipment profile import skipped: {ex.Message}");
                    }
                    try
                    {
                        var accounts = WealthImport.Apply(statsJson, HistoricalFigures, Entities, id => GetSite(id)?.Name, id => GetEntity(id)?.Name);
                        Log.AppendLine($"Imported {accounts.Personal} personal accounts and {accounts.Entities} raw entity accounts (worldgen-only/unsaved).");
                    }
                    catch (System.Text.Json.JsonException ex)
                    {
                        Log.AppendLine($"Account import skipped: {ex.Message}");
                    }
                    try
                    {
                        Inheritance = InheritanceRecords.Read(statsJson);
                        Log.AppendLine(Inheritance == null ? "Inheritance data not present in sidecar." :
                            $"Imported inheritance: backfill {(Inheritance.Backfill != null ? "applied" : "not applied")}, live {Inheritance.Live?.Mode ?? "not initialized"}.");
                    }
                    catch (System.Text.Json.JsonException ex)
                    {
                        Log.AppendLine($"Inheritance import skipped: {ex.Message}");
                    }
                }
                catch (Exception ex) when (ex is System.Text.Json.JsonException or IOException or UnauthorizedAccessException)
                {
                    Log.AppendLine($"Creature statistics import skipped: {ex.Message}");
                }
            }
            else
            {
                Log.AppendLine($"Creature description sidecar not found: {Path.GetFileName(statsFile)}. Full generated descriptions may be unavailable.");
            }
        }
        int describedRaces = CreatureInfos.Count(race => !string.IsNullOrWhiteSpace(race.Description) ||
            race.CasteStats.Values.Any(caste => !string.IsNullOrWhiteSpace(caste.Description)));
        Log.AppendLine($"Creature races with descriptive prose: {describedRaces} of {CreatureInfos.Count}.");
        ReadCivilizationEthics(xmlFile);
        if (!string.IsNullOrWhiteSpace(historyFile))
        {
            HistoryParser history = new(this, historyFile);
            Log.Append(history.Parse());
        }
        if (!string.IsNullOrWhiteSpace(sitesAndPopulationsFile))
        {
            SitesAndPopulationsParser sitesAndPopulations = new(this, sitesAndPopulationsFile);
            sitesAndPopulations.Parse();
        }

        Formatting.AdjustWorldSizeToPowerOfTwo(this);
        ProcessHFtoEntityLinks();
        ResolveEntityToEntityPopulation();
        ResolveHfToEntityPopulation();
        ResolveStructureProperties();
        ResolveSitePropertyOwners();
        ResolveHonorEntities();
        ResolveMountainPeakToRegionLinks();
        ResolveRegionProperties();
        ResolveArtifactProperties();
        ResolveArtformEventsProperties();
        ResolveEntityIsMainCiv();
        CivilizationEconomyAnalysis.Apply(this);
        ResolveRiverProperties();
        ResolveUndergroundRegionProperties();
        ResolveWorldConstructionProperties();

        // Legends XML does not populate CurrentYear directly. Derive the
        // latest recorded year after events, collections and site ownership
        // histories have all been resolved.
        UpdateCurrentYearFromHistory();

        GenerateCivColors();

        Log.AppendLine(ParsingErrors.Print());

        sw.Stop();
        var minutes = sw.Elapsed.Minutes;
        var seconds = sw.Elapsed.Seconds;
        var milliSeconds = sw.Elapsed.Milliseconds;
        Log.Append("Duration:");
        if (minutes > 0)
        {
            Log.Append(' ').Append(minutes).Append(" mins,");
        }
        Log.Append(' ')
            .Append(seconds)
            .Append(" secs,")
            .Append(' ')
            .AppendFormat("{0:D3}", milliSeconds)
            .AppendLine(" ms");
    }

    public void UpdateCurrentYearFromHistory()
    {
        int latestYear = Math.Max(0, CurrentYear);
        foreach (WorldEvent worldEvent in Events)
        {
            latestYear = Math.Max(latestYear, worldEvent.Year);
        }

        foreach (EventCollection collection in EventCollections)
        {
            latestYear = Math.Max(latestYear, collection.StartYear);
            latestYear = Math.Max(latestYear, collection.EndYear);
        }

        foreach (Site site in Sites)
        {
            foreach (OwnerPeriod period in site.OwnerHistory)
            {
                latestYear = Math.Max(latestYear, period.StartYear);
                latestYear = Math.Max(latestYear, period.EndYear);
            }
        }

        CurrentYear = latestYear;
    }

    private void ResolveEntityIsMainCiv()
    {
        foreach (var theft in Thefts)
        {
            if (theft.Attacker != null)
            {
                if (theft.Attacker.Race == CreatureInfo.Unknown)
                {
                    theft.Attacker.EntityType = EntityType.Civilization;
                    theft.Attacker.IsCiv = true;
                    theft.Attacker.Race = GetCreatureInfo("kobold");
                }
                if (theft.Attacker.SiteHistory.Count == 0)
                {
                    var itemStolenEvent = theft.AllEvents.OfType<ItemStolen>().FirstOrDefault(e => e.ReturnSite != null);
                    if (itemStolenEvent?.ReturnSite != null)
                    {
                        var ownerPeriod = new OwnerPeriod(itemStolenEvent.ReturnSite, theft.Attacker, -1, "ancestral claim");
                        theft.Attacker.AddOwnedSite(ownerPeriod);
                    }
                }
            }
        }
        foreach (var entity in Entities.Where(e => e.EntityType == EntityType.Civilization))
        {
            if (!entity.IsCiv && !string.IsNullOrWhiteSpace(entity.Name))
            {
                entity.IsCiv = true;
            }
            entity.Name = string.IsNullOrWhiteSpace(entity.Name) ? entity.GetTitle() : entity.Name;
        }
    }

    public void AddPlayerRelatedDwarfObjects(WorldObject dwarfObject)
    {
        if (dwarfObject == null)
        {
            return;
        }
        if (PlayerRelatedObjects.Contains(dwarfObject))
        {
            return;
        }
        PlayerRelatedObjects.Add(dwarfObject);
    }

    private void GenerateCivColors()
    {
        // Civilizations are separate political entities, even when they share a race.
        // Also include independent site owners (such as necromancer factions) which
        // have no parent civilization.
        HashSet<Entity> nations = new(Entities.Where(entity => entity.IsCiv));
        foreach (Site site in Sites)
        {
            Entity? ownerNation = site.CurrentOwner?.MapNation;
            if (ownerNation != null)
            {
                nations.Add(ownerNation);
            }

            Entity? origin = site.OriginNation;
            if (origin != null)
            {
                nations.Add(origin);
            }

            foreach (OwnerPeriod period in site.OwnerHistory)
            {
                if (period.Owner?.MapNation is Entity historicalNation)
                {
                    nations.Add(historicalNation);
                }
            }
        }

        // Reuse a fixed palette. Global uniqueness is unnecessary: only nations
        // that control nearby sites need noticeably different map colors.
        // There is no collision-retry loop and the algorithm is bounded.
        const double goldenAngle = 137.50776405003785;
        const int cellSize = 32;
        List<Entity> orderedNations = nations.OrderBy(entity => entity.Id).ToList();
        Dictionary<Entity, HashSet<Entity>> neighbors = orderedNations
            .ToDictionary(entity => entity, _ => new HashSet<Entity>());

        // Spatially group current and original site owners. Multiple sites owned
        // by the same nation in a cell do not increase the work required.
        Dictionary<(int X, int Y), HashSet<Entity>> occupied = [];
        foreach (Site site in Sites)
        {
            if (site.Coordinates.Count == 0)
            {
                continue;
            }

            Location position = site.Coordinates[0];
            var cell = (X: (int)Math.Floor(position.X / (double)cellSize),
                        Y: (int)Math.Floor(position.Y / (double)cellSize));
            if (!occupied.TryGetValue(cell, out HashSet<Entity>? owners))
            {
                owners = [];
                occupied.Add(cell, owners);
            }

            Entity? currentNation = site.CurrentOwner?.MapNation;
            if (currentNation != null && neighbors.ContainsKey(currentNation))
            {
                owners.Add(currentNation);
            }

            Entity? originalNation = site.OriginNation;
            if (originalNation != null && neighbors.ContainsKey(originalNation))
            {
                owners.Add(originalNation);
            }

            foreach (OwnerPeriod period in site.OwnerHistory)
            {
                Entity? historicalNation = period.Owner?.MapNation;
                if (historicalNation != null && neighbors.ContainsKey(historicalNation))
                {
                    owners.Add(historicalNation);
                }
            }
        }

        // Adjacent cells count as local neighbors. All loops have fixed bounds;
        // distant nations are free to reuse identical palette entries.
        foreach (var (cell, owners) in occupied)
        {
            for (int dx = -1; dx <= 1; dx++)
            {
                for (int dy = -1; dy <= 1; dy++)
                {
                    if (!occupied.TryGetValue((cell.X + dx, cell.Y + dy),
                        out HashSet<Entity>? otherOwners))
                    {
                        continue;
                    }

                    foreach (Entity owner in owners)
                    {
                        foreach (Entity other in otherOwners)
                        {
                            if (owner != other)
                            {
                                neighbors[owner].Add(other);
                                neighbors[other].Add(owner);
                            }
                        }
                    }
                }
            }
        }

        const int paletteSize = 24;
        Color[] palette = Enumerable.Range(0, paletteSize)
            .Select(i => Color.FromArgb(176, Formatting.HsvToColor(
                (i * goldenAngle) % 360,
                i % 2 == 0 ? 0.82 : 0.68,
                i % 4 < 2 ? 0.97 : 0.76)))
            .ToArray();

        Dictionary<Entity, Color> assigned = [];
        foreach (Entity nation in orderedNations
                     .OrderByDescending(entity => neighbors[entity].Count)
                     .ThenBy(entity => entity.Id))
        {
            List<Color> nearbyColors = neighbors[nation]
                .Where(assigned.ContainsKey)
                .Select(entity => assigned[entity])
                .ToList();

            int preferred = (int)((uint)nation.Id % (uint)paletteSize);
            int bestIndex = preferred;
            int bestDistance = -1;
            for (int offset = 0; offset < paletteSize; offset++)
            {
                int candidateIndex = (preferred + offset) % paletteSize;
                Color candidate = palette[candidateIndex];
                int minDistance = nearbyColors.Count == 0 ? int.MaxValue : nearbyColors.Min(color =>
                    (candidate.R - color.R) * (candidate.R - color.R) +
                    (candidate.G - color.G) * (candidate.G - color.G) +
                    (candidate.B - color.B) * (candidate.B - color.B));

                if (minDistance > bestDistance)
                {
                    bestDistance = minDistance;
                    bestIndex = candidateIndex;
                }
            }

            Color selected = palette[bestIndex];
            nation.LineColor = selected;
            assigned.Add(nation, selected);
        }

        // Keep the race palette for race-based charts, independently of nation colors.
        List<CreatureInfo> races = Entities.Where(entity => entity.IsCiv)
            .Select(entity => entity.Race).Distinct()
            .OrderBy(race => race.NamePlural).ToList();
        for (int i = 0; i < races.Count; i++)
        {
            MainRaces.TryAdd(races[i], Formatting.HsvToColor((i * goldenAngle) % 360, 0.65, 0.95));
        }

        // Subsidiaries of an independent faction (such as a necromancer's
        // separate holdings) share that faction's color too.
        foreach (Entity entity in Entities)
        {
            if (!nations.Contains(entity))
            {
                entity.LineColor = entity.MapNation.LineColor;
            }
        }

        foreach (var collection in EventCollections.OfType<IHasComplexSubtype>())
        {
            collection.GenerateComplexSubType();
        }
    }

    #region GetWorldItemsFunctions

    public WorldRegion? GetRegion(int id)
    {
        return Regions.GetLegendsObject(id);
    }
    public UndergroundRegion? GetUndergroundRegion(int id)
    {
        return UndergroundRegions.GetLegendsObject(id);
    }
    public HistoricalFigure? GetHistoricalFigure(int id)
    {
        return HistoricalFigures.GetLegendsObject(id);
    }
    public Entity? GetEntity(int id)
    {
        return Entities.GetLegendsObject(id);
    }

    public Artifact? GetArtifact(int id)
    {
        return Artifacts.GetLegendsObject(id);
    }
    public PoeticForm? GetPoeticForm(int id)
    {
        return PoeticForms.GetLegendsObject(id);
    }
    public MusicalForm? GetMusicalForm(int id)
    {
        return MusicalForms.GetLegendsObject(id);
    }
    public DanceForm? GetDanceForm(int id)
    {
        return DanceForms.GetLegendsObject(id);
    }
    public WrittenContent? GetWrittenContent(int id)
    {
        return WrittenContents.GetLegendsObject(id);
    }
    public Landmass? GetLandmass(int id)
    {
        return Landmasses.GetLegendsObject(id);
    }
    public River? GetRiver(int id)
    {
        return Rivers.GetLegendsObject(id);
    }
    public MountainPeak? GetMountainPeak(int id)
    {
        return MountainPeaks.GetLegendsObject(id);
    }

    public EntityPopulation? GetEntityPopulation(int id)
    {
        return EntityPopulations.GetLegendsObject(id);
    }

    public Structure? GetStructure(int id)
    {
        return Structures.GetLegendsObject(id);
    }

    public T? GetEventCollection<T>(int id) where T : EventCollection => GetEventCollection(id) as T;

    public EventCollection? GetEventCollection(int id)
    {
        return EventCollections.GetLegendsObject(id);
    }

    public WorldEvent? GetEvent(int id)
    {
        return Events.GetLegendsObject(id);
    }

    public Site? GetSite(int id)
    {
        // Sites start with id = 1 in xml instead of 0 like every other object
        if (id <= 0)
        {
            return null;
        }

        return id <= Sites.Count && Sites[id - 1].Id == id ? Sites[id - 1] : Sites.GetLegendsObject(id);
    }

    public WorldConstruction? GetWorldConstruction(int id)
    {
        // WorldConstructions start with id = 1 in xml instead of 0 like every other object
        if (id <= 0)
        {
            return null;
        }

        return id <= WorldConstructions.Count && WorldConstructions[id - 1].Id == id
            ? WorldConstructions[id - 1]
            : WorldConstructions.GetLegendsObject(id);
    }

    public Era? GetEra(int id)
    {
        return Eras.GetLegendsObject(id);
    }

    public CreatureInfo GetCreatureInfo(string id)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            return CreatureInfo.Unknown;
        }

        if (_creatureInfosById.ContainsKey(id.ToLower()))
        {
            return _creatureInfosById[id.ToLower()];
        }
        var creatureInfo = CreatureInfos.Find(ci =>
            ci.Id.Equals(id, StringComparison.InvariantCultureIgnoreCase) ||
            ci.NameSingular.Equals(id, StringComparison.InvariantCultureIgnoreCase) ||
            ci.NamePlural.Equals(id, StringComparison.InvariantCultureIgnoreCase));
        return creatureInfo ?? AddCreatureInfo(id);
    }

    private CreatureInfo AddCreatureInfo(string id)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            return CreatureInfo.Unknown;
        }
        CreatureInfo creatureInfo = new(id);
        CreatureInfos.Add(creatureInfo);
        _creatureInfosById[id.ToLower()] = creatureInfo;
        return creatureInfo;
    }

    public void AddCreatureInfo(CreatureInfo creatureInfo)
    {
        CreatureInfos.Add(creatureInfo);
        _creatureInfosById[creatureInfo.Id.ToLower()] = creatureInfo;
    }

    #endregion GetWorldItemsFunctions

    #region AfterXMLSectionProcessing

    public void AddHFtoHfLink(HistoricalFigure hf, Property link)
    {
        _hFtoHfLinkHFs.Add(hf);
        _hFtoHfLinks.Add(link);
    }

    public void ProcessHFtoHfLinks()
    {
        for (int i = 0; i < _hFtoHfLinks.Count; i++)
        {
            Property link = _hFtoHfLinks[i];
            if (link.SubProperties != null)
            {
                HistoricalFigure hf = _hFtoHfLinkHFs[i];
                HistoricalFigureLink relation = new(link.SubProperties, this);
                hf.RelatedHistoricalFigures.Add(relation);
                if (relation.Type == HistoricalFigureLinkType.Deity)
                {
                    relation.HistoricalFigure.AddWorshipper(hf, relation.Strength);
                }
            }
        }

        _hFtoHfLinkHFs.Clear();
        _hFtoHfLinks.Clear();
    }

    public void AddHFtoEntityLink(HistoricalFigure hf, Property link)
    {
        _hFtoEntityLinkHFs.Add(hf);
        _hFtoEntityLinks.Add(link);
    }

    public void ProcessHFtoEntityLinks()
    {
        for (int i = 0; i < _hFtoEntityLinks.Count; i++)
        {
            Property link = _hFtoEntityLinks[i];
            if (link.SubProperties == null)
            {
                continue;
            }
            HistoricalFigure hf = _hFtoEntityLinkHFs[i];
            EntityLink relatedEntity = new(link.SubProperties, this);
            if (relatedEntity.Entity != null)
            {
                if (relatedEntity.Type != EntityLinkType.Enemy || relatedEntity.Type == EntityLinkType.Enemy && relatedEntity.Entity.IsCiv)
                {
                    hf.RelatedEntities.Add(relatedEntity);
                }
                if (relatedEntity.Entity.IsCiv &&
                    relatedEntity.Entity.Race == CreatureInfo.Unknown &&
                    relatedEntity.Type == EntityLinkType.Position &&
                    !hf.Race.NamePlural.StartsWith("demon", StringComparison.InvariantCultureIgnoreCase))
                {
                    relatedEntity.Entity.Race = hf.Race;
                }
            }
        }

        _hFtoEntityLinkHFs.Clear();
        _hFtoEntityLinks.Clear();
    }

    public void AddHFtoSiteLink(HistoricalFigure hf, Property link)
    {
        _hFtoSiteLinkHFs.Add(hf);
        _hFtoSiteLinks.Add(link);
    }

    public void ProcessHFtoSiteLinks()
    {
        for (int i = 0; i < _hFtoSiteLinks.Count; i++)
        {
            Property link = _hFtoSiteLinks[i];
            if (link.SubProperties == null)
            {
                continue;
            }
            HistoricalFigure hf = _hFtoSiteLinkHFs[i];
            SiteLink hfToSiteLink = new(link.SubProperties, this);
            hf.RelatedSites.Add(hfToSiteLink);
            hfToSiteLink.Site?.RelatedHistoricalFigures.Add(hf);
        }

        _hFtoSiteLinkHFs.Clear();
        _hFtoSiteLinks.Clear();
    }

    public void AddEntityEntityLink(Entity entity, Property property)
    {
        _entityEntityLinkEntities.Add(entity);
        _entityEntityLinks.Add(property);
    }

    public void ProcessEntityEntityLinks()
    {
        for (int i = 0; i < _entityEntityLinkEntities.Count; i++)
        {
            Property link = _entityEntityLinks[i];
            if (link.SubProperties == null)
            {
                continue;
            }
            Entity entity = _entityEntityLinkEntities[i];
            link.Known = true;
            var entityEntityLink = new EntityEntityLink(link.SubProperties, this);
            if (entityEntityLink.Type == EntityEntityLinkType.Parent)
            {
                entity.Parent = entityEntityLink.Target;
            }
            entity.EntityEntityLinks.Add(entityEntityLink);
        }
    }

    public void AddReputation(HistoricalFigure hf, Property link)
    {
        _reputationHFs.Add(hf);
        _reputations.Add(link);
    }

    public void ProcessReputations()
    {
        for (int i = 0; i < _reputations.Count; i++)
        {
            Property link = _reputations[i];
            if (link.SubProperties == null)
            {
                continue;
            }
            HistoricalFigure hf = _reputationHFs[i];
            EntityReputation entityReputation = new(link.SubProperties, this);
            hf.Reputations.Add(entityReputation);
        }

        _reputationHFs.Clear();
        _reputations.Clear();
    }

    private void ResolveStructureProperties()
    {
        foreach (Structure structure in Structures)
        {
            structure.Resolve(this);
        }
    }

    private void ResolveSitePropertyOwners()
    {
        foreach (var site in Sites)
        {
            if (site.SiteProperties.Count > 0)
            {
                foreach (SiteProperty siteProperty in site.SiteProperties)
                {
                    siteProperty.Resolve(this);
                }
            }
        }
    }

    private void ResolveHonorEntities()
    {
        foreach (var historicalFigure in HistoricalFigures.Where(hf => hf.HonorEntity != null))
        {
            historicalFigure.HonorEntity?.Resolve(this, historicalFigure);
        }
    }

    private void ResolveArtifactProperties()
    {
        foreach (var artifact in Artifacts)
        {
            artifact.Resolve(this);
        }
    }

    private void ResolveRegionProperties()
    {
        foreach (var region in Regions)
        {
            region.Resolve(this);
        }
    }

    private void ResolveWorldConstructionProperties()
    {
        var uregionLocationMap = new Dictionary<Location, List<UndergroundRegion>>();
        foreach (var uregion in UndergroundRegions)
        {
            foreach (var coord in uregion.Coordinates)
            {
                if (!uregionLocationMap.TryGetValue(coord, out var list))
                {
                    list = [];
                    uregionLocationMap[coord] = list;
                }
                list.Add(uregion);
            }
        }

        foreach (var construction in WorldConstructions)
        {
            var regionSet = new HashSet<WorldRegion>();
            var uregionSet = new HashSet<UndergroundRegion>();

            foreach (var coord in construction.Coordinates)
            {
                if (WorldGrid.TryGetValue(coord, out var region) && region != null)
                {
                    regionSet.Add(region);
                    if (!region.Constructions.Contains(construction))
                    {
                        region.Constructions.Add(construction);
                    }
                }
                if (uregionLocationMap.TryGetValue(coord, out var ulist))
                {
                    foreach (var ureg in ulist)
                    {
                        uregionSet.Add(ureg);
                    }
                }
            }

            var effectiveType = construction.WorldConstructionType;
            if ((effectiveType == WorldConstructionType.Unknown || effectiveType == WorldConstructionType.Bridge) && construction.MasterConstruction != null)
            {
                if (construction.MasterConstruction.WorldConstructionType != WorldConstructionType.Unknown)
                {
                    effectiveType = construction.MasterConstruction.WorldConstructionType;
                }
            }

            if (effectiveType == WorldConstructionType.Road)
            {
                construction.Regions = [.. regionSet.OrderBy(r => r.Name)];
                construction.UndergroundRegions = [];
            }
            else if (effectiveType == WorldConstructionType.Tunnel)
            {
                construction.Regions = [];
                construction.UndergroundRegions = [.. uregionSet.OrderBy(u => u.Name)];
            }
            else if (effectiveType == WorldConstructionType.Bridge)
            {
                var masterType = construction.MasterConstruction?.WorldConstructionType;
                if (masterType == WorldConstructionType.Road)
                {
                    construction.Regions = [.. regionSet.OrderBy(r => r.Name)];
                    construction.UndergroundRegions = [];
                }
                else if (masterType == WorldConstructionType.Tunnel)
                {
                    construction.Regions = [];
                    construction.UndergroundRegions = [.. uregionSet.OrderBy(u => u.Name)];
                }
                else
                {
                    if (regionSet.Count > 0)
                    {
                        construction.Regions = [.. regionSet.OrderBy(r => r.Name)];
                        construction.UndergroundRegions = [];
                    }
                    else
                    {
                        construction.Regions = [];
                        construction.UndergroundRegions = [.. uregionSet.OrderBy(u => u.Name)];
                    }
                }
            }
            else
            {
                construction.Regions = [.. regionSet.OrderBy(r => r.Name)];
                construction.UndergroundRegions = [.. uregionSet.OrderBy(u => u.Name)];
            }
        }
    }

    private void ResolveUndergroundRegionProperties()
    {
        var siteLocationMap = new Dictionary<Location, List<Site>>();
        foreach (var site in Sites)
        {
            foreach (var coord in site.Coordinates)
            {
                if (!siteLocationMap.TryGetValue(coord, out var siteList))
                {
                    siteList = [];
                    siteLocationMap[coord] = siteList;
                }
                siteList.Add(site);
            }
        }

        foreach (var uregion in UndergroundRegions)
        {
            var regionSet = new HashSet<WorldRegion>();
            var siteSet = new HashSet<Site>();
            foreach (var coord in uregion.Coordinates)
            {
                if (WorldGrid.TryGetValue(coord, out var region) && region != null)
                {
                    regionSet.Add(region);
                }
                if (siteLocationMap.TryGetValue(coord, out var siteList))
                {
                    foreach (var site in siteList)
                    {
                        siteSet.Add(site);
                    }
                }
            }
            uregion.Regions = [.. regionSet.OrderBy(r => r.Name)];
            uregion.Sites = [.. siteSet.OrderBy(s => s.Name)];
        }
    }

    private void ResolveRiverProperties()
    {
        var siteLocationMap = new Dictionary<(int X, int Y), List<Site>>();
        foreach (var site in Sites)
        {
            var siteLocs = new HashSet<(int X, int Y)>();
            foreach (var coord in site.Coordinates)
            {
                siteLocs.Add((coord.X, coord.Y));
            }
            if (site.Rectangle.Width > 0 && site.Rectangle.Height > 0)
            {
                int maxX = site.Rectangle.X + site.Rectangle.Width;
                int maxY = site.Rectangle.Y + site.Rectangle.Height;
                for (int x = site.Rectangle.X; x <= maxX; x++)
                {
                    for (int y = site.Rectangle.Y; y <= maxY; y++)
                    {
                        siteLocs.Add((x, y));
                    }
                }
            }
            foreach (var loc in siteLocs)
            {
                if (!siteLocationMap.TryGetValue(loc, out var siteList))
                {
                    siteList = [];
                    siteLocationMap[loc] = siteList;
                }
                siteList.Add(site);
            }
        }

        var constructionLocationMap = new Dictionary<(int X, int Y), List<WorldConstruction>>();
        foreach (var construction in WorldConstructions)
        {
            foreach (var coord in construction.Coordinates)
            {
                var loc = (coord.X, coord.Y);
                if (!constructionLocationMap.TryGetValue(loc, out var constrList))
                {
                    constrList = [];
                    constructionLocationMap[loc] = constrList;
                }
                constrList.Add(construction);
                if (construction.MasterConstruction != null && !constrList.Contains(construction.MasterConstruction))
                {
                    constrList.Add(construction.MasterConstruction);
                }
            }
        }

        foreach (var river in Rivers)
        {
            var regionList = new List<WorldRegion>();
            var siteList = new List<Site>();
            var constructionList = new List<WorldConstruction>();

            foreach (var coord in river.Coordinates)
            {
                if (WorldGrid.TryGetValue(coord, out var region))
                {
                    if (!regionList.Contains(region))
                    {
                        regionList.Add(region);
                    }
                    if (!region.Rivers.Contains(river))
                    {
                        region.Rivers.Add(river);
                    }
                }

                if (siteLocationMap.TryGetValue((coord.X, coord.Y), out var sitesAtLoc))
                {
                    foreach (var site in sitesAtLoc)
                    {
                        if (!siteList.Contains(site))
                        {
                            siteList.Add(site);
                        }
                        if (!site.Rivers.Contains(river))
                        {
                            site.Rivers.Add(river);
                        }
                    }
                }

                if (constructionLocationMap.TryGetValue((coord.X, coord.Y), out var constrsAtLoc))
                {
                    foreach (var constr in constrsAtLoc)
                    {
                        if (!constructionList.Contains(constr))
                        {
                            constructionList.Add(constr);
                        }
                        if (!constr.Rivers.Contains(river))
                        {
                            constr.Rivers.Add(river);
                        }
                    }
                }
            }

            river.Regions = regionList;
            river.Sites = siteList;
            river.Constructions = constructionList;
        }
    }

    private void ResolveArtformEventsProperties()
    {
        foreach (var formCreated in Events.OfType<DanceFormCreated>())
        {
            if (int.TryParse(formCreated.FormId, out var id))
            {
                formCreated.ArtForm = GetDanceForm(id);
                formCreated.ArtForm?.AddEvent(formCreated);
            }
        }
        foreach (var formCreated in Events.OfType<MusicalFormCreated>())
        {
            if (int.TryParse(formCreated.FormId, out var id))
            {
                formCreated.ArtForm = GetMusicalForm(id);
                formCreated.ArtForm?.AddEvent(formCreated);
            }
        }
        foreach (var formCreated in Events.OfType<PoeticFormCreated>())
        {
            if (int.TryParse(formCreated.FormId, out var id))
            {
                formCreated.ArtForm = GetPoeticForm(id);
                formCreated.ArtForm?.AddEvent(formCreated);
            }
        }
        foreach (var occasionEvent in Events.OfType<OccasionEvent>())
        {
            occasionEvent.ResolveArtForm();
        }
        foreach (var writtenContentComposed in Events.OfType<WrittenContentComposed>())
        {
            if (int.TryParse(writtenContentComposed.WrittenContentId, out var id))
            {
                writtenContentComposed.WrittenContent = GetWrittenContent(id);
                writtenContentComposed.WrittenContent?.AddEvent(writtenContentComposed);
            }
        }
    }

    private void ResolveMountainPeakToRegionLinks()
    {
        foreach (MountainPeak peak in MountainPeaks)
        {
            if (peak.Coordinates.Count == 0) continue;
            foreach (WorldRegion region in Regions)
            {
                if (region.Coordinates.Contains(peak.Coordinates[0]))
                {
                    peak.Region = region;
                    region.MountainPeaks.Add(peak);
                    break;
                }
            }
        }

        int totalPeaks = MountainPeaks.Count;
        var sortedPeaks = MountainPeaks.OrderByDescending(p => p.Height).ThenBy(p => p.Id).ToList();
        for (int i = 0; i < sortedPeaks.Count; i++)
        {
            sortedPeaks[i].WorldRank = i + 1;
            sortedPeaks[i].TotalPeaksInWorld = totalPeaks;
        }

        foreach (WorldRegion region in Regions)
        {
            if (region.MountainPeaks.Count > 0)
            {
                var regionSorted = region.MountainPeaks.OrderByDescending(p => p.Height).ThenBy(p => p.Id).ToList();
                for (int i = 0; i < regionSorted.Count; i++)
                {
                    regionSorted[i].RegionalRank = i + 1;
                }
            }
        }
    }

    private void ResolveEntityToEntityPopulation()
    {
        foreach (var entityPopulation in EntityPopulations)
        {
            Entity? civ = GetEntity(entityPopulation.EntityId);
            if (civ != null)
            {
                civ.EntityPopulation = entityPopulation;
                civ.EntityType = EntityType.Civilization;
                civ.Race = entityPopulation.Race;
                entityPopulation.Entity = civ;
            }
        }
    }

    private void ResolveHfToEntityPopulation()
    {
        foreach (HistoricalFigure historicalFigure in HistoricalFigures.Where(hf => hf.EntityPopulationId != -1))
        {
            historicalFigure.EntityPopulation = GetEntityPopulation(historicalFigure.EntityPopulationId);
            if (historicalFigure.EntityPopulation != null)
            {
                historicalFigure.EntityPopulation.Members.Add(historicalFigure);
            }
        }
    }

    #endregion AfterXMLSectionProcessing

    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    private void Dispose(bool disposing)
    {
        if (disposing)
        {
            Clear();
        }
    }

    public void Clear()
    {
        Name = string.Empty;
        AlternativeName = string.Empty;

        Regions.Clear();
        UndergroundRegions.Clear();
        Landmasses.Clear();
        MountainPeaks.Clear();
        Identities.Clear();
        Rivers.Clear();
        Sites.Clear();
        HistoricalFigures.Clear();
        Entities.Clear();
        Wars.Clear();
        Battles.Clear();
        BeastAttacks.Clear();
        Eras.Clear();
        Artifacts.Clear();
        WorldConstructions.Clear();
        PoeticForms.Clear();
        MusicalForms.Clear();
        DanceForms.Clear();
        WrittenContents.Clear();
        Structures.Clear();
        Events.Clear();
        EventCollections.Clear();
        EntityPopulations.Clear();
        SitePopulations.Clear();
        CivilizedPopulations.Clear();
        OutdoorPopulations.Clear();
        UndergroundPopulations.Clear();

        Width = 0;
        Height = 0;
        PlayerRelatedObjects.Clear();

        SpecialEventsById.Clear();
        CreatureInfos.Clear();
        _creatureInfosById.Clear();

        Breeds.Clear();

        _hFtoHfLinkHFs.Clear();
        _hFtoHfLinks.Clear();

        _hFtoEntityLinkHFs.Clear();
        _hFtoEntityLinks.Clear();

        _hFtoSiteLinkHFs.Clear();
        _hFtoSiteLinks.Clear();

        _reputationHFs.Clear();
        _reputations.Clear();

        _entityEntityLinkEntities.Clear();
        _entityEntityLinks.Clear();

        MainRaces.Clear();
        Log.Clear();
        ParsingErrors.Clear();
        lock (_familyCache) _familyCache.Clear();
        Inheritance = null;
        _cachedWorldRecords = null;
        _cachedDarkForces = null;
    }
}
