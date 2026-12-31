using System;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using RimWorks.Pickle;
using UnityEngine;
using Verse;
using static AethericWonders.Steps.Harness;

namespace AethericWonders.Steps
{
    /// <summary>The game really running, with frames drawn, for what depends on where a ghost is
    /// drawn. Ticks run while paused (<see cref="Harness.TickUntil"/>) leave the drawn position
    /// where it was: the game's PawnTweener moves it by the tick rate, which is zero then.
    /// The drawn position is read every frame here, so that it is followed also off screen, as it
    /// would be for a ghost in view.</summary>
    public partial class GhostSteps
    {
        private const double LiveSeconds = 240;

        private static async Task Live(PickleContext ctx, int speed, int maxTicks, Func<int, bool> done)
        {
            ctx.Require(speed >= 1 && speed <= 3, "speed is 1, 2 or 3");
            TimeSpeed wanted = speed == 1 ? TimeSpeed.Normal : speed == 2 ? TimeSpeed.Fast : TimeSpeed.Superfast;
            bool background = false;
            int start = await OnMain(() =>
            {
                // Without this no frames are drawn while the window is not in focus.
                background = Application.runInBackground;
                Application.runInBackground = true;
                return Find.TickManager.TicksGame;
            });
            try
            {
                Stopwatch clock = Stopwatch.StartNew();
                while (true)
                {
                    await FinishLongEvents(ctx);
                    bool? result = await OnMain<bool?>(() =>
                    {
                        CloseBaseModWindows();
                        WindowStack stack = Find.WindowStack;
                        for (int i = stack.Count - 1; i >= 0; i--)
                        {
                            if (i < stack.Count && stack[i].forcePause)
                            {
                                stack.TryRemove(stack[i], false);
                            }
                        }
                        foreach (Pawn_GhostThief ghost in Find.Maps.SelectMany(GhostThieves.On))
                        {
                            _ = ghost.DrawPos;
                        }
                        int ran = Find.TickManager.TicksGame - start;
                        if (done(ran))
                        {
                            return true;
                        }
                        if (ran >= maxTicks)
                        {
                            return false;
                        }
                        // Again every frame: a letter may have paused the game.
                        Find.TickManager.CurTimeSpeed = wanted;
                        return null;
                    });
                    if (result.HasValue)
                    {
                        ctx.Assert(result.Value, $"it has not happened in {maxTicks} ticks");
                        return;
                    }
                    ctx.Require(clock.Elapsed.TotalSeconds < LiveSeconds, "the game did not get there in real time");
                    await ctx.WaitFrames(1);
                }
            }
            finally
            {
                // Tests run paused between steps.
                await OnMain(() =>
                {
                    Find.TickManager.CurTimeSpeed = TimeSpeed.Paused;
                    Application.runInBackground = background;
                });
            }
        }

        [When(@"the game runs at speed {int} until the ghost {string} is on the cell \({int}, {int}\), at most {int} ticks", TimeoutSeconds = 300)]
        public async Task LiveUntilCell(PickleContext ctx, int speed, string name, int x, int z, int ticks)
        {
            await Live(ctx, speed, ticks, _ => Present(ctx, name).Position == new IntVec3(x, 0, z));
        }

        [When("the game runs at speed {int} until the ghost {string} has lost its cloak, at most {int} ticks", TimeoutSeconds = 300)]
        public async Task LiveUntilUncloaked(PickleContext ctx, int speed, string name, int ticks)
        {
            await Live(ctx, speed, ticks, _ => !Present(ctx, name).Cloaked);
        }

        [When("the game runs at speed {int} for {int} ticks", TimeoutSeconds = 300)]
        public async Task LiveFor(PickleContext ctx, int speed, int ticks)
        {
            await Live(ctx, speed, ticks, ran => ran >= ticks);
        }

        [Then("the ghost {string} is drawn within {float} cells of where it is")]
        public Task DrawnNear(PickleContext ctx, string name, float cells)
        {
            return OnMain(() =>
            {
                Pawn_GhostThief ghost = Present(ctx, name);
                Vector3 drawn = ghost.DrawPos;
                Vector3 centre = ghost.Position.ToVector3Shifted();
                float off = new Vector2(drawn.x - centre.x, drawn.z - centre.z).magnitude;
                ctx.Assert(off <= cells,
                    $"the ghost {name} is at {ghost.Position}, drawn at ({drawn.x:F2}, {drawn.z:F2}), {off:F2} cells off");
            });
        }
    }
}
