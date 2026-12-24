using System.Collections;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace uDI.Editor
{
    [CustomEditor(typeof(InjectableBehaviour), true), CanEditMultipleObjects]
    public class InjectableBehaviourEditor : UnityEditor.Editor
    {
        const string Styles = "Packages/xyz.inkwalker.udi/Editor/Dependencies.uss";

        public override VisualElement CreateInspectorGUI()
        {
            var root = new VisualElement();
            InspectorElement.FillDefaultInspector(root, serializedObject, this);

            var points = Injector.GetInjectionPoints(target.GetType());
            if (points.Length == 0)
                return root;

            var key = $"uDI.Dependencies.{target.GetType().AssemblyQualifiedName}";
            var drawer = new Foldout
            {
                text = $"Dependencies ({points.Length})",
                value = SessionState.GetBool(key, true)
            };
            drawer.RegisterValueChangedCallback(evt => SessionState.SetBool(key, evt.newValue));
            drawer.styleSheets.Add(AssetDatabase.LoadAssetAtPath<StyleSheet>(Styles));
            drawer.AddToClassList("udi-drawer");
            drawer.EnableInClassList("udi-dark", EditorGUIUtility.isProSkin);
            drawer.RegisterCallback<GeometryChangedEvent>(evt =>
                drawer.EnableInClassList("udi-narrow", evt.newRect.width < 410));

            var summary = Cell("", "udi-summary");
            summary.pickingMode = PickingMode.Ignore;
            drawer.Q<Toggle>().Add(summary);

            var rows = new DependencyRow[points.Length];
            bool hasOptional = false;
            for (int i = 0; i < points.Length; i++)
            {
                rows[i] = BuildRow(drawer, points[i]);
                hasOptional |= points[i].Optional;
            }
            if (hasOptional)
                drawer.Add(Cell("* Optional", "udi-note"));

            var selection = targets;
            void Refresh()
            {
                if (this && target)
                    RefreshStatuses(selection, rows, summary);
            }

            var preview = drawer.schedule.Execute(Refresh);
            preview.Pause();

            void OnChanges(ref ObjectChangeEventStream changes)
            {
                if (Application.isPlaying)
                    return;
                for (int i = 0; i < changes.length; i++)
                {
                    if (changes.GetEventType(i) == ObjectChangeKind.ChangeGameObjectOrComponentProperties)
                    {
                        // GameObject activation affects hierarchy lookups. Component properties don't.
                        changes.GetChangeGameObjectOrComponentPropertiesEvent(i, out var change);
#if UNITY_6000_7_OR_NEWER
                        if (EditorUtility.EntityIdToObject(change.entityId) is not GameObject)
#else
                        if (EditorUtility.InstanceIDToObject(change.instanceId) is not GameObject)
#endif
                            continue;
                    }
                    preview.ExecuteLater(0);
                    break;
                }
            }

            drawer.RegisterCallback<AttachToPanelEvent>(_ =>
            {
                ObjectChangeEvents.changesPublished += OnChanges;
                Refresh();
            });
            drawer.RegisterCallback<DetachFromPanelEvent>(_ =>
            {
                ObjectChangeEvents.changesPublished -= OnChanges;
                preview.Pause();
            });
            drawer.schedule.Execute(() =>
            {
                if (Application.isPlaying)
                    Refresh();
            }).Every(500);
            root.Add(drawer);
            return root;
        }

        static Label Cell(string text, string style)
        {
            var label = new Label(text);
            label.AddToClassList(style);
            return label;
        }

        sealed class DependencyRow : VisualElement
        {
            public readonly Injector.InjectionPoint Point;
            public readonly Label Status = Cell("", "udi-status");
            public readonly List<GameObject> Matches = new();
            int next;

            public DependencyRow(Injector.InjectionPoint point)
            {
                Point = point;
                RegisterCallback<ClickEvent>(evt =>
                {
                    if (evt.button != 0)
                        return;

                    // A match can be destroyed between refreshes.
                    for (int i = 0; i < Matches.Count; i++)
                    {
                        next %= Matches.Count;
                        var match = Matches[next++];
                        if (!match)
                            continue;
                        EditorGUIUtility.PingObject(match);
                        evt.StopPropagation();
                        break;
                    }
                });
            }

            public void UpdatePing()
            {
                EnableInClassList("udi-pingable", Matches.Count > 0);
                tooltip = Matches.Count > 1 ? "Click to cycle through matches in the Hierarchy" :
                    Matches.Count == 1 ? "Click to ping in the Hierarchy" : null;
            }
        }

        static DependencyRow BuildRow(Foldout drawer, Injector.InjectionPoint point)
        {
            var row = new DependencyRow(point);
            row.AddToClassList("udi-row");
            drawer.Add(row);
            row.Add(Cell(point.Source, "udi-source"));

            var details = new VisualElement();
            details.AddToClassList("udi-details");
            row.Add(details);
            var field = new VisualElement();
            field.AddToClassList("udi-field");
            details.Add(field);
            var name = Cell(point.Field.Name, "udi-name");
            name.tooltip = point.Field.Name;
            field.Add(name);
            if (point.Optional)
                field.Add(Cell("*", "udi-marker"));

            var fieldType = point.Field.FieldType;
            var type = Cell(point.IsCollection && !fieldType.IsArray
                ? $"List<{fieldType.GetGenericArguments()[0].Name}>"
                : fieldType.Name, "udi-type");
            type.tooltip = fieldType.ToString();
            details.Add(type);
            row.Add(row.Status);
            return row;
        }

        enum State { Runtime, Found, Injected, Registered, Optional, Missing }
        enum Tone { Neutral, Missing, Pending, Resolved }

        static (State state, int count) Inspect(InjectableBehaviour behaviour, Injector.InjectionPoint point,
            List<GameObject> targets)
        {
            bool playing = Application.IsPlaying(behaviour);
            if (point.IsGlobal && !playing)
                return (State.Runtime, 0);

            bool injected = playing && behaviour.IsInjected;
            var value = injected ? point.Field.GetValue(behaviour) :
                point.IsGlobal ? null : point.Resolve(behaviour);

            int count = 0;
            void Record(object item)
            {
                if (!IsPresent(item))
                    return;
                count++;
                if (item is Component component)
                    targets?.Add(component.gameObject);
                else if (item is GameObject go)
                    targets?.Add(go);
            }

            if (point.IsCollection && value is ICollection matches)
            {
                foreach (var item in matches)
                    Record(item);
            }
            else
                Record(value);

            if (count > 0)
                return (injected ? State.Injected : State.Found, count);
            if (point.IsGlobal && ServiceRegistry.IsRegistered(point.Field.FieldType))
                return (State.Registered, 0);
            return (point.Optional ? State.Optional : State.Missing, 0);
        }

        static bool IsPresent(object value) => value is Object obj ? obj != null : value != null;

        static void RefreshStatuses(Object[] selection, DependencyRow[] rows, Label summary)
        {
            int missing = 0, pending = 0, runtime = 0, mixed = 0, optional = 0;
            foreach (var row in rows)
            {
                var point = row.Point;
                row.Matches.Clear();
                (State state, int count)? first = null;
                bool differs = false, anyMissing = false;
                foreach (var obj in selection)
                {
                    if (!obj)
                        continue;
                    var current = Inspect((InjectableBehaviour)obj, point, selection.Length == 1 ? row.Matches : null);
                    first ??= current;
                    differs |= first.Value != current;
                    anyMissing |= current.state == State.Missing;
                }
                row.UpdatePing();
                if (!first.HasValue)
                    continue;

                var (state, count) = first.Value;
                if (anyMissing) missing++;
                else if (differs) mixed++;
                else if (state == State.Registered) pending++;
                else if (state == State.Runtime) runtime++;
                else if (state == State.Optional) optional++;

                var label = row.Status;
                label.text = differs ? "Mixed" :
                    point.IsCollection && count > 0 ? $"{count} {state.ToString().ToLowerInvariant()}" :
                    state.ToString();
                SetTone(label, anyMissing ? Tone.Missing :
                    differs ? Tone.Neutral :
                    state == State.Registered ? Tone.Pending :
                    state is State.Found or State.Injected ? Tone.Resolved : Tone.Neutral);
            }

            var (text, tone) = missing > 0 ? ($"{missing} missing", Tone.Missing) :
                mixed > 0 ? ($"{mixed} mixed", Tone.Neutral) :
                pending > 0 ? ($"{pending} registered", Tone.Pending) :
                runtime > 0 ? ($"{runtime} runtime", Tone.Neutral) :
                optional > 0 ? ($"{optional} optional absent", Tone.Neutral) : ("All resolved", Tone.Resolved);
            summary.text = text;
            SetTone(summary, tone);
        }

        static void SetTone(Label label, Tone tone)
        {
            label.EnableInClassList("udi-missing", tone == Tone.Missing);
            label.EnableInClassList("udi-pending", tone == Tone.Pending);
            label.EnableInClassList("udi-resolved", tone == Tone.Resolved);
        }
    }
}
