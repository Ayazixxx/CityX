#if UNITY_EDITOR
using CityX.Character;
using CityX.Core;
using CityX.Items;
using CityX.Weapons;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>The game's own body with a face and a drink in its hand, to drink it (docs/PHIZZ_CAN.md).</summary>
    internal sealed class DrinkStage
    {
        public readonly GameObject Body;
        public readonly HeldDrink Drink;
        public readonly Drinker Drinker;
        public readonly PlayerLocomotion Locomotion;
        public readonly Transform Head;

        private readonly GameObject _ground;

        /// <summary>A body at <paramref name="at"/> holding <paramref name="drink"/> (its prefab's name), as its owner or as another player's copy.</summary>
        public DrinkStage(Vector3 at, string species, FaceLook look, string drink, bool copy = false)
        {
            _ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _ground.transform.position = at + Vector3.down * 0.55f;
            _ground.transform.localScale = new Vector3(6.0f, 1.0f, 6.0f);
            Body = Object.Instantiate(Load("Character/Player"), at, Quaternion.identity);
            Body.GetComponent<PlayerInputReader>().enabled = false;
            Drinker = Body.GetComponent<Drinker>() ?? Body.AddComponent<Drinker>();
            Locomotion = Body.GetComponent<PlayerLocomotion>();
            SpeciesBody.Wear(Body, species);
            FaceParts.Wear(Body, look);
            Head = BodySurface.Head(Body.transform).transform;
            Drink = Object.Instantiate(Load("Weapons/Cans/" + drink), at + Vector3.up * 5.0f, Quaternion.identity).GetComponent<HeldDrink>();
            if (copy) Drink.MountCosmetic(Body);
            else Drink.OnEquip(Body, ItemInstanceData.None);
        }

        /// <summary>A face with that mouth, and over it the nose that stands out, which what is held to the mouth has to pass.</summary>
        public static FaceLook With(string mouth, int up = 0, int size = 0)
        {
            FaceLook look = FaceLook.None;
            look.Nose = Noses.Human;
            (look.Mouth, look.MouthUp, look.MouthSize) = (mouth, up, size);
            return look;
        }

        private static GameObject Load(string path) => UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CityX/" + path + ".prefab");

        /// <summary>A frame standing still.</summary>
        public void Stand() => Locomotion.Tick(new LocomotionInput(), 1.0f / 60.0f);

        public void Destroy()
        {
            if (Drink != null) Object.Destroy(Drink.gameObject);
            Object.Destroy(Body);
            Object.Destroy(_ground);
            foreach (DroppedCan dropped in Object.FindObjectsByType<DroppedCan>(FindObjectsSortMode.None))
            {
                Object.Destroy(dropped.gameObject);
            }
        }
    }
}
#endif
