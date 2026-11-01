using System;
using AnimaForge.Dialogues.Editor.Elements;
using UnityEditor.Experimental.GraphView;
using UnityEngine.UIElements;

namespace AnimaForge.Dialogues.Editor.Utilities.Extensions
{
    public static class DSElementUtilities
    {
	    public static Button CreateButton(string text, Action onClick = null)
	    {
		    Button button = new Button(onClick)
		    {
			    text = text
		    };

		    return button;
	    }
	    
	    public static Foldout CreateFoldout(string title, bool collapsed = false)
	    {
		    Foldout foldout = new Foldout()
		    {
			    text = title,
			    value = collapsed
		    };
		    
		    return foldout;
	    }

	    public static Port CreatePort(this NodeBase nodeBase, string portName = "", Orientation orientation = Orientation.Horizontal,
		    Direction direction = Direction.Output, Port.Capacity capacity = Port.Capacity.Single)
	    {
		    Port port = nodeBase.InstantiatePort(orientation, direction, capacity, typeof(bool));
		    
		    port.portName = portName;
		    
		    return port;
	    }
	    
	    public static TextField CreateTextField(string value = null, string label = null,
		    EventCallback<ChangeEvent<string>> onValueChange = null)
	    {
		    TextField textField = new TextField()
		    {
			    value = value,
			    label = label
		    };

		    if (onValueChange != null)
		    {
			    textField.RegisterValueChangedCallback(onValueChange);
		    }
		    
		    return textField;
	    }

	    public static TextField CreateTextArea(string value = null, string label = null,
		    EventCallback<ChangeEvent<string>> onValueChange = null)
	    {
		    TextField textArea = CreateTextField(value, label, onValueChange);
		    
		    textArea.multiline = true;
		    
		    return textArea;
	    }

	    public static void ExecuteOnceOnLayout(this VisualElement el, Action action)
	    {
		    void Handler(GeometryChangedEvent evt)
		    {
			    el.UnregisterCallback<GeometryChangedEvent>(Handler);
			    action();
		    }

		    el.RegisterCallback<GeometryChangedEvent>(Handler);
	    }
    }
}
