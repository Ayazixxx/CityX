using CityX.Character;
using CityX.Items;
using CityX.Weapons;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>
    /// The Wraith Staff (owner, 2026-11-08: "make an item called "Wraith Staff" it will be a rare drop from the wraiths like a 3% drop chance,
    /// and it summons 1 wraith that follows you around and fights for you ... make the red orb the same color as the wraith's eyes and make it
    /// glow as well. also lower it to a reasonable face count"): the item, its model and its orb, its drop chance, and a summon's side.
    /// </summary>
    public sealed class WraithStaffTests
    {
        private const string PrefabPath = "Assets/CityX/Weapons/WraithStaff.prefab";

        [Test]
        public void ItIsAVeryRareStaff()
        {
            Assert.IsTrue(ItemRegistry.TryGet(ItemRegistry.WraithStaff, out ItemDefinition item));
            Assert.AreEqual("Phantom Staff", item.DisplayName, "owner, 2026-12-16: \"lets just rename the wraiths to phantoms\"");
            Assert.AreEqual(EquipSlots.Primary, item.EquipSlot);
            Assert.AreEqual(Rarity.VeryRare, ItemRarity.Of(ItemRegistry.WraithStaff));
        }

        /// <summary>To try it without killing thirty-odd Wraiths: /equip phantomstaff, /spawn phantomstaff, and by its old name.</summary>
        [Test]
        public void TheConsoleKnowsItByName()
        {
            System.Reflection.MethodInfo alias = typeof(CityX.UI.DevConsoleView).GetMethod("AliasToItemId",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            Assert.IsNotNull(alias, "DevConsoleView.AliasToItemId is gone");
            foreach (string name in new[] { "phantomstaff", "phantom_staff", "wraithstaff", "wraith_staff" })
            {
                Assert.AreEqual(ItemRegistry.WraithStaff, alias.Invoke(null, new object[] { name }), $"/equip {name}");
            }
        }

        /// <summary>The server refuses a summon without a word (too many enemies about): not come when the wait is over, its mana is owed back, once.</summary>
        [Test]
        public void ASummonThatNeverComesGivesItsManaBackAndOneThatComesDoesNot()
        {
            var asked = new SummonWait();
            asked.Begin(2.0f, 40.0f);
            Assert.AreEqual(0.0f, asked.Tick(false, 1.5f), "given back while it may still come");
            Assert.IsTrue(asked.Waiting);
            Assert.AreEqual(40.0f, asked.Tick(false, 1.0f), "a summon that never came kept its mana");
            Assert.IsFalse(asked.Waiting, "it cannot be asked again");
            Assert.AreEqual(0.0f, asked.Tick(false, 1.0f), "given back twice");

            asked.Begin(2.0f, 40.0f);
            Assert.AreEqual(0.0f, asked.Tick(true, 0.5f), "a summon that came was free");
            Assert.AreEqual(0.0f, asked.Tick(false, 5.0f), "a summon that came and fell was free");
        }

        [Test]
        public void ManaGivenBackNeverOverfillsThePool()
        {
            var go = new GameObject("Player");
            var vitals = go.AddComponent<PlayerVitals>();
            vitals.Revive();
            Assert.IsTrue(vitals.TrySpendMana(40.0f));
            vitals.GiveManaBack(30.0f);
            Assert.AreEqual(vitals.MaxMana - 10.0f, vitals.Mana, 1e-3f);
            vitals.GiveManaBack(30.0f);
            Assert.AreEqual(vitals.MaxMana, vitals.Mana, 1e-3f);
            Object.DestroyImmediate(go);
        }

        [Test]
        public void OneWildWraithInThirtyThreeDropsIt()
        {
            Assert.AreEqual(0.03f, Wraith.StaffDropChance, 1e-6f);
        }

        /// <summary>Cut to the weapon budget, its paint on one small map, the orb at the head where spells leave a staff.</summary>
        [Test]
        public void ItsModelIsCutDownAndHeldAsTheOtherStaffsAre()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            Assert.IsNotNull(prefab, "no Wraith Staff prefab: rebuild the massing scene");
            var staff = prefab.GetComponent<WraithStaff>();
            Assert.IsNotNull(staff);
            Assert.IsNotNull(staff.Tip);
            Assert.AreEqual(CityX.WeaponsEditor.StaffBuilder.OrbHeight, staff.Tip.localPosition.y, 0.01f);
            Mesh mesh = prefab.GetComponentInChildren<MeshFilter>().sharedMesh;
            Assert.LessOrEqual(mesh.triangles.Length / 3, 6000, "over the weapon budget (tools/model_qa.py: 6k fine)");
            Bounds bounds = prefab.GetComponentInChildren<MeshRenderer>().bounds;
            Assert.AreEqual(2.36f, bounds.size.y, 0.05f, "not as long as the other staffs");
            Material body = prefab.GetComponentInChildren<MeshRenderer>().sharedMaterials[0];
            var map = body.GetTexture("_BaseMap");
            Assert.IsNotNull(map, "the staff is not painted");
            Assert.LessOrEqual(map.width, 512, "its map is too big");
        }

        /// <summary>The orb is its own part, in the Wraith's eyes' red, glowing as they do; nothing else on the staff glows.</summary>
        [Test]
        public void ItsOrbGlowsTheRedOfTheWraithsEyes()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            var renderer = prefab.GetComponentInChildren<MeshRenderer>();
            Mesh mesh = renderer.GetComponent<MeshFilter>().sharedMesh;
            int glowing = 0;
            for (int i = 0; i < renderer.sharedMaterials.Length; i++)
            {
                Material material = renderer.sharedMaterials[i];
                bool glows = material.IsKeywordEnabled("_EMISSION") && material.GetColor("_EmissionColor").maxColorComponent > 0.01f;
                if (!glows)
                {
                    continue;
                }
                glowing++;
                Assert.AreEqual(CityX.CharacterEditor.WraithBuilder.EyeGlowColour, material.GetColor("_EmissionColor"), "not the Wraith's eyes' glow");
                Assert.Greater(mesh.GetTriangles(i).Length / 3, 300, "the glowing part is not the orb");
                Bounds orb = OrbBounds(mesh, i);
                Assert.AreEqual(CityX.WeaponsEditor.StaffBuilder.OrbHeight, renderer.transform.TransformPoint(orb.center).y - prefab.transform.position.y, 0.05f,
                    "the glow is not at the head");
            }
            Assert.AreEqual(1, glowing, "the orb alone should glow");
        }

        /// <summary>"a bit of red light reflect off of it not too much just enough that it is noticeable in the dark": one small red light, at the orb.</summary>
        [Test]
        public void ItsOrbCastsALittleRedLight()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            Light[] lights = prefab.GetComponentsInChildren<Light>(true);
            Assert.AreEqual(1, lights.Length, "the orb casts no light, or more than one");
            Light glow = lights[0];
            Assert.AreEqual(LightType.Point, glow.type);
            Assert.Greater(glow.color.r, 4.0f * Mathf.Max(glow.color.g, glow.color.b), "not red");
            Assert.LessOrEqual(glow.range, 4.0f, "it lights more than what is near the staff");
            Assert.LessOrEqual(glow.intensity, 2.0f, "too bright: a little light, not a lamp");
            Assert.AreEqual(0.0f, Vector3.Distance(glow.transform.position, prefab.GetComponent<WraithStaff>().Tip.position), 0.01f, "not at the orb");
        }

        /// <summary>No player's blow lands on a summon on their side (its master's included); anything else's does.</summary>
        [Test]
        public void ASummonIsSparedItsSidesBlows()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/Character/Wraith.prefab");
            GameObject wraithObject = Object.Instantiate(prefab);
            var master = new GameObject("Master").AddComponent<PlayerVitals>();
            var stranger = new GameObject("Stranger");
            try
            {
                var wraith = wraithObject.GetComponent<Wraith>();
                wraith.Summon(master);
                Opponents.Join(wraith);   // OnEnable does not run in an edit-mode test
                Assert.IsTrue(Opponents.IsSummon(wraithObject));
                Assert.AreEqual(Wraith.SummonedMaxHealth, wraith.Health);

                Assert.AreEqual(HitResponse.Ignored, DamageContext.Strike(wraith, 50.0f, Vector3.zero, 0.0f, DamageKind.Physical, 0.0f, null, master.gameObject),
                    "its summoner's blow landed on it");
                Assert.AreEqual(Wraith.SummonedMaxHealth, wraith.Health);
                Assert.AreEqual(HitResponse.Landed, DamageContext.Strike(wraith, 50.0f, Vector3.zero, 0.0f, DamageKind.Physical, 0.0f, null, stranger),
                    "an enemy's blow did not land on it");
                Assert.Less(wraith.Health, Wraith.SummonedMaxHealth);
            }
            finally
            {
                Opponents.Leave(wraithObject.GetComponent<Wraith>());
                Object.DestroyImmediate(wraithObject);
                Object.DestroyImmediate(master.gameObject);
                Object.DestroyImmediate(stranger);
            }
        }

        private static Bounds OrbBounds(Mesh mesh, int submesh)
        {
            int[] triangles = mesh.GetTriangles(submesh);
            Vector3[] vertices = mesh.vertices;
            var bounds = new Bounds(vertices[triangles[0]], Vector3.zero);
            foreach (int index in triangles)
            {
                bounds.Encapsulate(vertices[index]);
            }
            return bounds;
        }
    }
}
