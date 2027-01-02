using System;
using System.Collections.Generic;

namespace LulusanBaru.NPC
{
    public enum StoryChapter
    {
        Merantau = 1,       // Hari 1-5
        GajianPertama = 2,  // Hari 6-15
        PilihArah = 3,      // Hari 16-30
        Ujian = 4,          // Hari 31-48
        Langkahku = 5       // Hari 49-60
    }

    [Serializable]
    public class NpcProfileState
    {
        public string npcId;
        public string displayName;
        public string role;
        public string morningLocation;
        public string noonLocation;
        public string nightLocation;
        public int relation; // 0..100
        public int lastTalkDay = -1;

        public bool UnlockedInfo => relation >= 30;
        public bool UnlockedRecommendation => relation >= 60;
        public bool UnlockedPersonalStory => relation >= 80;

        public string GetLocationForHour(int hour)
        {
            if (hour >= 6 && hour < 12) return morningLocation;
            if (hour >= 12 && hour < 18) return noonLocation;
            return nightLocation;
        }
    }

    [Serializable]
    public class EventChoiceEffect
    {
        public string label;
        public string responseText;
        public int moneyDeltaRp;
        public float energyDelta;
        public float healthDelta;
        public float stressDelta;
        public string targetNpcId;
        public int relationDelta;
        public string targetWorkplace;
        public float reputationDelta;

        public EventChoiceEffect(
            string label,
            string responseText,
            int moneyDeltaRp = 0,
            float energyDelta = 0f,
            float healthDelta = 0f,
            float stressDelta = 0f,
            string targetNpcId = "",
            int relationDelta = 0,
            string targetWorkplace = "",
            float reputationDelta = 0f)
        {
            this.label = label;
            this.responseText = responseText;
            this.moneyDeltaRp = moneyDeltaRp;
            this.energyDelta = energyDelta;
            this.healthDelta = healthDelta;
            this.stressDelta = stressDelta;
            this.targetNpcId = targetNpcId;
            this.relationDelta = relationDelta;
            this.targetWorkplace = targetWorkplace;
            this.reputationDelta = reputationDelta;
        }
    }

    [Serializable]
    public class StoryEventDefinition
    {
        public string eventId;
        public string title;
        public string speakerName;
        public string promptText;
        public int minDay = 1;
        public int maxDay = 999;
        public bool requiresHighStress;
        public List<EventChoiceEffect> choices = new List<EventChoiceEffect>();

        public StoryEventDefinition(string eventId, string title, string speakerName, string promptText,
            int minDay, int maxDay, bool requiresHighStress, params EventChoiceEffect[] choices)
        {
            this.eventId = eventId;
            this.title = title;
            this.speakerName = speakerName;
            this.promptText = promptText;
            this.minDay = minDay;
            this.maxDay = maxDay;
            this.requiresHighStress = requiresHighStress;
            if (choices != null) this.choices.AddRange(choices);
        }
    }
}
