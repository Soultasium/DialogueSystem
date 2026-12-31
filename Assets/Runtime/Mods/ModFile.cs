using System;
using System.Collections.Generic;

namespace AnimaForge.Dialogues.Runtime
{
    // The JSON of a mod file, see MODDING.md. Field names are the keys.
    [Serializable]
    internal class ModFile
    {
        public int formatVersion;
        public string name;
        public List<ModFileSpeaker> speakers = new List<ModFileSpeaker>();
        public List<ModFileNode> nodes = new List<ModFileNode>();
        public List<ModFileConnection> connections = new List<ModFileConnection>();
    }

    [Serializable]
    internal class ModFileSpeaker
    {
        public string id;
        public string name;
        public string color;
        public string side;
        public bool isPlayer;
    }

    [Serializable]
    internal class ModFileNode
    {
        public string id;
        public string type;
        public string speaker;
        public string text;
        public List<ModFileChoice> choices = new List<ModFileChoice>();
        public bool undoOnRewind;
        public string group;
        public float x;
        public float y;
    }

    [Serializable]
    internal class ModFileChoice
    {
        public string id;
        public string text;
    }

    [Serializable]
    internal class ModFileConnection
    {
        public string from;
        public string port;
        public string to;
    }
}
