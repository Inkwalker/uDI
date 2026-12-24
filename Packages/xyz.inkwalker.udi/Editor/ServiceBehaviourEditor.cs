using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace uDI.Editor
{
    /// <summary>
    /// Marks <see cref="ServiceBehaviour"/> scripts in the inspector with a "SERVICE" banner at the top,
    /// then defers to <see cref="InjectableBehaviourEditor"/> for the normal inspector and the dependencies
    /// foldout (services can inject too). More-derived than the InjectableBehaviour editor, so it wins for
    /// service types.
    /// </summary>
    [CustomEditor(typeof(ServiceBehaviour), true), CanEditMultipleObjects]
    public class ServiceBehaviourEditor : InjectableBehaviourEditor
    {
        public override VisualElement CreateInspectorGUI()
        {
            var root = base.CreateInspectorGUI();
            root.Insert(0, BuildServiceBadge());
            return root;
        }

        static VisualElement BuildServiceBadge()
        {
            return new Label("SERVICE")
            {
                style =
                {
                    unityTextAlign = TextAnchor.MiddleCenter,
                    unityFontStyleAndWeight = FontStyle.Bold,
                    letterSpacing = 2,
                    color = Color.white,
                    backgroundColor = new Color(0.20f, 0.45f, 0.35f),
                    paddingTop = 4,
                    paddingBottom = 4,
                    marginBottom = 6,
                    borderTopLeftRadius = 4,
                    borderTopRightRadius = 4,
                    borderBottomLeftRadius = 4,
                    borderBottomRightRadius = 4
                }
            };
        }
    }
}
