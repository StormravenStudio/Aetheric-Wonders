using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using RimWorks.Pickle;
using RimWorld;
using Verse;
using static AethericWonders.Steps.Harness;

namespace AethericWonders.Steps
{
    /// <summary>The findings of the first code review (T099): cloaks broken mid-way, and where
    /// dropped loot ends up.</summary>
    public partial class GhostSteps
    {
        private const float BlastRadius = 1.5f;

        [When("the blast of an aether silence grenade hits the ghost {string}")]
        public async Task Blast(PickleContext ctx, string name)
        {
            await OnMain(() =>
            {
                Pawn_GhostThief ghost = Present(ctx, name);
                ctx.Require(ghost.Cloaked, "the cloak is broken already");
                DamageDef damage = DefDatabase<DamageDef>.GetNamedSilentFail("TM_AetherSilenceBlast");
                ctx.Require(damage != null, "there is no aether silence damage");
                GenExplosion.DoExplosion(ghost.Position, ghost.Map, BlastRadius, damage, null);
            });
            bool gone = await TickUntil(ctx, 30, () => !Ghost(ctx, name).Cloaked);
            await OnMain(() => ctx.Require(gone, "the blast did not break the cloak"));
            await TickUntil(ctx, 1, () => false);
        }

        [Then("the ghost {string} carries nothing")]
        public Task CarriesNothing(PickleContext ctx, string name)
        {
            return OnMain(() =>
            {
                Thing loot = Present(ctx, name).Loot;
                ctx.Assert(loot == null, $"the ghost {name} carries {loot?.stackCount} {loot?.def.defName}");
            });
        }

        [Then(@"the cloak of {string} broke at least {int} cells from \({int}, {int}\)")]
        public Task BrokeAway(PickleContext ctx, string name, int cells, int x, int z)
        {
            return OnMain(() =>
            {
                ctx.Require(GhostRecorder.BreakCells.TryGetValue(Ghost(ctx, name).thingIDNumber, out IntVec3 broke),
                    "no cloak was broken");
                float distance = broke.DistanceTo(new IntVec3(x, 0, z));
                ctx.Assert(distance >= cells, $"it broke at {broke}, {distance} cells away");
            });
        }

        [Then("from the break of its cloak on, the ghost {string} has never moved more than one cell at a time")]
        public Task NoJump(PickleContext ctx, string name)
        {
            return OnMain(() =>
            {
                int id = Ghost(ctx, name).thingIDNumber;
                ctx.Require(GhostRecorder.BreakTicks.ContainsKey(id), "no cloak was broken");
                GhostRecorder.Jumps.TryGetValue(id, out string jump);
                ctx.Assert(jump == null, jump);
            });
        }

        private static GhostRecorder.Drop DropOf(PickleContext ctx, string name)
        {
            ctx.Assert(GhostRecorder.Drops.TryGetValue(Ghost(ctx, name).thingIDNumber, out GhostRecorder.Drop drop),
                $"the ghost {name} has dropped nothing");
            return drop;
        }

        [Then("what the ghost {string} dropped lies in a discovered place, free to use")]
        public Task Discovered(PickleContext ctx, string name)
        {
            return OnMain(() =>
            {
                GhostRecorder.Drop drop = DropOf(ctx, name);
                Map home = TestState.Of(ctx).Home(ctx);
                List<Thing> all = home.listerThings.ThingsOfDef(drop.Def);
                int free = all.Where(t => !t.Position.Fogged(home) && !t.IsForbidden(Faction.OfPlayer))
                    .Sum(t => t.stackCount);
                ctx.Assert(free >= drop.Count, $"{free} of {drop.Count} {drop.Def.defName} are discovered and free; "
                    + "they lie at " + string.Join(", ", all.Select(t => t.Position)));
            });
        }

        [Then("the ghost {string} carries more than one stack of {string}")]
        public Task MoreThanAStack(PickleContext ctx, string name, string defName)
        {
            return OnMain(() =>
            {
                Thing loot = LootOf(ctx, name);
                ctx.Assert(loot.def == Named(ctx, defName) && loot.stackCount > loot.def.stackLimit,
                    $"the ghost {name} carries {loot.stackCount} {loot.def.defName}");
            });
        }

        [Then("what the ghost {string} dropped lies in several pieces, every one free to use")]
        public Task InPieces(PickleContext ctx, string name)
        {
            return OnMain(() =>
            {
                GhostRecorder.Drop drop = DropOf(ctx, name);
                Map home = TestState.Of(ctx).Home(ctx);
                List<Thing> pieces = home.listerThings.ThingsOfDef(drop.Def)
                    .Where(t => t.Position.DistanceTo(drop.Cell) <= 6f).ToList();
                string found = string.Join(", ", pieces.Select(t => $"{t.stackCount} at {t.Position}"
                    + (t.IsForbidden(Faction.OfPlayer) ? " (forbidden)" : "")));
                ctx.Assert(pieces.Count >= 2 && pieces.All(t => !t.IsForbidden(Faction.OfPlayer))
                    && pieces.Sum(t => t.stackCount) == drop.Count,
                    $"{drop.Count} {drop.Def.defName} were dropped at {drop.Cell}; found: {found}");
            });
        }
    }
}
