using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace LayerLatte
{
    public class Clicker : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerClickHandler
    {
        public Action Handler;
        public bool Interactable = true;
        Vector3 baseScale = Vector3.one;

        public void OnPointerDown(PointerEventData eventData)
        {
            if (!Interactable) return;
            baseScale = transform.localScale;
            transform.localScale = baseScale * 0.94f;
            if (AudioManager.I != null) AudioManager.I.Click();
            Haptics.Pulse(10);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            StopAllCoroutines();
            StartCoroutine(Tweens.Scale(transform, baseScale.x, Tweens.PressUp, true, Tweens.OutBack));
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (Interactable && Handler != null) Handler();
        }
    }
}
