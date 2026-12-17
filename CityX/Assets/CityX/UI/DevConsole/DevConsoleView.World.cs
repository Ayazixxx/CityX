using System.Collections.Generic;
using System.Globalization;
using CityX.Character;
using CityX.Core;
using CityX.Items;
using CityX.Net;
using CityX.Vehicles;
using CityX.View;
using CityX.World;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using FlightFeel = CityX.Weapons.FlightFeel;

namespace CityX.UI
{
    public sealed partial class DevConsoleView
    {
        /// <summary>The weather's way in, which takes it to every machine in a session (docs/SNOW.md); a scene with only rain has its rain told directly.</summary>
        private void GiveWeather(in WeatherOrder order)
        {
            if (CurrentWeather.Control != null)
            {
                CurrentWeather.Order(order);
                return;
            }
            Rain.SetRain(order.Rain);
            if (order.Dry)
            {
                Rain.Dry();
            }
        }

        private void Weather(string which, string strength)
        {
            if (Rain == null)
            {
                Log("no rain in this scene");
                return;
            }
            switch (which)
            {
                case "rain":
                    if (!CityX.World.Weather.TryParseIntensity(strength, out float intensity))
                    {
                        Log(DevCommands.UsageFor("weather"));
                        return;
                    }
                    GiveWeather(new WeatherOrder { Rain = intensity, Cover = -1.0f });
                    Log(intensity >= CityX.World.Weather.HeavyRain ? "raining" : $"raining ({intensity:0.00})");
                    return;
                case "snow":
                    if (!SnowRules.TryParseIntensity(strength, out float snow))
                    {
                        Log(DevCommands.UsageFor("weather"));
                        return;
                    }
                    GiveWeather(new WeatherOrder { Snow = snow, Cover = -1.0f });
                    Log($"snowing ({snow:0.00}) -- it builds up over a few minutes (/weather deepsnow for at once)");
                    return;
                case "deepsnow":
                    GiveWeather(new WeatherOrder { Snow = SnowRules.Blizzard, Cover = 1.0f });
                    Log("a blizzard, over streets already buried");
                    return;
                case "clear":
                    GiveWeather(new WeatherOrder { Cover = -1.0f });
                    Log("clear -- the streets dry out and the snow melts slowly (/weather dry for at once)");
                    return;
                case "dry":
                    GiveWeather(new WeatherOrder { Cover = 0.0f, Dry = true });
                    Log("dry");
                    return;
                case "lightning":
                {
                    float metres = 500.0f;
                    if (!string.IsNullOrEmpty(strength) &&
                        !float.TryParse(strength, NumberStyles.Float, CultureInfo.InvariantCulture, out metres))
                    {
                        Log(DevCommands.UsageFor("weather"));
                        return;
                    }
                    metres = Mathf.Max(30.0f, metres);
                    Rain.StrikeLightning(metres);
                    Log($"lightning {metres:0}m away -- thunder in {CityX.World.Weather.ThunderDelaySeconds(metres):0.0}s");
                    return;
                }
                case "status":
                {
                    Vector3 at = (Vitals != null ? Vitals.transform.position : transform.position) + Vector3.up * 1.6f;
                    Log($"rain {Rain.Intensity:0.00} (asked {Rain.TargetIntensity:0.00}), wetness {Rain.Wetness:0.00}, " +
                        $"cover over you {CurrentWeather.Shelter(at):0.00}, rain on you {CurrentWeather.RainOn(at):0.00}, " +
                        $"snow falling {CurrentWeather.SnowFalling:0.00}, lying {CurrentWeather.SnowCover:0.00}");
                    return;
                }
                default:
                    Log(DevCommands.UsageFor("weather"));
                    return;
            }
        }

        private void Time_(string which)
        {
            if (Cycle == null)
            {
                Log("no day/night cycle in this scene");
                return;
            }
            if (which == null || !DevCommands.TryTimeOfDay(
                    which, SkyCycle.DaySeconds, SkyCycle.CycleSeconds, out float seconds))
            {
                Log(DevCommands.UsageFor("time"));
                return;
            }

            CurrentTimeOfDay.Order(seconds);   // in a session the server sets it, for everyone (this machine too)
            if (CurrentTimeOfDay.Relay == null)
            {
                Cycle.TimeOfDay = seconds;
                // Applied now rather than next frame, so the console reports a
                // state that is already on screen.
                Cycle.Apply(SkyCycle.At(seconds));
            }
            Log($"time set to {which} -- {seconds / 60.0f:0.0} min into the " +
                $"{SkyCycle.CycleSeconds / 60.0f:0} min cycle");
        }

