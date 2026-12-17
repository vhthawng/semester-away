using System;
using System.Collections.Generic;

namespace HocKyDauTien.Game.Dialogue
{
    [Serializable]
    public sealed class DialogueEffect
    {
        public string setFlag = "";
        public string relationshipEventId = "";
        public string relationshipNpcId = "";
        public int relationshipDelta;
        public string unlockMemoryId = "";
        public string completeQuestId = "";
        public string highlightHudKey = "";
    }

    [Serializable]
    public sealed class DialogueChoice
    {
        public string text = "";
        public string nextNodeId = "";
        public DialogueEffect effect = new DialogueEffect();
    }

    [Serializable]
    public sealed class DialogueNode
    {
        public string id = "";
        public string speakerId = "";
        public string speakerName = "";
        public string text = "";
        public string nextNodeId = "";
        public List<DialogueChoice> choices = new List<DialogueChoice>();
        public DialogueEffect onFinishEffect = new DialogueEffect();
    }

    [Serializable]
    public sealed class DialogueGraph
    {
        public string dialogueId = "";
        public string startNodeId = "";
        public List<DialogueNode> nodes = new List<DialogueNode>();

        public DialogueNode FindNode(string nodeId)
        {
            if (string.IsNullOrEmpty(nodeId) || nodes == null) return null;
            return nodes.Find(n => n.id == nodeId);
        }
    }
}
