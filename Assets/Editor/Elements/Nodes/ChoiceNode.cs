using System;
using System.Collections.Generic;
using System.Linq;
using AnimaForge.Dialogues.Editor.Data.Save;
using AnimaForge.Dialogues.Editor.Elements.Ports;
using AnimaForge.Dialogues.Editor.Utilities.Extensions;
using AnimaForge.Dialogues.Editor.Utilities.Styling;
using UnityEditor.Experimental.GraphView;
using UnityEngine;
using UnityEngine.UIElements;

namespace AnimaForge.Dialogues.Editor.Elements.Nodes
{
    /// <summary>
    /// A set of choices the player can pick from. Layout, top to bottom: ID, Enter | (fallback) Exit,
    /// a list of choices (<c>Condition | Text | Exit</c>), the add button, OnStart | OnEnd.
    /// <para>
    /// The fallback Exit is used when no choice can be displayed. A choice's Condition port accepts a
    /// <see cref="ConditionNode"/>; whether the choice is displayed is decided by a later system.
    /// A node always keeps at least one choice.
    /// </para>
    /// </summary>
    public class ChoiceNode : NodeBase
    {
        public const string TYPE_ID = "Choice";

        private const float BASE_MIN_HEIGHT = 150f;
        private const float CONTENT_PADDING = 8f;

        private sealed class ChoiceRow
        {
            public ChoiceData Data;
            public VisualElement Root;
            public Button DeleteButton;
        }

        private readonly List<ChoiceRow> _rows = new List<ChoiceRow>();
        private List<ChoiceData> _choices = new List<ChoiceData>();

        private VisualElement _choicesContainer;
        private float _contentMinHeight;

        public override string TypeId => TYPE_ID;

        public IReadOnlyList<ChoiceData> Choices => _choices;

        public ChoiceNode()
        {
            // The height fits the choices until the user resizes the node by hand.
            HeightFollowsContent = true;
        }

        // Only a starting point: the height is replaced by the measured content height after the first layout.
        protected override Vector2 DefaultSize => new Vector2(350f, 260f);

        /// <summary>
        /// Grows with the content: every choice row and its wrapped text has to fit without clipping the rows below.
        /// </summary>
        protected override float MinHeight => Mathf.Max(BASE_MIN_HEIGHT, _contentMinHeight);

        #region Build

        protected override void BuildPorts()
        {
            AddFlowEnter();

            Port fallback = AddFlowExit(PortIds.FALLBACK, "fallback");
            fallback?.AddToClassList("ds-node__fallback-port");
            if (fallback != null)
                fallback.tooltip = "Used when no choice can be displayed.";
        }

        protected override void BuildBody()
        {
            if (_choices.Count == 0)
                _choices.Add(CreateChoice());

            _choicesContainer = new VisualElement();
            _choicesContainer.AddToClassList("ds-node__choices");
            extensionContainer.Add(_choicesContainer);

            foreach (ChoiceData choice in _choices)
                AddRow(choice);

            Button addButton = new Button(() => AddChoice()) { text = "+ Add Choice" };
            addButton.AddToClassList("ds-node__choice-add-button");

            VisualElement actions = new VisualElement();
            actions.AddToClassList("ds-node__choice-actions");
            actions.Add(addButton);
            extensionContainer.Add(actions);

            AddEventSlotsRow();

            RefreshDeleteButtons();

            // Rows grow with their text, so the minimum height is re-measured whenever the layout changes.
            extensionContainer.RegisterCallback<GeometryChangedEvent>(_ => UpdateContentMinHeight());
        }

        private void AddRow(ChoiceData choice)
        {
            VisualElement root = new VisualElement();
            root.AddToClassList("ds-node__choice-row");

            Port condition = AddPort(PortIds.ChoiceCondition(choice.Id), PortKind.Condition,
                Direction.Input, Port.Capacity.Single);
            Port exit = AddPort(PortIds.ChoiceExit(choice.Id), PortKind.Flow,
                Direction.Output, Port.Capacity.Single);

            if (condition != null)
            {
                condition.AddToClassList("ds-node__choice-port");
                condition.tooltip = "Condition: decides whether this choice can be displayed.";
                root.Add(condition);
            }

            TextField text = DSElementUtilities.CreateTextArea(choice.Text, onValueChange: callback =>
            {
                choice.SetText(callback.newValue);
                NotifyModified();
            });
            text.AddClasses("ds-node__textfield", "ds-node__choice-textfield");
            root.Add(text);

            Button deleteButton = new Button(() => RemoveChoice(choice)) { text = "✕" };
            deleteButton.AddToClassList("ds-node__choice-delete-button");
            deleteButton.tooltip = "Remove this choice";
            root.Add(deleteButton);

            if (exit != null)
            {
                exit.AddToClassList("ds-node__choice-port");
                root.Add(exit);
            }

            _choicesContainer.Add(root);
            _rows.Add(new ChoiceRow { Data = choice, Root = root, DeleteButton = deleteButton });
        }