        private void Flying()
        {
            if (Fly == null)
            {
                Log("no free camera in this scene");
                return;
            }
            Fly.enabled = !Fly.enabled;
            Log("fly " + (Fly.enabled ? "on" : "off"));
        }

        /// <summary>
        /// Teleports to the nearest real example of a generated feature --
        /// Requested, after repeated reports of "there are no sloped
        /// roads" that kept turning out to mean "I have not walked to one
        /// yet": rather than hand out chunk coordinates and hope, jump the
        /// player there directly so the feature can be checked on the spot.
        /// </summary>
        private void Goto(string what)
        {
            if (Vitals == null)
            {
                Log("no body here");
                return;
            }
            if (Streamer == null)
            {
                Log("no city streamer in this scene");
                return;
            }
            if (what != "slope" && what != "highway" && what != "district" && what != "manhole" && what != "mouth" && what != "monorail")   // "district": the highway's old name here, kept
            {
                Log(DevCommands.UsageFor("goto"));
                return;
            }

            Vector3 from = Vitals.transform.position;
            var world = new CityWorld(Streamer.WorldSeed);

            Vector3 destination;
            string found;
            if (what == "slope")
            {
                if (!TryFindNearestSlope(world, from, out destination))
                {
                    Log("no sloped road found -- try again from somewhere else");
                    return;
                }
                found = "sloped road";
            }
            else if (what == "monorail")
            {
                if (!TryFindNearestStation(world, from, out destination))
                {
                    Log("no monorail in this city");
                    return;
                }
                found = "monorail station";
            }
            else if (what == "manhole" || what == "mouth")
            {
                if (!TryFindNearestSewerEntrance(world, from, what == "mouth", out destination))
                {
                    Log(what == "mouth" ? "no sewer mouth in this city" : "no open manhole in this city");
                    return;
                }
                found = what == "mouth" ? "sewer mouth" : "open manhole";
            }
            else
            {
                if (!TryFindNearestHighway(world, from, out destination))
                {
                    Log("no highway found");
                    return;
                }
                found = "highway";
            }

            PutAt(destination);
            Log($"teleported to the nearest {found}");
        }

        private void PutAt(Vector3 destination)
        {
            Streamer.StreamAround(destination, 800);
            Physics.SyncTransforms();

            if (Vitals.TryGetComponent(out PlayerInputReader reader))
            {
                reader.HaveTheBodyLetGo();
            }
            CharacterController controller = Vitals.GetComponent<CharacterController>();
            if (controller != null)
            {
                controller.enabled = false;
            }
            Vitals.transform.position = destination;
            if (controller != null)
            {
                controller.enabled = true;
            }
            Physics.SyncTransforms();
        }

        /// <summary>To the middle of the doorway of the player's own room (docs/HOMES.md), till there are teleport crystals for it.</summary>
        private void GoHome()
        {
            HomeSave home = Homes.Mine;
            HomeRoom room = home != null ? HomeRoom.Of(CurrentWorld.Instance, HomeBook.KeyOf(home)) : null;
            if (Vitals == null || Streamer == null || room == null)
            {
                Log("you have no room here");
                return;
            }
            PutAt(room.ToWorld(room.Doorway.center) + Vector3.up * 0.05f);
            Log("home");
        }

        private void GiveFurniture(string which)
        {
            string itemId = "furniture_" + (which ?? string.Empty).ToLowerInvariant();
            if (!FurnitureItems.Is(itemId))
            {
                foreach (FurnitureItems.Entry piece in FurnitureItems.All) Log(piece.Id.Substring("furniture_".Length));
                return;
            }
            Inventory bag = Vitals != null ? Vitals.GetComponent<Inventory>() : null;
            if (bag == null || !bag.AddItem(itemId, 1))
            {
                Log("no room in the bag");
                return;
            }
            PlaySession.AdminEdited = true;   // (as /equip: made by the console)
            Log("a " + FurnitureItems.NameOf(itemId) + " is in your bag: click it there to put it down");
        }

        /// <summary>Puts Old Guy's tutorial onto a step, to try one part of it (docs/TUTORIAL.md); alone, says where it is.</summary>
        private void Tutorial(string step)
        {
            TutorialDirector director = FindFirstObjectByType<TutorialDirector>();
            if (director == null)
            {
                Log("no tutorial here");
                return;
            }
            if (string.IsNullOrEmpty(step))
            {
                Log(director.OldGuy != null ? $"the tutorial is on {director.OldGuy.Progress.Step}" : "Old Guy is not here");
                return;
            }
            if (!System.Enum.TryParse(step, true, out TutorialStep wanted) || wanted == TutorialStep.Offered || wanted == TutorialStep.Done)
            {
                Log(DevCommands.UsageFor("tutorial"));
                return;
            }
            string refusal = director.JumpTo(wanted);
            Log(refusal ?? $"the tutorial is on {wanted}");
        }

