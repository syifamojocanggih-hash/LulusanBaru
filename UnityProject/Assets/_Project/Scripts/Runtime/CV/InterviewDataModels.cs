using System;
using System.Collections.Generic;

namespace LulusanBaru.CV
{
    [Serializable]
    public class InterviewOption
    {
        public string label;
        public float scoreContribution; // 0..100 scale contribution per question
        public string bossFeedback;

        public InterviewOption(string label, float scoreContribution, string bossFeedback)
        {
            this.label = label;
            this.scoreContribution = scoreContribution;
            this.bossFeedback = bossFeedback;
        }
    }

    [Serializable]
    public class InterviewQuestion
    {
        public string prompt;
        public List<InterviewOption> options = new List<InterviewOption>();

        public InterviewQuestion(string prompt, params InterviewOption[] options)
        {
            this.prompt = prompt;
            if (options != null) this.options.AddRange(options);
        }
    }

    [Serializable]
    public class JobApplicationResult
    {
        public string jobId;
        public string workplaceName;
        public bool accepted;
        public bool wasTutorialAutoAccept;
        public bool usedExaggeration;
        public bool practicalTestFailed;
        public float highlightMatchScore;
        public float skillScore;
        public float communicationScore;
        public float interviewAnswerScore;
        public float finalScore;
        public int cooldownDaysApplied;
        public string summaryMessage;
        public List<string> reasons = new List<string>();
    }
}
