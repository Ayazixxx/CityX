using System.Collections.Generic;
using System.Threading.Tasks;
using CityX.Character;
using CityX.Core;
using CityX.Items;
using UnityEngine;

namespace CityX.UI
{
    /// <summary>
    /// The player's characters standing in a row on the conveyor belt the creator makes them on (docs/CHARACTER_SELECT.md): each one dressed,
    /// painted and idling (<see cref="LineupFigure"/>), carried by the belt however far it has run (<see cref="ConveyorBelt.Travel"/>), whoever
    /// runs it: the character list rolling one to the middle, or the creator rolling a new body in behind them. On the creator's stage, with
    /// its belt, sky, lights and camera.
    /// </summary>
    public sealed class BeltLineup : MonoBehaviour
    {
        /// <summary>Half a body's width with its arms down, metres: how far past its middle it is still in sight, and can be clicked.</summary>
        public const float HalfWidth = 0.55f;

        [Header("Wired by CharacterSelectBuilder")]
        public ConveyorBelt Belt;

        [Tooltip("The creator's camera: the row is seen through it.")]
        public Camera View;

        [Tooltip("A player's body (Player.prefab), stripped down to a figure for each character.")]
        public GameObject BodyPrefab;

        [Tooltip("Loaded by the builder: runtime code has no AssetDatabase. The same hair the creator puts on.")]
        public Mesh[] HairStyleMeshes = new Mesh[0];

        public Material HairMaterialAsset;

        [Tooltip("The clothes a figure can wear, by item id. Loaded by the builder, as the hair is.")]
        public Inventory.ItemPrefabEntry[] ClothingPrefabs = new Inventory.ItemPrefabEntry[0];

        private readonly List<CharacterSave> _slots = new List<CharacterSave>();
        private readonly List<GameObject> _figures = new List<GameObject>();

        /// <summary>The eyeball of each slot's figure, for those whose head is one (a cyclops): it looks out at the camera.</summary>
        private readonly List<EyeBall> _eyes = new List<EyeBall>();

        /// <summary>Each slot's painted skin being unpacked on a worker (null: not begun, or no paint).</summary>
        private readonly List<Task<(Color32[] Texels, Color32[] Finish)>> _skins = new List<Task<(Color32[], Color32[])>>();

        /// <summary>The skin textures and materials made for each figure, which go with it: destroying a body leaves them in memory.</summary>
        private readonly List<List<Object>> _drawnIn = new List<List<Object>>();

        /// <summary>How many figures' skins are unpacked ahead of their being made: 5 MB each while they wait.</summary>
        private const int SkinsAhead = 4;
        private Transform _row;

        /// <summary>How far the belt had run (<see cref="ConveyorBelt.Travel"/>) when slot 0 would have stood in the middle of the screen.</summary>
        public float Origin { get; set; }

        /// <summary>How far apart the figures stand, metres (the row's <see cref="BeltLine.Spacing"/>).</summary>
        public float Spacing { get; set; } = BeltLine.WideSpacing;

        /// <summary>How many slots the row has (an emptied one, a character just deleted, still counts).</summary>
        public int Count => _slots.Count;

        /// <summary>The figure in <paramref name="slot"/>, or null (empty, not made yet, or out of the row).</summary>
        public GameObject FigureAt(int slot) => slot >= 0 && slot < _figures.Count ? _figures[slot] : null;

        /// <summary>
        /// Only a figure that comes into sight is still made, not the rest of the row: a new body is being brought in
        /// (CharacterSelect.CreateNew), the row is about to ride off the screen, and a figure costs a frame of 50 to 150 ms to make, which
        /// showed as the body rolled in (owner, 2026-12-11: "the frames often drops as its rolling the blank playermodel into frame").
        /// Until the row is stood again (<see cref="Show"/>).
        /// </summary>
        public bool OnlyInSight { get; set; }

