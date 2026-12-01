using UnityEngine;

namespace SUNFISHH.Scripts.Feedback
{
    public abstract class AbstractFeedback : MonoBehaviour
    {
        public abstract void CreateFeedback();
        public abstract void FinishFeedback();

        protected virtual void OnDisable()
        {
            FinishFeedback();
        }
    }
}
