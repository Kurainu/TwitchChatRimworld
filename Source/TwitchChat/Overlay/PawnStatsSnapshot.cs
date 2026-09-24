using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
using RimWorld;
using TwitchChat.Chat;
using TwitchChat.Naming;
using Verse;

namespace TwitchChat.Overlay;

internal static class PawnStatsSnapshot
{
	private static readonly JsonSerializerSettings JsonSettings = new JsonSerializerSettings
	{
		ContractResolver = new CamelCasePropertyNamesContractResolver(),
		NullValueHandling = NullValueHandling.Ignore,
	};

	public static string BuildJson() => JsonConvert.SerializeObject(Build(), JsonSettings);

	public static SnapshotDto Build()
	{
		var snap = new SnapshotDto
		{
			Channel = TwitchClient.CurrentChannel ?? "",
		};

		TwitchLinks store = TwitchLinks.Instance;
		if (store == null) return snap;

		foreach (Pawn pawn in store.LinkedPawns.ToList())
		{
			if (pawn == null) continue;
			try
			{
				string login = store.LoginFor(pawn);
				string uid = store.UserIdFor(pawn);
				if (string.IsNullOrEmpty(uid)) uid = ChatterPool.UserIdFor(login);
				snap.Pawns.Add(Describe(pawn, login, uid));
			}
			catch (Exception ex)
			{
				Log.Warning($"[Twitch Chat] snapshot failed for {pawn.LabelShortCap}: {ex}");
			}
		}

		return snap;
	}

	private static PawnDto Describe(Pawn pawn, string login, string uid)
	{
		var p = new PawnDto
		{
			Id = pawn.thingIDNumber,
			Login = login ?? "",
			Uid = uid,
			Display = ChatterPool.DisplayFor(login),
			Portrait = PortraitService.Capture(pawn),
			Name = pawn.LabelShortCap,
			Kind = Kind(pawn),
			Species = pawn.def.label,
			Gender = pawn.gender.GetLabel(),
			AgeBio = pawn.ageTracker.AgeBiologicalYears,
			AgeChrono = pawn.ageTracker.AgeChronologicalYears,
			Dead = pawn.Dead,
			Downed = pawn.Downed,
			Mine = pawn.Faction == Faction.OfPlayer,
			Job = CurrentJob(pawn),
			Health = Health(pawn),
			Needs = Needs(pawn),
			Gear = Gear(pawn),
			Records = Records(pawn),
		};

		if (pawn.skills != null) p.Skills = Skills(pawn);
		if (pawn.story != null) p.Bio = Bio(pawn);
		if (pawn.training != null) p.Training = Training(pawn);
		if (pawn.relations != null) p.Social = Social(pawn);
		if (pawn.needs?.mood != null) p.Thoughts = MoodThoughts(pawn);

		return p;
	}

	private static string Kind(Pawn pawn)
	{
		if (pawn.RaceProps.Animal) return "animal";
		if (pawn.RaceProps.IsMechanoid) return "mech";
		return "humanlike";
	}

	private static string CurrentJob(Pawn pawn)
	{
		// GetReport can throw from a mod's job driver mid-tick; fall back to the plain job label
		try { return pawn.jobs?.curDriver?.GetReport()?.CapitalizeFirst() ?? pawn.CurJobDef?.label ?? ""; }
		catch { return pawn.CurJobDef?.label ?? ""; }
	}

	private static BioDto Bio(Pawn pawn) => new BioDto
	{
		Childhood = pawn.story.Childhood?.title ?? "",
		Adulthood = pawn.story.Adulthood?.title ?? "",
		Incapable = pawn.CombinedDisabledWorkTags.ToString(),
		Xenotype = pawn.genes?.Xenotype?.label ?? "",
		Ideo = pawn.Ideo?.name ?? "",
		Traits = pawn.story.traits.allTraits.Select(t => t.LabelCap.ToString()).ToList(),
	};