        /// <summary>Stands <paramref name="characters"/> in a row on the belt, the first in slot 0; any figures there were go.</summary>
        public void Show(IReadOnlyList<CharacterSave> characters)
        {
            Clear();
            PaintLayoutUpgrade.Prepare();   // here, on the main thread: the workers unpacking the skins go by it
            if (characters != null)
            {
                foreach (CharacterSave character in characters)
                {
                    _slots.Add(character);
                    _figures.Add(null);
                    _eyes.Add(null);
                    _skins.Add(null);
                    _drawnIn.Add(null);
                }
            }
            // Those in sight at once; the rest one a frame (MakeOneMissing), so opening a long row does not stall. Never under a stage that is
            // down: a figure would wake when it comes up, after it was stripped, and start the sounds its strip took away.
            for (int slot = 0; slot < _slots.Count && isActiveAndEnabled; slot++)
            {
                if (InSight(Along(slot)))
                {
                    BeginSkin(slot);   // all of them at once, then each waits for its own
                }
            }
            for (int slot = 0; slot < _slots.Count && isActiveAndEnabled; slot++)
            {
                if (InSight(Along(slot)))
                {
                    Make(slot);
                }
            }
            Place();
        }

        /// <summary>Where <paramref name="slot"/> stands now, metres from the middle of the screen, positive to its right.</summary>
        public float Along(int slot)
        {
            float run = Belt != null ? Belt.Travel - Origin : -Origin;
            return slot * Spacing + run;
        }

        /// <summary>Whether something standing <paramref name="along"/> the belt is (at least partly) on the screen.</summary>
        public bool InSight(float along) => Mathf.Abs(along) - HalfWidth < BeltIntro.EdgeOfScreen(View);

        /// <summary>The character in <paramref name="slot"/> leaves the row (deleted): its slot stays, empty, so nobody else moves.</summary>
        public void Empty(int slot)
        {
            if (slot < 0 || slot >= _slots.Count)
            {
                return;
            }
            _slots[slot] = null;
            Remove(slot);
        }

        /// <summary>The figure in <paramref name="slot"/> made again for <paramref name="character"/> (its look changed: redrawn).</summary>
        public void Remake(int slot, CharacterSave character)
        {
            if (slot < 0 || slot >= _slots.Count)
            {
                return;
            }
            _slots[slot] = character;
            Remove(slot);
            _skins[slot] = null;
            Make(slot);
            Place();
        }

        /// <summary>Takes away every figure standing left of <paramref name="along"/> (out of sight: a new body is about to be rolled in there).</summary>
        public void ClearLeftOf(float along)
        {
            for (int slot = 0; slot < _slots.Count; slot++)
            {
                if (Along(slot) < along)
                {
                    _slots[slot] = null;
                    Remove(slot);
                }
            }
        }

        /// <summary>Where the leftmost figure in sight stands, metres from the middle; 0 with none in sight.</summary>
        public float LeftmostInSight()
        {
            float leftmost = 0.0f;
            for (int slot = 0; slot < _slots.Count; slot++)
            {
                float along = Along(slot);
                if (_slots[slot] != null && InSight(along))
                {
                    leftmost = Mathf.Min(leftmost, along);
                }
            }
            return leftmost;
        }

        /// <summary>The slot of the figure under <paramref name="screenPosition"/> (pixels), or -1.</summary>
        public int SlotUnder(Vector2 screenPosition)
        {
            if (View == null)
            {
                return -1;
            }
            for (int slot = 0; slot < _figures.Count; slot++)
            {
                GameObject figure = _figures[slot];
                if (figure == null)
                {
                    continue;
                }
                Transform at = figure.transform;
                Vector3 low = View.WorldToScreenPoint(at.TransformPoint(new Vector3(HalfWidth, 0.0f, 0.0f)));
                Vector3 high = View.WorldToScreenPoint(at.TransformPoint(new Vector3(-HalfWidth, BodyRig.StandingHeight, 0.0f)));
                if (low.z <= 0.0f || high.z <= 0.0f)
                {
                    continue;
                }
                Rect box = Rect.MinMaxRect(Mathf.Min(low.x, high.x), Mathf.Min(low.y, high.y), Mathf.Max(low.x, high.x), Mathf.Max(low.y, high.y));
                if (box.Contains(screenPosition))
                {
                    return slot;
                }
            }
            return -1;
        }

