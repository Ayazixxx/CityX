using CityX.Character;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CityX.UI
{
    /// <summary>A knob on the box round a part of the face (FacePlacing): pressed, it is in hand, and the creator's own mouse drags it until it is let go.</summary>
    public sealed class FaceKnob : MonoBehaviour, IPointerDownHandler, IPointerEnterHandler, IPointerExitHandler
    {
        public CharacterCreator Creator;

        public CharacterCreator.Knob Does;

        [Tooltip("Its picture.")]
        public RawImage Face;

        public bool Pointed { get; private set; }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (Creator != null && eventData.button == PointerEventData.InputButton.Left)
            {
                Creator.TakeAKnob(Does, eventData.position);
            }
        }

        public void OnPointerEnter(PointerEventData eventData) => Pointed = true;

        public void OnPointerExit(PointerEventData eventData) => Pointed = false;

        private void Awake()
        {
            Face.texture = ToolIcons.Build(Does == CharacterCreator.Knob.Turn ? ToolIcons.Turn : ToolIcons.Resize);   // (a picture made in code is not saved with the scene)
        }

        private void OnDestroy() => Destroy(Face.texture);

        private void OnDisable() => Pointed = false;
    }
}
