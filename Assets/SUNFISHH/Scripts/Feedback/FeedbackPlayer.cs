using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace SUNFISHH.Scripts.Feedback
{
    public class FeedbackPlayer : MonoBehaviour
    {
        private List<AbstractFeedback> _feedbackToPlay;

        public float LastDamage { get; private set; }
        public bool IsCritical { get; private set; }

        private void Awake()
        {
            _feedbackToPlay = GetComponents<AbstractFeedback>().ToList();
        }

        public void PlayAllFeedback(float damage, bool isCritical = false)
        {
            LastDamage = damage;
            IsCritical = isCritical;
            PlayAllFeedback();
        }

        public void PlayAllFeedback()
        {
            _feedbackToPlay.ForEach(feedback => feedback.CreateFeedback());
        }

        public void StopAllFeedback()
        {
            _feedbackToPlay.ForEach(feedback => feedback.FinishFeedback());
        }
    }
}