        /// <summary>Every figure gone and the row empty.</summary>
        public void Clear()
        {
            for (int slot = 0; slot < _figures.Count; slot++)
            {
                Remove(slot);
            }
            _slots.Clear();
            _figures.Clear();
            _eyes.Clear();
            _skins.Clear();
            _drawnIn.Clear();
            OnlyInSight = false;
        }

        private void OnDisable()
        {
            Clear();
        }

        private void LateUpdate()
        {
            MakeOneMissing();
            Place();
        }

        /// <summary>
        /// The figure nearest the middle that is still to be made, if any: one a frame, once a worker has unpacked its skin (at once if it is in sight). The
        /// next few nearest have theirs begun.
        /// </summary>
        private void MakeOneMissing()
        {
            if (OnlyInSight)
            {
                for (int slot = 0; slot < _slots.Count; slot++)
                {
                    if (_slots[slot] != null && _figures[slot] == null && InSight(Along(slot)))
                    {
                        Make(slot);
                        break;
                    }
                }
                return;
            }
            for (int ahead = 0; ahead < SkinsAhead; ahead++)
            {
                int next = NearestMissing(begun: false);
                if (next < 0 || Unpacking() >= SkinsAhead)
                {
                    break;
                }
                BeginSkin(next);
            }
            int nearest = NearestMissing(begun: true);
            if (nearest >= 0 && (_skins[nearest].IsCompleted || InSight(Along(nearest))))
            {
                Make(nearest);
            }
        }

        private int Unpacking()
        {
            int count = 0;
            for (int slot = 0; slot < _slots.Count; slot++)
            {
                if (_skins[slot] != null && _figures[slot] == null)
                {
                    count++;
                }
            }
            return count;
        }

        /// <summary>The slot nearest the middle with a character and no figure yet, whose skin has been begun or has not; -1 for none.</summary>
        private int NearestMissing(bool begun)
        {
            int nearest = -1;
            for (int slot = 0; slot < _slots.Count; slot++)
            {
                if (_slots[slot] != null && _figures[slot] == null && (_skins[slot] != null) == begun
                    && (nearest < 0 || Mathf.Abs(Along(slot)) < Mathf.Abs(Along(nearest))))
                {
                    nearest = slot;
                }
            }
            return nearest;
        }

        private void BeginSkin(int slot)
        {
            CharacterSave character = _slots[slot];
            if (character != null && _skins[slot] == null)
            {
                _skins[slot] = Task.Run(() =>
                {
                    Color32[] texels = BodyPaint.Unpack(character.GetPaint(), out Color32[] finish);
                    return (texels, finish);
                });
            }
        }

        /// <summary>
        /// Each figure where the belt has carried it. The stage's cameras look back along -Z, so the screen's right is its -X. A figure more than
        /// one place past the edge of the screen is put to sleep (owner, 2026-12-02: "improve framerate on character select screen"): every
        /// character is made, one a frame, and forty of them idling, skinned and keeping their coats off their legs out of sight cost the screen
        /// 15 ms a frame. One place's warning lets it settle into its idle before it is seen.
        /// </summary>
        private void Place()
        {
            for (int slot = 0; slot < _figures.Count; slot++)
            {
                GameObject figure = _figures[slot];
                if (figure != null)
                {
                    float along = Along(slot);
                    figure.transform.localPosition = new Vector3(-along, 0.0f, 0.0f);
                    bool awake = KeptGoing(along);
                    if (figure.activeSelf != awake)
                    {
                        figure.SetActive(awake);
                    }
                    if (awake && _eyes[slot] != null && View != null)
                    {
                        _eyes[slot].LookOutAt(View.transform.position, figure.transform.forward);
                    }
                }
            }
        }

        /// <summary>Whether a figure standing <paramref name="along"/> the belt is kept going: on the screen, or within a place of it.</summary>
        public bool KeptGoing(float along) => InSight(Mathf.Max(0.0f, Mathf.Abs(along) - Spacing));

