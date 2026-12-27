using System.Collections.Generic;

namespace TwitchChat.Overlay;

internal class SnapshotDto
{
	public string Channel { get; set; }
	public List<PawnDto> Pawns { get; set; } = new List<PawnDto>();
}

internal class PawnDto
{
	public int Id { get; set; }
	public string Login { get; set; }
	public string Uid { get; set; }
	public string Display { get; set; }
	public string Portrait { get; set; }
	public string Name { get; set; }
	public string Kind { get; set; }
	public string Species { get; set; }
	public string Gender { get; set; }
	public int AgeBio { get; set; }
	public int AgeChrono { get; set; }
	public bool Dead { get; set; }
	public bool Downed { get; set; }
	public bool Mine { get; set; }
	public string Job { get; set; }
	public HealthDto Health { get; set; }
	public List<NeedDto> Needs { get; set; }
	public GearDto Gear { get; set; }
	public List<RecordDto> Records { get; set; }
	public List<SkillDto> Skills { get; set; }
	public BioDto Bio { get; set; }
	public List<TrainingDto> Training { get; set; }
	public SocialDto Social { get; set; }
	public List<ThoughtDto> Thoughts { get; set; }
}

internal class BioDto
{
	public string Childhood { get; set; }
	public string Adulthood { get; set; }
	public string Incapable { get; set; }
	public string Xenotype { get; set; }
	public string Ideo { get; set; }
	public List<string> Traits { get; set; }
}

internal class SkillDto
{
	public string Name { get; set; }
	public int Level { get; set; }
	public string Passion { get; set; }
}

internal class HealthDto
{
	public float Summary { get; set; }
	public float Pain { get; set; }
	public float Bleeding { get; set; }
	public List<CapacityDto> Capacities { get; set; }
	public List<HediffDto> Hediffs { get; set; }
}

internal class CapacityDto
{
	public string Name { get; set; }
	public float Level { get; set; }
}

internal class HediffDto
{
	public string Label { get; set; }
	public string Part { get; set; }
	public float Severity { get; set; }
}

internal class NeedDto
{
	public string Name { get; set; }
	public float Level { get; set; }
}

internal class GearDto
{
	public string Weapon { get; set; }
	public List<ApparelDto> Apparel { get; set; }
	public List<ItemDto> Inventory { get; set; }
	public float ArmorSharp { get; set; }
	public float ArmorBlunt { get; set; }
	public float ArmorHeat { get; set; }
	public float ComfyTempMin { get; set; }
	public float ComfyTempMax { get; set; }
	public float MassCarried { get; set; }
	public float MassCapacity { get; set; }
}

internal class ApparelDto
{
	public string Label { get; set; }
	public string Quality { get; set; }
	public float Hp { get; set; }
}

internal class ItemDto
{
	public string Label { get; set; }
	public int Count { get; set; }
}

internal class SocialDto
{
	public List<RelationDto> Relations { get; set; }
	public string Master { get; set; }
}

internal class RelationDto
{
	public string Relation { get; set; }
	public string Other { get; set; }
	public int Opinion { get; set; }
}

internal class RecordDto
{
	public string Name { get; set; }
	public float Value { get; set; }
}

internal class ThoughtDto
{
	public string Label { get; set; }
	public int Offset { get; set; }
}

internal class TrainingDto
{
	public string Name { get; set; }
	public bool Learned { get; set; }
	public bool Wanted { get; set; }
}
