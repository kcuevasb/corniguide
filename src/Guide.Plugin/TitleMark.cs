using System;
using System.Diagnostics;
using BepInEx.Logging;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Guide.Plugin
{
    /// <summary>
    /// The mod's mark and version on the title screen, built from a copy of Team Cherry's so
    /// the number keeps their font, size, place and fades.
    /// </summary>
    internal sealed class TitleMark
    {
        // Measured on Team Cherry's mark at 3840x2160: its box is 199 high. Their
        // name is drawn inside their logo image, so ours is set in Calibri Bold, a close match.
        private const float Box = 199;
        private const float LogoTop = 0.046f, LogoHeight = 0.673f, NameCentre = 0.874f, NameSize = 45, NameStretch = 1.1f;

        private readonly Art art;
        private readonly string version;
        private readonly ManualLogSource log;
        private GameObject mark;
        private UIManager failedFor;
        private float nextTry;

        public TitleMark(Art art, string version, ManualLogSource log)
        {
            this.art = art;
            this.version = version;
            this.log = log;
        }

        /// <summary>
        /// Call every frame; the menu is rebuilt whenever the game recreates it. Searching the
        /// scenes for the menu is costly, so it is only done on the title screen.
        /// </summary>
        public void Keep(string scene)
        {
            if (mark != null || !scene.StartsWith("Menu") || Time.unscaledTime < nextTry) return;
            nextTry = Time.unscaledTime + 1;
            var menu = Object.FindFirstObjectByType<UIManager>();
            if (menu == null || menu == failedFor || menu.mainMenuScreen == null) return;
            try
            {
                var watch = Stopwatch.StartNew();
                mark = Add(menu.mainMenuScreen.transform);
                log.LogInfo("Title mark built in " + watch.ElapsedMilliseconds + " ms");
            }
            catch (Exception error)
            {
                failedFor = menu;
                log.LogError("Cannot add the title mark: " + error);
            }
        }

        private GameObject Add(Transform screen)
        {
            var studio = screen.Find("TeamCherryLogo") as RectTransform
                ?? throw new InvalidOperationException("the title screen has no TeamCherryLogo");
            var copy = Object.Instantiate(studio.gameObject, screen);
            try
            {
                Dress(copy);
                return copy;
            }
            catch
            {
                // A half-made copy would sit on the screen as a second Team Cherry logo.
                Object.Destroy(copy);
                throw;
            }
        }

        private void Dress(GameObject copy)
        {
            copy.name = "ShakraguideMark";

            // Whatever would swap the copy's picture or write the game's version back.
            foreach (var language in copy.GetComponents<LogoLanguage>()) Object.DestroyImmediate(language);
            foreach (var setter in copy.GetComponentsInChildren<SetVersionNumber>(true)) Object.DestroyImmediate(setter);
            for (var i = copy.transform.childCount - 1; i >= 0; i--)
                if (copy.transform.GetChild(i).name != "VersionNumber")
                    Object.DestroyImmediate(copy.transform.GetChild(i).gameObject);

            var box = (RectTransform)copy.transform;
            // Their place mirrored: the same height, as far from the right edge as theirs is from the left.
            Vector2 low = box.anchorMin, high = box.anchorMax, pivot = box.pivot, position = box.anchoredPosition;
            box.anchorMin = new Vector2(1 - high.x, low.y);
            box.anchorMax = new Vector2(1 - low.x, high.y);
            box.pivot = new Vector2(1 - pivot.x, pivot.y);
            box.anchoredPosition = new Vector2(-position.x, position.y);
            // Their picture only gives the copy its place and size.
            copy.GetComponent<Image>().enabled = false;

            var number = copy.GetComponentInChildren<Text>(true)
                ?? throw new InvalidOperationException("TeamCherryLogo has no version number");
            number.text = version;

            var height = box.rect.height;
            var texture = art.Get("logo");
            if (texture != null)
            {
                var picture = Child<Image>(box, "Logo");
                picture.sprite = Picture(texture);
                var size = new Vector2(height * LogoHeight * texture.width / texture.height, height * LogoHeight);
                Place(picture.rectTransform, new Vector2(0.5f, 1), size, height * LogoTop);
            }

            var name = Child<Text>(box, "Name");
            name.font = Fonts.Title;
            name.fontStyle = FontStyle.Bold;
            name.fontSize = Mathf.RoundToInt(height * NameSize / Box);
            name.alignment = TextAnchor.MiddleCenter;
            name.horizontalOverflow = HorizontalWrapMode.Overflow;
            name.verticalOverflow = VerticalWrapMode.Overflow;
            name.color = number.color;
            name.text = "shakraguide";
            Place(name.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(box.rect.width, height * 0.3f), height * NameCentre);
            name.rectTransform.localScale = new Vector3(1, NameStretch, 1);
        }

        private Sprite logo;

        /// <summary>One sprite for every rebuild of the menu, not a new one each time.</summary>
        private Sprite Picture(Texture2D texture) =>
            logo != null ? logo : logo = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height),
                new Vector2(0.5f, 0.5f));

        private static T Child<T>(Transform parent, string name) where T : Graphic
        {
            // The menu camera only draws its own layer.
            var child = new GameObject(name, typeof(RectTransform)) { layer = parent.gameObject.layer };
            child.transform.SetParent(parent, false);
            var graphic = child.AddComponent<T>();
            graphic.raycastTarget = false;
            return graphic;
        }

        /// <summary>Centred under the top edge of the parent, the given distance down.</summary>
        private static void Place(RectTransform rect, Vector2 pivot, Vector2 size, float down)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1);
            rect.pivot = pivot;
            rect.sizeDelta = size;
            rect.anchoredPosition = new Vector2(0, -down);
        }
    }
}
