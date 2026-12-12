using System.Collections;
using System.Collections.Generic;
using CityX.Character;
using CityX.Items;
using CityX.Weapons;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CityX.Tests
{
    /// <summary>
    /// The angel wings on the real body (docs/WINGS.md): worn folded on the back and opened on taking off, mirrored; the beat following the
    /// flight (slow hovering, quick climbing, a glide at speed, a tuck descending); the body bobbed with the beat and surging in a climb;
    /// Ctrl to the ground landing and folding them; a copy of another player carrying them and beating them as its wearer flies; the Flight
    /// Speed stat making them faster.
    /// </summary>
    public sealed class AngelWingsPlayTests
    {
        private const float Step = 1.0f / 60.0f;
        private readonly List<GameObject> _made = new List<GameObject>();

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject go in _made)
            {
                if (go != null) Object.Destroy(go);
            }
            _made.Clear();
            foreach (AngelWings w in Object.FindObjectsByType<AngelWings>(FindObjectsSortMode.None)) Object.Destroy(w.gameObject);
        }

        private GameObject Body(Vector3 at)
        {
#if UNITY_EDITOR
            if (_made.Count == 0)
            {
                var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
                ground.transform.position = new Vector3(0.0f, -0.5f, 0.0f);
                ground.transform.localScale = new Vector3(200.0f, 1.0f, 200.0f);
                _made.Add(ground);
            }
            GameObject player = Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Character/Player.prefab"),
                at, Quaternion.identity);
            _made.Add(player);
            player.GetComponent<PlayerInputReader>().enabled = false;
            return player;
#else
            return null;