        /// <summary>
        /// A way into the sewers nearest a place (docs/SEWERS.md): beside the nearest manhole whose lid is off, or in the open cut a few
        /// metres out from the nearest tunnel mouth, looking at neither (the body keeps its facing).
        /// </summary>
        private static bool TryFindNearestSewerEntrance(CityWorld world, Vector3 from, bool mouth, out Vector3 destination)
        {
            destination = Vector3.zero;
            SewerPlan sewers = SewerPlan.For(world.Plan);
            float best = float.MaxValue;
            if (mouth)
            {
                foreach (SewerOutfall outfall in sewers.AllOutfalls)
                {
                    double out_ = System.Math.Min(outfall.End - 1.0, outfall.Portal + 6.0);
                    CityX.World.Plan.Vec2 p = outfall.Tube.At(out_);
                    var at = new Vector3((float)p.X, (float)outfall.Floor + 0.3f, (float)p.Y);
                    if ((at - from).sqrMagnitude < best)
                    {
                        best = (at - from).sqrMagnitude;
                        destination = at;
                    }
                }
                return best < float.MaxValue;
            }
            foreach (SewerRoom room in sewers.Rooms)
            {
                if (room.Shaft == null || !room.Shaft.Open) continue;
                Ladder ladder = Ladders.Of(room.Shaft);
                Vector3 at = ladder.StandAtTop - ladder.Normal * 1.2f + Vector3.up * 0.3f;
                if ((at - from).sqrMagnitude < best)
                {
                    best = (at - from).sqrMagnitude;
                    destination = at;
                }
            }
            return best < float.MaxValue;
        }

        /// <summary>The middle of the nearest road that climbs at least 4% (else the steepest in the city), a couple of metres up.</summary>
        private static bool TryFindNearestSlope(CityWorld world, Vector3 from, out Vector3 destination)
        {
            destination = Vector3.zero;
            double bestNear = double.MaxValue, bestSteep = 0.0;
            CityX.World.Plan.EdgeGeometry near = null, steepest = null;
            foreach (CityX.World.Plan.EdgeGeometry g in world.Plan.Geometry.Edges)
            {
                if (g == null || g.Edge.Bridge || g.Length < 20.0)
                {
                    continue;
                }
                double grade = System.Math.Abs(world.Plan.GroundHeight(g.A.X, g.A.Y) - world.Plan.GroundHeight(g.B.X, g.B.Y)) / g.Length;
                double mx = (g.A.X + g.B.X) * 0.5 - from.x, mz = (g.A.Y + g.B.Y) * 0.5 - from.z;
                double d = mx * mx + mz * mz;
                if (grade >= 0.04 && d < bestNear)
                {
                    bestNear = d;
                    near = g;
                }
                if (grade > bestSteep)
                {
                    bestSteep = grade;
                    steepest = g;
                }
            }
            CityX.World.Plan.EdgeGeometry pick = near ?? steepest;
            if (pick == null)
            {
                return false;
            }
            double x = (pick.A.X + pick.B.X) * 0.5, z = (pick.A.Y + pick.B.Y) * 0.5;
            destination = new Vector3((float)x, (float)world.Terrain.ContinuousHeightAt(x, z) + 2.0f, (float)z);
            return true;
        }

        /// <summary>The nearest point of an expressway's main deck, in the middle of its nearer carriageway, a couple of metres up.</summary>
        /// <summary>The middle of the platform of the nearest monorail station, on the side nearer <paramref name="from"/>, just over its floor.</summary>
        private static bool TryFindNearestStation(CityWorld world, Vector3 from, out Vector3 destination)
        {
            destination = Vector3.zero;
            CityX.World.Plan.MonorailNetwork monorail = CityX.World.Plan.MonorailPlan.For(world.Plan);
            CityX.World.Plan.MonorailStation nearest = null;
            double best = double.MaxValue;
            foreach (CityX.World.Plan.MonorailStation station in monorail.Stations)
            {
                double dx = station.P.X - from.x, dz = station.P.Y - from.z, d = dx * dx + dz * dz;
                if (d < best)
                {
                    best = d;
                    nearest = station;
                }
            }
            if (nearest == null)
            {
                return false;
            }
            CityX.World.Plan.StationShape shape = monorail.ShapeOf(world.Plan, nearest.Id);
            CityX.World.Plan.Vec2 left = shape.At(0.0, shape.Edge + shape.Width * 0.5), right = shape.At(0.0, -(shape.Edge + shape.Width * 0.5));
            var here = new CityX.World.Plan.Vec2(from.x, from.z);
            CityX.World.Plan.Vec2 on = (left - here).Length <= (right - here).Length ? left : right;
            destination = new Vector3((float)on.X, (float)shape.PlatformTop + PlatformDrop, (float)on.Y);
            return true;
        }

