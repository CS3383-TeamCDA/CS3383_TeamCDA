using System;
using UnityEngine;

namespace EscapeThe90s.WorldGen.Demo
{
    /// <summary>A switch that accepts contact only from the player assigned to this run.</summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public sealed class ObjectiveSource : MonoBehaviour
    {
        private Rigidbody2D _player;
        public event Action Completed;
        public bool IsComplete { get; private set; }

        public void Initialize(Rigidbody2D player)
        {
            _player = player;
            GetComponent<BoxCollider2D>().isTrigger = true;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_player == null || other.attachedRigidbody != _player || IsComplete) return;
            SetComplete(true);
            Completed?.Invoke();
        }

        internal void SetComplete(bool complete)
        {
            IsComplete = complete;
            gameObject.SetActive(!complete);
        }
    }
}