	private static List<SkillDto> Skills(Pawn pawn)
	{
		var list = new List<SkillDto>();
		foreach (SkillRecord s in pawn.skills.skills)
		{
			int level = s.Level;
			if (s.TotallyDisabled) level = -1;
			list.Add(new SkillDto { Name = s.def.label, Level = level, Passion = s.passion.ToString() });
		}
		return list;
	}

	private static HealthDto Health(Pawn pawn) => new HealthDto
	{
		Summary = pawn.health.summaryHealth.SummaryHealthPercent,
		Pain = pawn.health.hediffSet.PainTotal,
		Bleeding = pawn.health.hediffSet.BleedRateTotal,
		Capacities = Capacities(pawn),
		Hediffs = pawn.health.hediffSet.hediffs.Select(hd => new HediffDto
		{
			Label = hd.LabelCap,
			Part = hd.Part?.LabelCap.ToString() ?? "whole body",
			Severity = hd.Severity,
		}).ToList(),
	};

	private static List<CapacityDto> Capacities(Pawn pawn) => DefDatabase<PawnCapacityDef>.AllDefsListForReading
		.Where(cap => ShowCapacity(pawn, cap))
		.Select(cap => new CapacityDto
		{
			Name = cap.GetLabelFor(pawn).CapitalizeFirst(),
			Level = pawn.health.capacities.GetLevel(cap),
		}).ToList();

	private static bool ShowCapacity(Pawn pawn, PawnCapacityDef cap)
	{
		if (pawn.RaceProps.Animal) return cap.showOnAnimals;
		if (pawn.RaceProps.IsMechanoid) return cap.showOnMechanoids;
		return cap.showOnHumanlikes;
	}

	private static List<NeedDto> Needs(Pawn pawn) =>
		pawn.needs?.AllNeeds?.Select(n => new NeedDto { Name = n.LabelCap, Level = n.CurLevelPercentage }).ToList()
		?? new List<NeedDto>();

	private static GearDto Gear(Pawn pawn)
	{
		var g = new GearDto
		{
			ArmorSharp = pawn.GetStatValue(StatDefOf.ArmorRating_Sharp),
			ArmorBlunt = pawn.GetStatValue(StatDefOf.ArmorRating_Blunt),
			ArmorHeat = pawn.GetStatValue(StatDefOf.ArmorRating_Heat),
			ComfyTempMin = pawn.GetStatValue(StatDefOf.ComfyTemperatureMin),
			ComfyTempMax = pawn.GetStatValue(StatDefOf.ComfyTemperatureMax),
			MassCarried = MassUtility.GearAndInventoryMass(pawn),
			MassCapacity = MassUtility.Capacity(pawn),
		};

		if (pawn.equipment?.Primary != null) g.Weapon = pawn.equipment.Primary.LabelCap;
		if (pawn.apparel != null) g.Apparel = pawn.apparel.WornApparel.Select(ApparelOf).ToList();
		if (pawn.inventory != null) g.Inventory = pawn.inventory.innerContainer.Select(InventoryItemOf).ToList();

		return g;
	}

	private static ApparelDto ApparelOf(Apparel a)
	{
		float hp = 1f;
		if (a.MaxHitPoints > 0) hp = (float)a.HitPoints / a.MaxHitPoints;

		string quality = "";
		if (a.TryGetQuality(out QualityCategory q)) quality = q.ToString();

		return new ApparelDto { Label = a.LabelCap, Hp = hp, Quality = quality };
	}

	private static ItemDto InventoryItemOf(Thing t) => new ItemDto { Label = t.LabelCapNoCount, Count = t.stackCount };

