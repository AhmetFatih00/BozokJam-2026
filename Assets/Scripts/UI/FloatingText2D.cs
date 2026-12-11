using UnityEngine;
using UnityEngine.UI;

namespace KullerinYolu.UI
{
    public class FloatingText2D : MonoBehaviour
    {
        private Text uiText;
        private float lifetime = 1.4f;
        private float timer;
        private Color startColor;
        private static Font cachedFont;

        public static void ResetStaticState()
        {
            cachedFont = null;
        }

        private static Font GetFont()
        {
            if (cachedFont == null)
            {
                cachedFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }
            return cachedFont;
        }

        public static void Spawn(Vector3 worldPosition, string message, Color color, float duration = 1.4f)
        {
            if (string.IsNullOrEmpty(message)) return;

            GameObject go = new GameObject("FloatingText2D");
            go.transform.position = worldPosition;

            Canvas canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 50;

            RectTransform rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(460f, 90f);
            go.transform.localScale = Vector3.one * 0.015f;

            GameObject txtObj = new GameObject("Label");
            txtObj.transform.SetParent(go.transform, false);
            RectTransform txtRt = txtObj.AddComponent<RectTransform>();
            txtRt.anchorMin = Vector2.zero;
            txtRt.anchorMax = Vector2.one;
            txtRt.offsetMin = Vector2.zero;
            txtRt.offsetMax = Vector2.zero;

            Text text = txtObj.AddComponent<Text>();
            text.font = GetFont();
            text.fontSize = 26;
            text.fontStyle = FontStyle.Bold;
            text.alignment = TextAnchor.MiddleCenter;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.color = color;
            text.text = message;

            Outline outline = txtObj.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.9f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);

            FloatingText2D ft = go.AddComponent<FloatingText2D>();
            ft.uiText = text;
            ft.lifetime = Mathf.Max(0.4f, duration);
            ft.startColor = color;
        }

        private void Update()
        {
            timer += Time.deltaTime;
            transform.position += Vector3.up * (0.55f * Time.deltaTime);

            if (uiText != null && timer > lifetime * 0.55f)
            {
                float fadeT = Mathf.InverseLerp(lifetime * 0.55f, lifetime, timer);
                Color c = startColor;
                c.a = Mathf.Lerp(startColor.a, 0f, fadeT);
                uiText.color = c;
            }

            if (timer >= lifetime)
            {
                Destroy(gameObject);
            }
        }
    }
}
