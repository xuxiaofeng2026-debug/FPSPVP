using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BR
{
    /// <summary>按钮事件桥：把 uGUI 指针事件转成回调，便于触屏按下/抬起语义。</summary>
    public class UiButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerClickHandler, IPointerExitHandler
    {
        public Action onDown;
        public Action onUp;
        public Action onClick;
        public Action onExit;

        public void OnPointerDown(PointerEventData eventData)
        {
            if (onDown != null) onDown();
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (onUp != null) onUp();
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (onClick != null) onClick();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (onExit != null) onExit();
        }
    }

    /// <summary>代码构建 uGUI 的工厂方法集合。</summary>
    public static class UIFactory
    {
        static Font _font;

        public static Font DefaultFont
        {
            get
            {
                if (_font != null) return _font;
                try
                {
                    _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                }
                catch (Exception) { _font = null; }
                if (_font == null)
                {
                    try { _font = Resources.GetBuiltinResource<Font>("Arial.ttf"); }
                    catch (Exception) { _font = null; }
                }
                return _font;
            }
        }

        public static Canvas CreateCanvas(string name, Transform parent, int sortOrder = 0)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortOrder;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();

            if (UnityEngine.Object.FindObjectOfType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem");
                es.transform.SetParent(parent, false);
                es.AddComponent<EventSystem>();
                es.AddComponent<StandaloneInputModule>();
            }
            return canvas;
        }

        public static RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        public static RectTransform Stretch(string name, Transform parent, float left = 0f, float right = 0f, float top = 0f, float bottom = 0f)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
            return rt;
        }

        public static Image Panel(Transform parent, string name, Color color, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size, Sprite sprite = null)
        {
            var rt = Rect(name, parent, anchor, pivot, pos, size);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            img.sprite = sprite != null ? sprite : TexLib.SquareSprite();
            img.type = Image.Type.Simple;
            img.raycastTarget = false;
            return img;
        }

        public static Image FullPanel(Transform parent, string name, Color color)
        {
            var rt = Stretch(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            img.sprite = TexLib.SquareSprite();
            img.raycastTarget = false;
            return img;
        }

        public static Text Label(Transform parent, string name, string text, int fontSize, Color color,
            Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size, TextAnchor align = TextAnchor.MiddleCenter)
        {
            var rt = Rect(name, parent, anchor, pivot, pos, size);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = DefaultFont;
            t.text = text;
            t.fontSize = fontSize;
            t.color = color;
            t.alignment = align;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            t.supportRichText = true;
            return t;
        }

        public static Image Button(Transform parent, string name, string label, Color bg, Color textColor,
            Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size, int fontSize, out UiButton uiButton)
        {
            var rt = Rect(name, parent, anchor, pivot, pos, size);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = TexLib.CircleSprite();
            img.color = bg;
            img.raycastTarget = true;

            var t = Label(rt, "Label", label, fontSize, textColor, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, size, TextAnchor.MiddleCenter);
            t.raycastTarget = false;

            uiButton = rt.gameObject.AddComponent<UiButton>();
            return img;
        }

        public static Image Bar(Transform parent, string name, Color bg, Color fill, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size, out Image fillImage)
        {
            var back = Panel(parent, name, bg, anchor, pivot, pos, size);
            var fillRt = Rect("Fill", back.transform, new Vector2(0f, 0f), new Vector2(0f, 0.5f), Vector2.zero, size);
            fillRt.anchorMin = new Vector2(0f, 0f);
            fillRt.anchorMax = new Vector2(1f, 1f);
            fillRt.offsetMin = Vector2.zero;
            fillRt.offsetMax = Vector2.zero;
            var img = fillRt.gameObject.AddComponent<Image>();
            img.sprite = TexLib.SquareSprite();
            img.color = fill;
            img.type = Image.Type.Filled;
            img.fillMethod = Image.FillMethod.Horizontal;
            img.fillAmount = 1f;
            img.raycastTarget = false;
            fillImage = img;
            return back;
        }

        public static void SetButtonHeld(UiButton b, Action onDown, Action onUp)
        {
            b.onDown = onDown;
            b.onUp = onUp;
            b.onExit = onUp;
        }
    }
}