#endif
        }

        /// <summary>
        /// Dropped, wings lie folded (an item lying about has its scripts off, InertModel, and it is their script that folds them): as
        /// they were modelled they lay open, five metres across, and the test that drops every item called the bat wings too big
        /// whenever they happened to land askew.
        /// </summary>
        [UnityTest]
        public IEnumerator LyingWhereTheyWereDroppedWingsAreFolded()
        {
            foreach (string path in new[] { AngelWings.PrefabPath, AngelWings.DarkPrefabPath, AngelWings.BatPrefabPath })
            {
                AngelWings open = Wings(path), lying = Wings(path);
                // One left as modelled (its script only switched off), one made inert as a dropped item's model is.
                open.enabled = false;
                InertModel.Strip(lying.gameObject);
                lying.transform.position = new Vector3(20.0f, 0.0f, 0.0f);
                yield return null;
                yield return null;
                float asModelled = open.GetComponentInChildren<SkinnedMeshRenderer>().bounds.size.magnitude;
                float dropped = lying.GetComponentInChildren<SkinnedMeshRenderer>().bounds.size.magnitude;
                Debug.Log($"CityX wings dropped: {path} {dropped:F2} m across its box lying, {asModelled:F2} m as modelled");
                Assert.Less(dropped, asModelled * 0.8f, $"{path}: dropped, the wings lie open as they were modelled");
                Assert.Less(dropped, 4.0f, $"{path}: dropped, the wings take up the street");
            }
        }

        private AngelWings Wings(string prefabPath = AngelWings.PrefabPath)
        {
#if UNITY_EDITOR
            GameObject prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            Assert.IsNotNull(prefab, $"no {prefabPath} -- rebuild the scene");
            GameObject model = Object.Instantiate(prefab);
            _made.Add(model);
            return model.GetComponent<AngelWings>();
#else
            return null;
#endif
        }

        private static IEnumerator Fly(GameObject player, AngelWings wings, float seconds, bool thrust = false, bool descend = false, bool boost = false,
            Vector2 move = default, float pitch = 0.0f, System.Action each = null)
        {
            var locomotion = player.GetComponent<PlayerLocomotion>();
            for (float t = 0.0f; t < seconds; t += Step)
            {
                wings.Tick(new FlightInput
                {
                    ThrustHeld = thrust,
                    DescendHeld = descend,
                    BoostHeld = boost,
                    Move = move,
                    CameraPitchDegrees = pitch,
                    Airborne = !locomotion.IsGrounded,
                }, Step);
                locomotion.Tick(new LocomotionInput
                {
                    YawDegrees = player.transform.eulerAngles.y,
                    Move = move,
                    JetpackThrusting = wings.IsFlying,
                    FlightSpeed = wings.HorizontalSpeed,
                    FlightAcceleration = wings.HorizontalAcceleration,
                }, Step);
                each?.Invoke();
                yield return null;
            }
        }

        /// <summary>A jump, then Space held in the air: the flight begins.</summary>
        private static IEnumerator TakeOff(GameObject player, AngelWings wings)
        {
            player.GetComponent<PlayerLocomotion>().SetVerticalVelocity(6.0f);
            yield return Fly(player, wings, 0.1f);
            yield return Fly(player, wings, 0.5f, thrust: true);
            Assert.IsTrue(wings.IsFlying, "Space in the air did not take off");
        }

        private static Vector3 Tip(GameObject player, AngelWings.Wing wing, bool left)
        {
            // The outermost primary's far end (the last flight feather on the hand, row 2).
            Transform feather = wing.Feathers[wing.Feathers.Length - 1];
            for (int i = 0; i < wing.Feathers.Length; i++)
            {
                if (wing.Feathers[i].name.StartsWith("F2")) feather = wing.Feathers[i];
            }
            // A left feather's strip runs along its bone's -X (the right wing's mirror: AngelWingsBuilder).
            Vector3 alongFeather = (left ? Vector3.left : Vector3.right) * AngelWings.LongestPrimary;
            return player.transform.InverseTransformPoint(feather.TransformPoint(alongFeather));
        }

        [UnityTest]
        public IEnumerator WornTheyFoldOnTheBackAndOpenWideOnTakingOff()
        {
            GameObject player = Body(Vector3.zero);
            AngelWings wings = Wings();
            wings.OnEquip(player, ItemInstanceData.None);
            Animator animator = player.GetComponentInChildren<Animator>();
            Assert.AreEqual(animator.GetBoneTransform(HumanBodyBones.Spine), wings.transform.parent, "the wings are not on the spine");
            yield return Fly(player, wings, 1.0f);
            Assert.AreEqual(1.0f, wings.Beat.Fold, 0.01f, "on the ground the wings should be folded");
            Vector3 foldedRight = Tip(player, wings.Right, false), foldedLeft = Tip(player, wings.Left, true);
            Assert.Less(foldedRight.z, -0.1f, "folded, the wing should lie behind the back");
            Assert.Less(Mathf.Abs(foldedRight.x), 1.4f, "folded, the wing should be drawn in to the body");
            Assert.AreEqual(-foldedRight.x, foldedLeft.x, 0.05f, "the left wing is not the right's mirror");

            yield return TakeOff(player, wings);
            Assert.Less(wings.Beat.Fold, 0.01f, "in the air the wings should be open");
            Vector3 openRight = Tip(player, wings.Right, false), openLeft = Tip(player, wings.Left, true);
            Assert.Greater(openRight.x, 1.2f, "open, the right wingtip should reach out to the side");
            Assert.Less(openLeft.x, -1.2f, "open, the left wingtip should reach out to the side");
            Assert.Greater(openRight.magnitude, 2.0f, "open, the wing should reach over two metres from the spine");
            Assert.AreEqual(-openRight.x, openLeft.x, 0.05f);
            Assert.AreEqual(openRight.y, openLeft.y, 0.05f);
        }

        [UnityTest]
        public IEnumerator TheBeatFollowsTheFlightSlowHoveringQuickClimbingGlidingAtSpeedTuckedDescending()
        {
            GameObject player = Body(Vector3.zero);
            AngelWings wings = Wings();
            wings.OnEquip(player, ItemInstanceData.None);
            yield return TakeOff(player, wings);
            int beats = 0;
            void Count()
            {
                if (wings.Beat.DownstrokeBegan) beats++;
            }
            yield return Fly(player, wings, 1.0f);
            beats = 0;
            yield return Fly(player, wings, 3.0f, each: Count);
            int hovering = beats;
            Assert.AreEqual(WingBeat.HoverHz * 3.0f, hovering, 1.0f, "hovering should beat slowly");
            beats = 0;
            yield return Fly(player, wings, 3.0f, thrust: true, each: Count);
            int climbing = beats;
            Assert.Greater(climbing, hovering, "climbing should beat quicker than hovering");
            yield return Fly(player, wings, 3.0f, move: Vector2.up);
            Assert.Greater(wings.Beat.Glide, 0.9f, "at cruising speed the wings should glide");
            beats = 0;
            yield return Fly(player, wings, 3.0f, move: Vector2.up, each: Count);
            Assert.Less(beats, hovering, "gliding should beat less than hovering");
            yield return Fly(player, wings, 1.0f, descend: true);
            Assert.Greater(wings.Beat.Tuck, 0.9f, "descending should tuck the wings");
        }

        [UnityTest]
        public IEnumerator HoveringBobsTheBodyWithTheBeatAndAClimbSurgesWithIt()
        {
            GameObject player = Body(Vector3.zero);
            AngelWings wings = Wings();
            wings.OnEquip(player, ItemInstanceData.None);
            var locomotion = player.GetComponent<PlayerLocomotion>();
            yield return TakeOff(player, wings);
            yield return Fly(player, wings, 1.0f);
            float height = player.transform.position.y;
            float highest = float.MinValue, lowest = float.MaxValue;
            yield return Fly(player, wings, 2.0f, each: () =>
            {
                highest = Mathf.Max(highest, locomotion.Velocity.y);
                lowest = Mathf.Min(lowest, locomotion.Velocity.y);
            });
            Assert.Greater(highest, 0.15f, "hovering, the body should rise on the downstroke");
            Assert.Less(lowest, -0.15f, "and sink on the upstroke");
            Assert.AreEqual(height, player.transform.position.y, 0.15f, "but hold its height overall");

            highest = float.MinValue;
            lowest = float.MaxValue;
            yield return Fly(player, wings, 2.0f, thrust: true, each: () =>
            {
                highest = Mathf.Max(highest, locomotion.Velocity.y);
                lowest = Mathf.Min(lowest, locomotion.Velocity.y);
            });
            Assert.Greater(lowest, AngelWings.ClimbSpeed * 0.5f, "a climb never stops climbing");
            Assert.Greater(highest - lowest, 2.0f, "a climb should surge with the beats");
            Assert.Greater(player.transform.position.y, height + 8.0f, "a 2 s climb should have gained height");
        }

        [UnityTest]
        public IEnumerator CtrlToTheGroundLandsAndFoldsTheWings()
        {
            GameObject player = Body(Vector3.zero);
            AngelWings wings = Wings();
            wings.OnEquip(player, ItemInstanceData.None);
            var locomotion = player.GetComponent<PlayerLocomotion>();
            yield return TakeOff(player, wings);
            yield return Fly(player, wings, 0.6f, thrust: true);
            Assert.Greater(player.transform.position.y, 2.0f, "setup: did not climb");
            Assert.IsTrue(locomotion.MovementRooted == false);
            yield return Fly(player, wings, 3.0f, descend: true);
            Assert.IsFalse(wings.IsFlying, "holding Ctrl to the ground should land");
            Assert.IsTrue(locomotion.IsGrounded);
            yield return Fly(player, wings, 1.0f);
            Assert.Greater(wings.Beat.Fold, 0.95f, "landed, the wings should fold");
        }

        [UnityTest]
        public IEnumerator AnotherPlayersCopyCarriesTheWingsAndBeatsThemAsItsWearerFlies()
        {
            GameObject copy = Body(new Vector3(10.0f, 0.0f, 0.0f));
            AngelWings wings = Wings();
            // What NetworkedEquipmentSync does to a copy's item: mounted as a model only, its scripts off but for those that keep running.
            wings.MountCosmetic(copy);
            InertModel.Strip(wings.gameObject);
            foreach (MonoBehaviour behaviour in wings.GetComponents<MonoBehaviour>())
            {
                if (behaviour is ICosmeticKeepsRunning) behaviour.enabled = true;
            }
            Assert.IsTrue(wings.enabled, "the wings' own script must keep running on a copy, or they never beat");
            Assert.AreEqual(copy.GetComponentInChildren<Animator>().GetBoneTransform(HumanBodyBones.Spine), wings.transform.parent);
            for (int i = 0; i < 30; i++) yield return null;
            Assert.AreEqual(1.0f, wings.Beat.Fold, 0.01f, "the copy's wings should be folded while its wearer is on the ground");

            // The wearer flies (the synced JetpackThrusting parameter) and the copy is seen climbing.
            wings.SetCosmeticActive(true);
            var controller = copy.GetComponent<CharacterController>();
            controller.enabled = false;
            float phaseBefore = -1.0f;
            for (int i = 0; i < 60; i++)
            {
                copy.transform.position += Vector3.up * (3.0f * Time.deltaTime);
                if (i == 30) phaseBefore = wings.Beat.Phase;
                yield return null;
            }
            Assert.Less(wings.Beat.Fold, 0.01f, "the copy's wings should open when its wearer flies");
            Assert.AreNotEqual(phaseBefore, wings.Beat.Phase, "the copy's wings should beat");
            Assert.AreEqual(WingBeat.ClimbHz, wings.Beat.Rate, 0.3f, "seen climbing, the copy's wings should beat at the climb's rate");
            wings.SetCosmeticActive(false);
            for (int i = 0; i < 60; i++) yield return null;
            Assert.Greater(wings.Beat.Fold, 0.95f, "the copy's wings should fold when its wearer lands");
            controller.enabled = true;
        }

        [UnityTest]
        public IEnumerator TheDarkWingsAreTheSameWingsInBlackAndOpenTheSame()
        {
            AngelWings white = Wings();
            AngelWings dark = Wings(AngelWings.DarkPrefabPath);
            Assert.AreEqual(ItemRegistry.AngelWings, white.ItemId, "the white wings are no longer their own item");
            Assert.AreEqual(ItemRegistry.DarkAngelWings, dark.ItemId, "the dark wings are not an item of their own");
            Assert.IsTrue(ItemRegistry.TryGet(ItemRegistry.DarkAngelWings, out ItemDefinition definition), "the registry does not know the dark wings");
            Assert.AreEqual(EquipSlots.Back, definition.EquipSlot, "the dark wings are not worn on the back");
            var whiteSkin = white.GetComponent<SkinnedMeshRenderer>();
            var darkSkin = dark.GetComponent<SkinnedMeshRenderer>();
            Assert.AreSame(whiteSkin.sharedMesh, darkSkin.sharedMesh, "the dark wings are not the same model");
            Assert.Less(darkSkin.sharedMaterial.GetColor("_BaseColor").grayscale, 0.1f, "the dark wings are not black");
            Assert.Greater(whiteSkin.sharedMaterial.GetColor("_BaseColor").grayscale, 0.9f, "the white wings are no longer white");

            GameObject player = Body(Vector3.zero);
            dark.OnEquip(player, ItemInstanceData.None);
            yield return Fly(player, dark, 1.0f);
            Assert.AreEqual(1.0f, dark.Beat.Fold, 0.01f, "on the ground the dark wings should be folded");
            yield return TakeOff(player, dark);
            Assert.Less(dark.Beat.Fold, 0.01f, "in the air the dark wings should open");
            Assert.Greater(Tip(player, dark.Right, false).x, 1.2f, "open, the dark wings should reach out as far as the white ones");
        }

        /// <summary>
        /// The bat wings (owner, 2026-12-10: "create bat wings that function like the angel wings and darkwings"): an item of their own on
        /// the back, a bat's wing (a finger where a feather is, far fewer of them, a black skin between) on the same arm, folded on the
        /// ground, open as wide in the air, beating by the same beat, the fingers fanned open in flight and closed folded.
        /// </summary>
        [UnityTest]
        public IEnumerator TheBatWingsFoldOpenAndBeatAsTheAngelWingsDo()
        {
            AngelWings white = Wings();
            AngelWings bat = Wings(AngelWings.BatPrefabPath);
            Assert.AreEqual(ItemRegistry.BatWings, bat.ItemId, "the bat wings are not an item of their own");
            Assert.IsTrue(ItemRegistry.TryGet(ItemRegistry.BatWings, out ItemDefinition definition), "the registry does not know the bat wings");
            Assert.AreEqual(EquipSlots.Back, definition.EquipSlot, "the bat wings are not worn on the back");
            var skin = bat.GetComponent<SkinnedMeshRenderer>();
            Assert.AreNotSame(white.GetComponent<SkinnedMeshRenderer>().sharedMesh, skin.sharedMesh, "the bat wings are the angel wings' model");
            Assert.AreEqual(2, skin.sharedMesh.subMeshCount, "the bat wings are not a skin and the bones in it");
            Assert.Less(skin.sharedMaterials[0].GetColor("_BaseColor").grayscale, 0.1f, "the bat wings' skin is not black");
            Assert.Greater(skin.sharedMaterials[1].GetColor("_BaseColor").grayscale, skin.sharedMaterials[0].GetColor("_BaseColor").grayscale,
                "the fingers are not paler than the skin: they would not be seen on it");
            Assert.AreEqual(6, bat.Right.Feathers.Length, "a bat's wing has a finger where a bird's has a feather: six of them");
            Assert.AreEqual(bat.Right.Feathers.Length, bat.Left.Feathers.Length);
            Assert.Less(skin.sharedMesh.triangles.Length / 3, 2000, "the bat wings are heavier than they need be");

            GameObject player = Body(Vector3.zero);
            bat.OnEquip(player, ItemInstanceData.None);
            yield return Fly(player, bat, 1.0f);
            Assert.AreEqual(1.0f, bat.Beat.Fold, 0.01f, "on the ground the bat wings should be folded");
            // (The fingers are listed from the body out: the last four stand on the wrist, the very last the leading edge.)
            float folded = Vector3.Angle(bat.Right.Feathers[5].right, bat.Right.Feathers[2].right);
            yield return TakeOff(player, bat);
            Assert.Less(bat.Beat.Fold, 0.01f, "in the air the bat wings should open");
            Assert.Greater(Tip(player, bat.Right, false).x, 1.2f, "open, the bat wings should reach out as far as the angel wings");
            float open = Vector3.Angle(bat.Right.Feathers[5].right, bat.Right.Feathers[2].right);
            Assert.Greater(open, 50.0f, "open, the fingers are not fanned");
            Assert.Less(folded, open * 0.3f, "folded, the fingers are not closed");
            float phase = bat.Beat.Phase;
            yield return Fly(player, bat, 0.5f);
            Assert.AreNotEqual(phase, bat.Beat.Phase, "the bat wings do not beat");
        }

        [UnityTest]
        public IEnumerator TheFlightSpeedStatMakesThemFaster()
        {
            GameObject player = Body(Vector3.zero);
            AngelWings wings = Wings();
            wings.OnEquip(player, ItemInstanceData.None);
            var vitals = player.GetComponent<PlayerVitals>();
            yield return TakeOff(player, wings);
            yield return Fly(player, wings, 0.2f, move: Vector2.up);
            float plain = wings.HorizontalSpeed;
            Assert.AreEqual(AngelWings.CruiseSpeed, plain, 0.01f);
            vitals.Stats[StatId.FlightSpeed] = 20;
            yield return Fly(player, wings, 0.2f, move: Vector2.up);
            Assert.Greater(wings.HorizontalSpeed, plain * 1.1f, "20 points of Flight Speed should fly noticeably faster");
            Assert.AreEqual(AngelWings.CruiseSpeed * PlayerVitals.SpeedOf(vitals, StatId.FlightSpeed), wings.HorizontalSpeed, 0.01f);
        }
    }
}
