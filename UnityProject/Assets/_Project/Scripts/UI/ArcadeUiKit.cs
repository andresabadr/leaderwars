using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using Fighter.Core;

namespace Fighter.UI
{
    public class SpringHoverEffect : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
    {
        public Vector3 RestScale = Vector3.one;
        public Vector3 HoverScale = new Vector3(1.06f, 1.06f, 1f);
        private Vector3 _target;
        private Vector3 _vel;

        private void Awake() => _target = RestScale;
        public void OnPointerEnter(PointerEventData e) => _target = HoverScale;
        public void OnPointerExit(PointerEventData e) => _target = RestScale;
        public void OnSelect(BaseEventData e) => _target = HoverScale;
        public void OnDeselect(BaseEventData e) => _target = RestScale;

        private void Update()
        {
            transform.localScale = CurveTween.SpringDamp(transform.localScale, _target, ref _vel, 220f, 16f, Time.unscaledDeltaTime);
        }
    }

    public static class ArcadeUiKit
    {
        private static Font _cachedFont;
        public static Font DefaultFont => _cachedFont != null ? _cachedFont : (_cachedFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));

        public static readonly Color ColCarbon = new Color(0.045f, 0.062f, 0.115f, 0.94f);
        public static readonly Color ColGold = new Color(1.00f, 0.82f, 0.20f, 1f);
        public static readonly Color ColCyan = new Color(0.20f, 0.88f, 1.00f, 1f);
        public static readonly Color ColCrimson = new Color(0.92f, 0.18f, 0.24f, 1f);
        public static readonly Color ColMint = new Color(0.22f, 0.92f, 0.56f, 1f);

        public static Canvas CreateArcadeCanvas(Transform parent, string name = "ArcadeCanvas25D")
        {
            if (Object.FindAnyObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem");
                es.AddComponent<EventSystem>();
                es.AddComponent<InputSystemUIInputModule>();
            }

            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            var canvas = go.AddComponent<Canvas>();
            if (Camera.main != null)
            {
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = Camera.main;
                canvas.planeDistance = 2.0f;
            }
            else
            {
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            }
            canvas.sortingOrder = 100;

            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        public static void SetRect(RectTransform rt, Vector2 min, Vector2 max)
        {
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        public static Image MakeBox(Transform parent, string name, Vector2 min, Vector2 max, Color col, Sprite spr = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            SetRect(go.AddComponent<RectTransform>(), min, max);
            var img = go.AddComponent<Image>();
            img.sprite = spr;
            img.color = col;
            return img;
        }

        public static Image MakeBar(Transform parent, string name, Vector2 min, Vector2 max, Color col, Image.OriginHorizontal origin)
        {
            var tex = Texture2D.whiteTexture;
            var spr = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f));
            var img = MakeBox(parent, name, min, max, col, spr);
            img.type = Image.Type.Filled;
            img.fillMethod = Image.FillMethod.Horizontal;
            img.fillOrigin = (int)origin;
            img.fillAmount = 1f;
            return img;
        }

        public static Text MakeText(Transform parent, string name, string content, int size, TextAnchor align, Color col, Vector2 min, Vector2 max, bool outline = true)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            SetRect(go.AddComponent<RectTransform>(), min, max);
            var t = go.AddComponent<Text>();
            t.font = DefaultFont;
            t.text = content;
            t.fontSize = size;
            t.fontStyle = FontStyle.Bold;
            t.alignment = align;
            t.color = col;
            if (outline)
            {
                var o = go.AddComponent<Outline>();
                o.effectColor = new Color(0f, 0f, 0f, 0.85f);
                o.effectDistance = new Vector2(2f, -2f);
            }
            return t;
        }

        public static Button MakeArcadeButton(Transform parent, string name, string label, int size, Color bgCol, Vector2 min, Vector2 max, UnityEngine.Events.UnityAction onClick, Sprite spr = null, bool addSpring = true)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            SetRect(go.AddComponent<RectTransform>(), min, max);
            var img = go.AddComponent<Image>();
            img.sprite = spr;
            img.color = spr != null ? Color.white : bgCol;
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.navigation = new Navigation { mode = Navigation.Mode.None };
            btn.onClick.AddListener(onClick);
            if (addSpring) go.AddComponent<SpringHoverEffect>();

            var txt = MakeText(go.transform, "Label", label, size, TextAnchor.MiddleCenter, Color.white, Vector2.zero, Vector2.one, true);
            txt.raycastTarget = false;
            return btn;
        }
    }
}
