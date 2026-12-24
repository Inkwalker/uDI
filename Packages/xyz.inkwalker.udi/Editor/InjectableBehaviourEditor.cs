using System.Collections.Generic;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace uDI.Editor
{
    /// <summary>
    /// Draws the normal inspector for any <see cref="InjectableBehaviour"/> plus a "Dependencies" foldout
    /// listing every injected field: its type, where it is resolved from, whether it is required, and
    /// its current resolution status. Hierarchy sources (Self/Parent/Child) are previewed at edit time;
    /// Global services show their registration/injection state in play mode.
    /// </summary>
    [CustomEditor(typeof(InjectableBehaviour), true), CanEditMultipleObjects]
    public class InjectableBehaviourEditor : UnityEditor.Editor
    {
        readonly List<(Injector.InjectionPoint point, Label status)> statusLabels = new();

        public override VisualElement CreateInspectorGUI()
        {
            var root = new VisualElement();
            InspectorElement.FillDefaultInspector(root, serializedObject, this);

            var points = Injector.GetInjectionPoints(target.GetType());
            if (points.Length == 0)
                return root;

            statusLabels.Clear();

            var foldout = new Foldout
            {
                text = $"Dependencies ({points.Length})",
                value = true,
                style = { marginTop = 6 }
            };

            for (int i = 0; i < points.Length; i++)
                foldout.Add(BuildRow(points[i]));

            root.Add(foldout);

            // Live-refresh statuses while playing so Global rows flip to registered/injected.
            if (Application.isPlaying)
                root.schedule.Execute(RefreshStatuses).Every(500);

            return root;
        }

        VisualElement BuildRow(Injector.InjectionPoint point)
        {
            var row = new VisualElement
            {
                style =
                {
                    flexDirection = FlexDirection.Row,
                    alignItems = Align.Center,
                    marginTop = 2,
                    marginBottom = 2
                }
            };

            var name = new Label(point.Field.Name)
            {
                style = { unityFontStyleAndWeight = FontStyle.Bold, minWidth = 120 }
            };
            row.Add(name);

            var fieldType = point.Field.FieldType;
            var type = new Label(point.IsCollection && !fieldType.IsArray
                ? $"List<{fieldType.GetGenericArguments()[0].Name}>"
                : fieldType.Name)
            {
                style = { color = new Color(0.6f, 0.6f, 0.6f), minWidth = 120 }
            };
            row.Add(type);

            row.Add(Badge(point.Source, new Color(0.20f, 0.30f, 0.45f)));
            row.Add(Badge(point.Optional ? "Optional" : "Required",
                point.Optional ? new Color(0.35f, 0.35f, 0.20f) : new Color(0.30f, 0.20f, 0.20f)));

            var status = new Label { style = { marginLeft = 6, flexGrow = 1 } };
            row.Add(status);
            statusLabels.Add((point, status));
            UpdateStatus(point, status);

            return row;
        }

        static Label Badge(string text, Color background)
        {
            return new Label(text)
            {
                style =
                {
                    marginLeft = 4,
                    paddingLeft = 6,
                    paddingRight = 6,
                    paddingTop = 1,
                    paddingBottom = 1,
                    backgroundColor = background,
                    color = Color.white,
                    borderTopLeftRadius = 4,
                    borderTopRightRadius = 4,
                    borderBottomLeftRadius = 4,
                    borderBottomRightRadius = 4,
                    fontSize = 10
                }
            };
        }

        void RefreshStatuses()
        {
            foreach (var (point, status) in statusLabels)
                UpdateStatus(point, status);
        }

        void UpdateStatus(Injector.InjectionPoint point, Label label)
        {
            // target can be destroyed while the scheduler is still ticking.
            if (target == null)
                return;

            var behaviour = (InjectableBehaviour)target;
            var fieldType = point.Field.FieldType;

            Color ok = new(0.30f, 0.70f, 0.35f);
            Color missing = point.Optional ? new Color(0.80f, 0.55f, 0.20f) : new Color(0.80f, 0.30f, 0.30f);
            Color neutral = new(0.55f, 0.55f, 0.55f);

            if (!point.IsGlobal)
            {
                var resolved = point.Resolve(behaviour);
                if (point.IsCollection && resolved is System.Collections.ICollection matches)
                    Set(label, $"{matches.Count} found", matches.Count > 0 ? ok : missing);
                else
                    Set(label, resolved != null ? "resolvable" : "missing", resolved != null ? ok : missing);
            }
            else if (!Application.isPlaying)
            {
                Set(label, "runtime", neutral);
            }
            else if (behaviour.IsInjected && point.Field.GetValue(behaviour) != null)
            {
                Set(label, "injected", ok);
            }
            else if (ServiceRegistry.IsRegistered(fieldType))
            {
                Set(label, "registered", ok);
            }
            else
            {
                Set(label, point.Optional ? "not registered" : "missing", missing);
            }
        }

        static void Set(Label label, string text, Color color)
        {
            label.text = text;
            label.style.color = color;
        }
    }
}