        /// <summary>How far over a platform's floor /goto monorail sets the feet down.</summary>
        private const float PlatformDrop = 0.3f;

        private static bool TryFindNearestHighway(CityWorld world, Vector3 from, out Vector3 destination)
        {
            destination = Vector3.zero;
            double best = double.MaxValue;
            foreach (CityX.World.Plan.ViaductPath path in world.Plan.Data.Expressways.Paths)
            {
                if (path.Kind != CityX.World.Plan.ViaductKind.Mainline) continue;
                for (int i = 0; i < path.Count; i++)
                {
                    double dx = path.P[i].X - from.x, dz = path.P[i].Y - from.z;
                    double d = dx * dx + dz * dz;
                    if (d >= best) continue;
                    best = d;
                    CityX.World.Plan.Vec2 lane = path.P[i] + path.N[i] * (path.HalfLeft[i] * 0.5);
                    destination = new Vector3((float)lane.X, (float)path.Top[i] + 2.0f, (float)lane.Y);
                }
            }
            return best < double.MaxValue;
        }

        /// <summary>
        /// "/car pose" -- ported from dev_console.gd's own _car_command.
        /// Logs the nearest car's own DriverSeat/PassengerSeat local
        /// position/rotation so they can be nudged directly by dragging
        /// the two child objects in the Editor on Mustang.prefab (or on a
        /// spawned instance) and re-checking here, the same "cheap to
        /// correct once actually seen" workflow the Godot source's own
        /// comment describes for its own Remote-tab equivalent.
        /// </summary>
        private void CarCommand(string sub)
        {
            if (sub != "pose")
            {
                Log(DevCommands.UsageFor("car"));
                return;
            }

            Transform origin = Vitals != null ? Vitals.transform : transform;
            Car nearest = null;
            float nearestDistanceSquared = float.MaxValue;
            foreach (Car candidate in FindObjectsByType<Car>(FindObjectsSortMode.None))
            {
                float distanceSquared = (candidate.transform.position - origin.position).sqrMagnitude;
                if (distanceSquared < nearestDistanceSquared)
                {
                    nearestDistanceSquared = distanceSquared;
                    nearest = candidate;
                }
            }
            if (nearest == null)
            {
                Log("no car nearby -- spawn one with /spawn mustang first");
                return;
            }

            Log($"DriverSeat local pos {FormatVector3(nearest.DriverSeat.localPosition)}");
            Log($"PassengerSeat local pos {FormatVector3(nearest.PassengerSeat.localPosition)}");
        }

        /// <summary>/celshade [on|off]: the cel look (CelShading: the toon light and the black lines) on or off; with no word, the other way.</summary>
        private void CelShadeCommand(string which)
        {
            bool on = which == "on" || (which != "off" && !CelShading.Enabled);
            CelShading.Set(on);
            Log("cel shading " + (on ? "on" : "off"));
        }

        /// <summary>/grapple [ragdoll|classic]: the swing hangs the body limp from the rope (GrappleSwing.RagdollMode) or keeps the upright swing; with no word, the other way.</summary>
        private void GrappleCommand(string which)
        {
            bool ragdoll = which == "ragdoll" || (which != "classic" && !CityX.Character.GrappleSwing.RagdollMode);
            CityX.Character.GrappleSwing.RagdollMode = ragdoll;
            Log("grapple swing " + (ragdoll ? "ragdoll" : "classic"));
        }

        /// <summary>/outlines &lt;pixels&gt;: the black lines' width on a screen 1080 tall (scaled to this one); 0 draws none.</summary>
        private void OutlinesCommand(string pixels)
        {
            if (pixels == null || !float.TryParse(pixels, NumberStyles.Float, CultureInfo.InvariantCulture, out float width) || width < 0.0f)
            {
                Log(DevCommands.UsageFor("outlines"));
                return;
            }
            CelShading.SetOutlineWidth(width);
            Log($"outlines {width.ToString("0.##", CultureInfo.InvariantCulture)} px");
        }
    }
}