	private static SocialDto Social(Pawn pawn)
	{
		var entries = new List<RelationDto>();

		if (pawn.RaceProps.Humanlike)
		{
			var seen = new HashSet<Pawn>();
			var kin = new List<RelationDto>();
			var others = new List<RelationDto>();
			foreach (Pawn other in SocialTargets(pawn))
			{
				if (other == null || other == pawn || !seen.Add(other)) continue;
				PawnRelationDef rel = pawn.GetMostImportantRelation(other);
				int opinion = pawn.relations.OpinionOf(other);
				int theirs = 0;
				if (other.RaceProps.Humanlike) theirs = other.relations.OpinionOf(pawn);
				if (rel == null && opinion == 0 && theirs == 0) continue;

				if (rel != null)
					kin.Add(new RelationDto { Relation = rel.GetGenderSpecificLabel(other), Other = other.LabelShortCap, Opinion = opinion });
				else
					others.Add(new RelationDto { Relation = OpinionLabel(opinion), Other = other.LabelShortCap, Opinion = opinion });
			}
			entries.AddRange(kin.OrderByDescending(r => Math.Abs(r.Opinion)));
			entries.AddRange(others.OrderByDescending(r => Math.Abs(r.Opinion)).Take(12));
		}
		else
		{
			foreach (DirectPawnRelation r in pawn.relations.DirectRelations)
			{
				if (r.otherPawn == null) continue;
				entries.Add(new RelationDto { Relation = r.def.label, Other = r.otherPawn.LabelShortCap, Opinion = pawn.relations.OpinionOf(r.otherPawn) });
			}
		}

		var s = new SocialDto { Relations = entries };
		if (pawn.playerSettings?.Master != null) s.Master = pawn.playerSettings.Master.LabelShortCap;
		return s;
	}

	// no formal relation: show an opinion-based label like the in-game social display
	private static string OpinionLabel(int opinion)
	{
		if (opinion >= 20) return "Friend";
		if (opinion <= -20) return "Rival";
		return "Acquaintance";
	}

	// the pawns the in-game Social tab gathers: related and potentially-related (family, even derived or off-map)
	// plus everyone on the pawn's own map
	private static IEnumerable<Pawn> SocialTargets(Pawn pawn)
	{
		foreach (Pawn p in pawn.relations.RelatedPawns) yield return p;
		foreach (Pawn p in pawn.relations.PotentiallyRelatedPawns) yield return p;
		Map map = pawn.MapHeld;
		if (map == null) yield break;
		foreach (Pawn p in map.mapPawns.AllPawnsSpawned)
		{
			if (p.RaceProps.Humanlike) yield return p;
		}
	}

	// Mirrors the in-game mood card: distinct thought groups with their summed offset, positives first.
	private static List<ThoughtDto> MoodThoughts(Pawn pawn)
	{
		var list = new List<ThoughtDto>();
		ThoughtHandler thoughts = pawn.needs.mood.thoughts;

		var groups = new List<Thought>();
		thoughts.GetDistinctMoodThoughtGroups(groups);
		var similar = new List<Thought>();
		foreach (Thought group in groups)
		{
			thoughts.GetMoodThoughts(group, similar);
			int offset = (int)Math.Round(thoughts.MoodOffsetOfGroup(group));
			if (offset == 0) continue;

			string label = group.LabelCap;
			if (similar.Count > 1) label = label + " x" + similar.Count;
			list.Add(new ThoughtDto { Label = label, Offset = offset });
		}

		return list.OrderByDescending(t => t.Offset).ToList();
	}

	private static List<RecordDto> Records(Pawn pawn)
	{
		if (pawn.records == null) return new List<RecordDto>();
		return DefDatabase<RecordDef>.AllDefsListForReading
			.Select(def => new RecordDto { Name = def.LabelCap, Value = pawn.records.GetValue(def) }).ToList();
	}

	private static List<TrainingDto> Training(Pawn pawn)
	{
		var list = new List<TrainingDto>();
		foreach (TrainableDef def in DefDatabase<TrainableDef>.AllDefsListForReading)
		{
			pawn.training.CanAssignToTrain(def, out bool visible);
			if (!visible) continue;
			list.Add(new TrainingDto { Name = def.LabelCap, Learned = pawn.training.HasLearned(def), Wanted = pawn.training.GetWanted(def) });
		}
		return list;
	}
}
