using UnityEditor.Experimental.GraphView;
using UnityEngine.UIElements;

namespace AnimaForge.Dialogues.Editor.Elements
{
    /// <summary>
    /// The one layout workaround that cannot live in a style sheet.
    /// <para>
    /// A GraphView <see cref="Node"/> is built from a Unity-internal UXML tree. Between the node and its
    /// <c>#node-border</c> there is an unnamed <c>Layer</c> element, and the container that holds the node's
    /// extension content is wrapped in an unnamed <c>collapsible-area</c>. Neither has a name or a class, so
    /// USS cannot select them (a <c>.ds-node &gt; *</c> wildcard would also hit the resize handles and other
    /// children). With the default <c>flex-grow: 0</c> on those elements, the node content does not follow the
    /// node height when the user resizes it.
    /// </para>
    /// <para>
    /// Everything that <i>can</i> be selected (<c>#title</c>, <c>#contents</c>, <c>#extension</c>) is styled in
    /// <c>DSNodeStyles.uss</c>. This helper only touches the unnamed elements. It must run after the first
    /// layout, when the node's tree exists.
    /// </para>
    /// </summary>
    internal static class NodeStretchHelper
    {
        public static void Apply(Node node)
        {
            // node-border and every unnamed ancestor up to the node (the Layer).
            VisualElement current = node.Q("node-border");
            while (current != null && current != node)
            {
                Stretch(current);
                current = current.parent;
            }

            // The unnamed collapsible-area that wraps the extension container.
            VisualElement collapsibleArea = node.extensionContainer.parent;
            if (collapsibleArea != null && collapsibleArea != node)
            {
                Stretch(collapsibleArea);
            }
        }

        private static void Stretch(VisualElement element)
        {
            element.style.flexGrow = 1;
            element.style.flexDirection = FlexDirection.Column;
        }
    }
}
