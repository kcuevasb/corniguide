using System;
using System.Linq;
using System.Reflection;
using BepInEx.Logging;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Guide.Plugin
{
    /// <summary>
    /// Adds a KEPA button to the title menu's Extras screen, copied from one already there
    /// so it looks and behaves like the game's own.
    /// </summary>
    internal sealed class ExtrasButton
    {
        private readonly ManualLogSource log;
        private readonly Action open;
        private MenuButton button;
        private UIManager failedFor;
        private float nextTry;

        public ExtrasButton(ManualLogSource log, Action open)
        {
            this.log = log;
            this.open = open;
        }

        /// <summary>Call every frame; the menu is rebuilt whenever the game recreates it.</summary>
        public void Keep()
        {
            if (button != null || Time.unscaledTime < nextTry) return;
            nextTry = Time.unscaledTime + 1;
            var ui = Object.FindFirstObjectByType<UIManager>();
            if (ui == null || ui == failedFor || ui.extrasMenuScreen == null) return;
            try
            {
                button = Add(ui.extrasMenuScreen);
            }
            catch (Exception error)
            {
                failedFor = ui;
                log.LogError("Cannot add KEPA to Extras: " + error);
            }
        }

        private MenuButton Add(MenuScreen screen)
        {
            var buttons = screen.GetComponentsInChildren<MenuButton>(true);
            // By name: the screen also holds the buttons of its hidden save import prompt.
            var template = buttons.FirstOrDefault(b => b.name == "CreditsButton")
                ?? throw new InvalidOperationException("Extras has no credits button to copy; found "
                    + string.Join(", ", buttons.Select(b => b.name)));
            var parent = template.transform.parent;
            Describe(screen.transform, 0);

            var copy = Object.Instantiate(template.gameObject, parent);
            copy.name = "KepaButton";
            copy.transform.SetSiblingIndex(template.transform.GetSiblingIndex() + 1);

            // Drop whatever would hide the copy or rename it back.
            foreach (var condition in copy.GetComponents<MenuButtonListCondition>()) Object.DestroyImmediate(condition);
            foreach (var localised in copy.GetComponentsInChildren<AutoLocalizeTextUI>(true)) Object.DestroyImmediate(localised);
            foreach (var label in copy.GetComponentsInChildren<Text>(true))
                if (label.text.Length > 0) label.text = "KEPA";

            var added = copy.GetComponent<MenuButton>();
            // The copy still carries the template's actions.
            added.OnSubmitPressed = new UnityEvent();
            added.OnSubmitPressed.AddListener(() => open());
            var triggers = copy.GetComponent<EventTrigger>();
            if (triggers != null)
                triggers.triggers.RemoveAll(entry => entry.eventID == EventTriggerType.Submit
                    || entry.eventID == EventTriggerType.PointerClick);

            if (parent.GetComponent<LayoutGroup>() == null) MoveBelow(added, template, screen);
            Link(screen, added, template);
            return added;
        }

        /// <summary>Without a layout group the copy sits on top of its template.</summary>
        private static void MoveBelow(MenuButton added, MenuButton template, MenuScreen screen)
        {
            var parent = template.transform.parent;
            var own = parent.InverseTransformPoint(template.transform.position).y;
            // The row spacing is the distance to the closest control above the template.
            var spacing = screen.GetComponentsInChildren<Selectable>(false)
                .Select(other => parent.InverseTransformPoint(other.transform.position).y - own)
                .Where(distance => distance > 1)
                .DefaultIfEmpty(((RectTransform)template.transform).rect.height)
                .Min();
            ((RectTransform)added.transform).anchoredPosition =
                ((RectTransform)template.transform).anchoredPosition + Vector2.down * spacing;
        }

        /// <summary>Writes the screen's layout to the log, to place the button without guessing.</summary>
        private void Describe(Transform node, int depth)
        {
            if (depth > 4) return;
            var rect = node as RectTransform;
            log.LogInfo(new string(' ', depth * 2) + node.name + (node.gameObject.activeSelf ? "" : " (off)")
                + (rect == null ? "" : " at " + rect.anchoredPosition) + " ["
                + string.Join(", ", node.GetComponents<Component>().Select(c => c.GetType().Name)) + "]");
            foreach (Transform child in node) Describe(child, depth + 1);
        }

        /// <summary>Makes the copy reachable with keyboard and gamepad.</summary>
        private void Link(MenuScreen screen, MenuButton added, MenuButton template)
        {
            var list = screen.GetComponentInChildren<MenuButtonList>(true);
            const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
            var entries = typeof(MenuButtonList).GetField("entries", Hidden);
            if (list != null && entries?.GetValue(list) is Array current)
            {
                var type = current.GetType().GetElementType();
                var entry = Activator.CreateInstance(type, true);
                type.GetField("selectable", Hidden).SetValue(entry, added);
                var after = current.Cast<object>().ToList()
                    .FindIndex(e => ReferenceEquals(type.GetField("selectable", Hidden).GetValue(e), template));
                var items = current.Cast<object>().ToList();
                items.Insert(after < 0 ? items.Count : after + 1, entry);
                var grown = Array.CreateInstance(type, items.Count);
                for (var i = 0; i < items.Count; i++) grown.SetValue(items[i], i);
                entries.SetValue(list, grown);
                typeof(MenuButtonList).GetMethod("SetupActive", Hidden, null, Type.EmptyTypes, null)?.Invoke(list, null);
                return;
            }

            log.LogInfo("Extras has no button list; linking by hand");
            var above = template.navigation;
            var own = above;
            own.selectOnUp = template;
            above.selectOnDown = added;
            added.navigation = own;
            template.navigation = above;
        }
    }
}