        private void Remove(int slot)
        {
            if (slot < _figures.Count && _figures[slot] != null)
            {
                // Put to sleep first: what it wears has nothing to put right on a body that is going with it (WornBodyCover cuts the skin of
                // a body that is awake; a row of twenty going at once spent 30 ms giving their feet back).
                _figures[slot].SetActive(false);
                Destroy(_figures[slot]);
                _figures[slot] = null;
                _eyes[slot] = null;
            }
            if (slot < _drawnIn.Count && _drawnIn[slot] != null)
            {
                foreach (Object made in _drawnIn[slot])
                {
                    Destroy(made);
                }
                _drawnIn[slot] = null;
            }
        }

        // --- a figure ---

        /// <summary>Phase apart in the idle from one slot to the next, so neighbours never breathe together.</summary>
        private const float PhaseStep = 0.37f;

        private void Make(int slot)
        {
            CharacterSave character = _slots[slot];
            if (character == null || _figures[slot] != null || BodyPrefab == null)
            {
                return;
            }
            if (_row == null)
            {
                _row = new GameObject("Lineup") { layer = gameObject.layer }.transform;
                _row.SetParent(transform, false);
            }
            GameObject body = Instantiate(BodyPrefab, _row);
            if (body.TryGetComponent(out CharacterIdentity identity))
            {
                identity.StandBy();   // only looked at: left the character last played, it saved that one as it was over whatever the pencil had changed
            }
            body.name = $"Figure_{slot}_{character.Name}";
            body.transform.localPosition = new Vector3(-Along(slot), 0.0f, 0.0f);
            body.transform.localRotation = Quaternion.identity;
            StripWorldComponents(body);
            BeginSkin(slot);
            _drawnIn[slot] = ApplyCosmetics(body, character, _skins[slot].Result);
            _skins[slot] = null;   // let go of: the texture has it now
            PutOnClothes(body, character);
            foreach (Transform part in body.GetComponentsInChildren<Transform>(true))
            {
                part.gameObject.layer = gameObject.layer;   // the clothes too: the stage's camera sees only its own layer
            }
            Animator animator = body.GetComponentInChildren<Animator>(true);
            if (animator != null)
            {
                body.AddComponent<LineupFigure>().Begin(animator, slot * PhaseStep);
            }
            _eyes[slot] = EyeBall.On(body);
            _figures[slot] = body;
        }

        /// <summary>
        /// Leaves a figure that only stands and idles: nothing that would walk it, swing, ragdoll, collide, count play time, save or make a
        /// sound. Dependants before what they depend on, or Unity refuses to remove a component another still needs: PlayerLocomotion,
        /// PlayerClimbing and GrappleSwing need the CharacterController, PlayerAnimationDriver needs MeleeAttacker.
        /// </summary>
        private static void StripWorldComponents(GameObject body)
        {
            Strip<PlayerInputReader>(body);
            Strip<PlayerLocomotion>(body);
            Strip<PlayerClimbing>(body);
            Strip<PlayerVaulting>(body);
            Strip<WallStick>(body);
            Strip<GrappleSwing>(body);
            Strip<CharacterController>(body);
            Strip<PlayerAnimationDriver>(body);
            Strip<MeleeAttacker>(body);
            Strip<Ragdoll>(body);
            Strip<CharacterIdentity>(body);
            Strip<PlayerVitals>(body);
            Strip<Joint>(body);
            Strip<Rigidbody>(body);
            Strip<Collider>(body);
            // PlayerAudio starts its looping city air in its own Awake, inside Instantiate: the source it made goes too.
            Strip<PlayerAudio>(body);
            Strip<AudioSource>(body);
        }

        private static void Strip<T>(GameObject root) where T : Component
        {
            foreach (T found in root.GetComponentsInChildren<T>(includeInactive: true))
            {
                Destroy(found);
            }
        }

