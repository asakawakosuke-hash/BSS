using System;
using System.Collections;
using UnityEngine;

namespace VisionSystem
{
    [Serializable]
    public class FlickerVision : BasicVision
    {
        [SerializeField] private float _onDuration = 0.8f;
        [SerializeField] private float _offDuration = 0.4f;

        public bool IsOn => IsActive;

        protected bool IsEnd = true;

        // MonoBehaviourのCoroutineをrunner(VisionController)に借りる
        //public override void Initialize(MonoBehaviour runner)
        //{
        //    base.Initialize(runner);
        //    runner.StartCoroutine(FlickerLoop());
        //}

        private IEnumerator FlickerLoop()
        {
            while (IsEnd)
            {
                IsActive = true;
                yield return new WaitForSeconds(_onDuration);
                IsActive = false;
                yield return new WaitForSeconds(_offDuration);
            }
        }
    }
}