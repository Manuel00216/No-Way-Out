using UnityEngine;
using UnityEngine.EventSystems;

namespace HollowHalls
{
    public sealed class MainMenuPointer : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler
    {
        [SerializeField] MainMenuController controller;
        [SerializeField] int index;

        public void Configure(MainMenuController owner, int buttonIndex)
        {
            controller = owner;
            index = buttonIndex;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            controller?.Focus(index, false);
            controller?.SetPointerHover(index, true);
        }

        public void OnPointerExit(PointerEventData eventData) => controller?.SetPointerHover(index, false);
        public void OnSelect(BaseEventData eventData) => controller?.Focus(index, false);
    }
}
