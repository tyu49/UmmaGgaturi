using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace SUNFISHH.Scripts.Feedback
{
    public class FeedbackPlayer : MonoBehaviour
    {
        private List<AbstractFeedback> _feedbackToPlay;

        public float LastDamage { get; private set; }

        private void Awake()
        {
            _feedbackToPlay = GetComponents<AbstractFeedback>().ToList();
        }

        public void PlayAllFeedback(float damage)
        {
            LastDamage = damage;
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