        #endregion

        #region Add / remove choices

        /// <summary>
        /// Appends a new choice with its Condition and Exit ports.
        /// </summary>
        public ChoiceData AddChoice()
        {
            ChoiceData choice = CreateChoice();
            _choices.Add(choice);
            AddRow(choice);

            RefreshDeleteButtons();
            NotifyModified();

            return choice;
        }

        /// <summary>
        /// Removes a choice, its ports and every edge connected to them. The last choice cannot be removed.
        /// Returns false when the removal was refused.
        /// </summary>
        public bool RemoveChoice(ChoiceData choice)
        {
            if (_rows.Count <= 1)
                return false;

            ChoiceRow row = _rows.Find(r => r.Data == choice);
            if (row == null)
                return false;

            RemovePort(PortIds.ChoiceCondition(choice.Id));
            RemovePort(PortIds.ChoiceExit(choice.Id));

            row.Root.RemoveFromHierarchy();
            _rows.Remove(row);
            _choices.Remove(choice);

            RefreshDeleteButtons();
            UpdateContentMinHeight();
            NotifyModified();

            return true;
        }

        private void RefreshDeleteButtons()
        {
            bool canDelete = _rows.Count > 1;

            foreach (ChoiceRow row in _rows)
                row.DeleteButton.SetEnabled(canDelete);
        }

        private ChoiceData CreateChoice()
        {
            ChoiceData choice = new ChoiceData("Choice text");

            // Short id: it ends up inside the port ids that saved connections refer to.
            string id;
            do
            {
                id = Guid.NewGuid().ToString("N").Substring(0, 8);
            } while (_choices.Any(c => c.Id == id));

            choice.SetId(id);
            return choice;
        }

        #endregion

        #region Height

        private void UpdateContentMinHeight()
        {
            if (!expanded || panel == null)
                return;

            float nodeHeight = layout.height;
            float extensionHeight = extensionContainer.layout.height;

            if (float.IsNaN(nodeHeight) || float.IsNaN(extensionHeight))
                return;

            // Everything in the extension container has flex-shrink 0, so the children keep their natural height.
            // What the node needs = the chrome around the extension container + the children.
            float content = 0f;
            foreach (VisualElement child in extensionContainer.Children())
            {
                if (child.resolvedStyle.display == DisplayStyle.None)
                    continue;

                content += child.layout.height + child.resolvedStyle.marginTop + child.resolvedStyle.marginBottom;
            }

            float needed = nodeHeight - extensionHeight + content + CONTENT_PADDING;

            if (Mathf.Abs(needed - _contentMinHeight) > 0.5f)
            {
                _contentMinHeight = needed;
                ApplyMinHeight();
            }

            SetContentHeight(MinHeight);
        }

        #endregion

        #region Save / Load

        public override NodeData ToData()
        {
            NodeData data = base.ToData();
            data.SetChoices(_choices.Select(choice => choice.Clone()).ToList());
            return data;
        }

        public override void ApplyData(NodeData data)
        {
            base.ApplyData(data);

            if (data.Choices == null || data.Choices.Count == 0)
                return;

            _choices = data.Choices.Select(choice => choice.Clone()).ToList();

            if (_choicesContainer != null)
                RebuildRows();
        }

        private void RebuildRows()
        {
            foreach (ChoiceRow row in _rows)
            {
                RemovePort(PortIds.ChoiceCondition(row.Data.Id));
                RemovePort(PortIds.ChoiceExit(row.Data.Id));
            }

            _rows.Clear();
            _choicesContainer.Clear();

            foreach (ChoiceData choice in _choices)
                AddRow(choice);

            RefreshDeleteButtons();
        }

        #endregion
    }
}
