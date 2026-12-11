using LegendsViewer.Backend.Legends.Interfaces;
using LegendsViewer.Backend.Contracts;
using LegendsViewer.Backend.Legends.EventCollections;
using LegendsViewer.Backend.Legends.Events;
using LegendsViewer.Backend.Legends.Parser;
using System.Text.Json.Serialization;

namespace LegendsViewer.Backend.Legends;

public abstract class WorldObject : DwarfObject
{
    public string Icon { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public virtual string Type { get; set; } = string.Empty;
    public virtual string Subtype { get; set; } = string.Empty;

    public int PreviousId { get; set; }
    public int NextId { get; set; }

    [JsonIgnore]
    public List<WorldEvent> Events { get; set; } = [];

    [JsonIgnore]
    public List<EventCollection> EventCollections { get; set; } = [];

    [JsonIgnore]
    public IWorld? World { get; }

    // The event table, count and charts must all use the same event source.
    [JsonIgnore]
    public virtual IReadOnlyList<WorldEvent> DisplayEvents => Events;

    public int EventCount => DisplayEvents.Count;
    public int EventCollectionCount => EventCollections.Count;

    protected WorldObject()
    {
        Id = -1;
    }

    protected WorldObject(IWorld world) : this()
    {
        World = world;
    }

    protected WorldObject(List<Property> properties, IWorld world) : this(world)
    {
        foreach (Property property in properties)
        {
            switch (property.Name)
            {
                case "id": Id = Convert.ToInt32(property.Value); break;
            }
        }
    }

    public override string ToLink(bool link = true, DwarfObject? pov = null, WorldEvent? worldEvent = null)
    {
        return "";
    }

    public virtual bool MatchesFilterCriteria(WorldObjectFilterDto filter)
    {
        if (string.IsNullOrWhiteSpace(filter.SearchTerm))
        {
            return true;
        }

        if (Name.Contains(filter.SearchTerm, StringComparison.InvariantCultureIgnoreCase))
        {
            return true;
        }

        if (Type?.Contains(filter.SearchTerm, StringComparison.InvariantCultureIgnoreCase) == true)
        {
            return true;
        }

        if (Subtype?.Contains(filter.SearchTerm, StringComparison.InvariantCultureIgnoreCase) == true)
        {
            return true;
        }

        return false;
    }
}

