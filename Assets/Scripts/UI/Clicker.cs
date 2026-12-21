using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;

namespace LayerLatte
{
    public class Clicker : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerClickHandler
    {
        public Action Handler;
        public bool Interactable = true;
        Vector3 restScale;
        Coroutine release;
        bool pressed;

        public void OnPointerDown(PointerEventData eventData)
        {
            if (!Interactable || pressed) return;
            if (release != null)
            {
                StopCoroutine(release);
                release = null;
            }
            else restScale = transform.localScale;
            pressed = true;
            transform.localScale = restScale * 0.94f;
            if (AudioManager.I != null) AudioManager.I.Click();
            Haptics.Pulse(10);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (!pressed) return;
            pressed = false;
            release = StartCoroutine(ReturnToRest());
        }

        IEnumerator ReturnToRest()
        {
            Vector3 from = transform.localScale;
            yield return Tweens.Run(Tweens.PressUp, true,
                t => transform.localScale = Vector3.LerpUnclamped(from, restScale, t), Tweens.OutBack);
            release = null;
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (Interactable && Handler != null) Handler();
        }

        void OnDisable()
        {
            if (pressed || release != null) transform.localScale = restScale;
            if (release != null) StopCoroutine(release);
            release = null;
            pressed = false;
        }
    }
}
