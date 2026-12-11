using System;
using UnityEngine;
using KullerinYolu.Player;

namespace KullerinYolu.Chapters
{
    [RequireComponent(typeof(BoxCollider2D))]
    public class StoryTriggerZone2D : MonoBehaviour
    {
        private Action onTriggered;
        private bool triggered;
        private bool oneShot = true;

        public void Configure(Vector2 size, Action callback, bool triggerOnce = true)
        {
            BoxCollider2D box = GetComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = size;
            onTriggered = callback;
            oneShot = triggerOnce;
            triggered = false;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (oneShot && triggered) return;
            if (other == null) return;

            KnightController2D knight = other.GetComponent<KnightController2D>();
            if (knight == null) return;

            triggered = true;
            onTriggered?.Invoke();
        }
    }
}
