using UnityEngine;
using UnityEngine.UIElements;
#if UNITY_ANDROID && !UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine.Accessibility;
#endif

namespace Snowlift
{
    public sealed partial class ValleyHud
    {
        // Les lecteurs Android consultent la hiérarchie native et non les infobulles Unity.
#if UNITY_ANDROID && !UNITY_EDITOR
        readonly Dictionary<VisualElement, AccessibilityNode> nodes = new Dictionary<VisualElement, AccessibilityNode>();
        AccessibilityHierarchy hierarchy;
        VisualElement spokenSheet;

        bool IsVisible(VisualElement element)
        {
            if (element.panel == null || !(element.layout.width > 0) || !(element.layout.height > 0))
                return false;
            for (var v = element; v != null; v = v.parent)
                if (v.resolvedStyle.display == DisplayStyle.None || !v.visible) return false;
            return true;
        }

        void ReadElement(VisualElement view)
        {
            if (view is HudControl || view is TextField || view is Label)
            {
                var node = hierarchy.AddNode("Station");
                nodes.Add(view, node);
                if (view is HudControl control)
                {
                    node.role = AccessibilityRole.Button;
                    node.selected += () => ActivateControl(control);
                }
                else if (view is TextField field)
                {
                    node.role = AccessibilityRole.Button;
                    node.selected += () => { field.Focus(); return true; };
                }
                else node.role = view == title ? AccessibilityRole.Header : AccessibilityRole.StaticText;
                return;
            }

            for (int i = 0; i < view.hierarchy.childCount; i++)
                ReadElement(view.hierarchy[i]);
        }
#endif
        void ReadableControls()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!AssistiveSupport.isScreenReaderEnabled)
            {
                ReleaseReader();
                return;
            }
            bool rebuild = hierarchy == null || spokenSheet != sheet;
            if (rebuild)
            {
                nodes.Clear();
                spokenSheet = sheet;
                hierarchy = new AccessibilityHierarchy();
                ReadElement(top);
                if (sheet != null) ReadElement(sheet);
                else
                {
                    ReadElement(baseLayer);
                    if (welcomeGuide!=null) ReadElement(welcomeGuide.Element);
                }
            }
            foreach (var pair in nodes)
            {
                var element = pair.Key;
                var node = pair.Value;
                node.isActive = IsVisible(element);
                if (!node.isActive) continue;
                if (element is Label label) node.label = label.text;
                else if (element is TextField field) node.label = "Nom de la station, " + field.value;
                else if (element is HudControl control)
                {
                    node.label = control.tooltip;
                    node.state = control.Available ? AccessibilityState.None : AccessibilityState.Disabled;
                }
                Rect bounds = element.worldBound;
                float px = 1 / Mathf.Max(.001f, logicalScale);
                node.frame = new Rect(bounds.x * px, bounds.y * px, bounds.width * px, bounds.height * px);
            }
            if (rebuild) AssistiveSupport.activeHierarchy = hierarchy;
#endif
        }

        void ReleaseReader()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (hierarchy == null) return;
            if (AssistiveSupport.activeHierarchy == hierarchy) AssistiveSupport.activeHierarchy = null;
            hierarchy = null;
            spokenSheet = null;
            nodes.Clear();
#endif
        }
    }
}