        /// <summary>
        /// The character's paint, skin and hair, as CharacterIdentity puts them on the body played, but not by that component: it also counts
        /// play time and saves, and a character looked at in a list is not being played.
        /// </summary>
        /// <returns>The textures and materials made for it.</returns>
        private List<Object> ApplyCosmetics(GameObject body, CharacterSave character, (Color32[] Texels, Color32[] Finish) skin)
        {
            SpeciesBody.Wear(body, character.Species);   // before the paint, which its tail wears too
            FaceParts.Wear(body, character.Face);
            Texture2D atlas = skin.Texels != null ? BodyPaint.Worn(skin.Texels) : null;
            Texture2D finish = atlas != null && skin.Finish != null ? BodyPaint.WornFinish(skin.Finish) : null;

            var made = new List<Object>();
            if (atlas != null) made.Add(atlas);
            if (finish != null) made.Add(finish);
            foreach (Renderer renderer in BodySurface.Renderers(body.transform))
            {
                Material instance = renderer.material;
                if (instance == null)
                {
                    continue;
                }
                made.Add(instance);
                if (atlas != null)
                {
                    if (instance.HasProperty("_BaseMap")) instance.SetTexture("_BaseMap", atlas);
                    instance.mainTexture = atlas;
                    PaintFinish.Wear(instance, finish);
                    if (instance.HasProperty("_BaseColor")) instance.SetColor("_BaseColor", Color.white);
                    if (instance.HasProperty("_Color")) instance.SetColor("_Color", Color.white);
                }
                else
                {
                    if (instance.HasProperty("_BaseColor")) instance.SetColor("_BaseColor", character.Skin);
                    if (instance.HasProperty("_Color")) instance.SetColor("_Color", character.Skin);
                }
            }

            Transform head = TransformSearch.FindDeep(body.transform, "head");
            if (head != null && HairStyleMeshes != null && HairStyleMeshes.Length > 0)
            {
                var hair = body.AddComponent<CharacterHair>();
                hair.Head = head;
                hair.StyleMeshes = HairStyleMeshes;
                hair.HairMaterial = HairMaterialAsset;
                hair.SetStyle(string.IsNullOrEmpty(character.HairStyle) ? "none" : character.HairStyle);
                hair.SetColour(character.HairColour);
                hair.SetBeard(string.IsNullOrEmpty(character.Beard) ? CharacterHair.None : character.Beard);
            }
            return made;
        }

        /// <summary>
        /// The character's saved clothes, each put on by its own OnEquip, which only dresses the body, as the game puts them on. After the
        /// paint: painting recolours every renderer under the body. As one change of outfit (OutfitChange): the clothes are made one mesh
        /// and the skin under them cut away once, with the last on, not again with each.
        /// </summary>
        private void PutOnClothes(GameObject body, CharacterSave character)
        {
            if (character.Wearing == null)
            {
                return;
            }
            OutfitChange.Begin();
            try
            {
                foreach (string itemId in character.Wearing)
                {
                    bool clothing = ItemRegistry.TryGet(itemId, out ItemDefinition definition) && definition.IsWearable;
                    GameObject prefab = clothing ? ClothingPrefab(itemId) : null;
                    if (prefab == null)
                    {
                        continue;
                    }
                    GameObject worn = Instantiate(prefab, body.transform, false);
                    var equippable = worn.GetComponent<IEquippableItem>();
                    if (equippable == null)
                    {
                        Destroy(worn);
                        continue;
                    }
                    equippable.OnEquip(body, Inventory.WornData(character, itemId));   // a pressed shirt with its print
                    foreach (Collider pickup in worn.GetComponentsInChildren<Collider>(true))
                    {
                        pickup.enabled = false;
                    }
                }
            }
            finally
            {
                OutfitChange.End();
            }
        }

        private GameObject ClothingPrefab(string itemId)
        {
            foreach (Inventory.ItemPrefabEntry entry in ClothingPrefabs)
            {
                if (entry.ItemId == itemId)
                {
                    return entry.Prefab;
                }
            }
            return null;
        }
    }
}
