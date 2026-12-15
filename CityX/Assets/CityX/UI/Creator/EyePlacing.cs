using System;
using CityX.Character;
using CityX.Core;
using UnityEngine;
using UnityEngine.UI;

namespace CityX.UI
{
    /// <summary>
    /// The FACE tab's two sliders for where the eyes are (FacePage): how far apart and how high, both eyes at once. An eye dragged on the head
    /// itself (CharacterCreator.TakeAnEye) moves them too, and only while this page is up.
    /// </summary>
    public sealed class EyePlacing : MonoBehaviour
    {
        public CharacterCreator Creator;

        public Slider Apart, Height;

        private CanvasGroup[] _pages;

        private void Awake()
        {
            _pages = GetComponentsInParent<CanvasGroup>(true);
            Apart.onValueChanged.AddListener(OnMoved);
            Height.onValueChanged.AddListener(OnMoved);
        }

        private void OnMoved(float _)
        {
            if (Creator != null)
            {
                Creator.PlaceEyes(Mathf.RoundToInt(Apart.value), Mathf.RoundToInt(Height.value));
            }
        }

        private void Update()
        {
            if (Creator == null)
            {
                return;
            }
            FaceLook face = Creator.Face;
            bool worn = face.Eyes != Eyes.None;
            Creator.EyesCanBeMoved = worn && Array.TrueForAll(_pages, page => page.interactable);
            Apart.interactable = Height.interactable = worn;
            Apart.SetValueWithoutNotify(face.EyesApart);
            Height.SetValueWithoutNotify(face.EyesUp);
        }
    }
}
