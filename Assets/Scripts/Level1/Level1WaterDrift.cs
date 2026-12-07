using UnityEngine;

namespace TwoTails.Level1
{
    public sealed class Level1WaterDrift : MonoBehaviour
    {
        [SerializeField] private Transform[] streaks;
        [SerializeField] private Vector3 direction = Vector3.back;
        [SerializeField] private float travel = 2f;
        [SerializeField] private float speed = .8f;
        private Vector3[] starts;

        private void Awake()
        {
            starts = new Vector3[streaks.Length];
            for (int i = 0; i < streaks.Length; i++) starts[i] = streaks[i].localPosition;
        }

        private void Update()
        {
            float distance = Time.time * speed;
            for (int i = 0; i < streaks.Length; i++)
                streaks[i].localPosition = starts[i] + direction * (Mathf.Repeat(distance + i * .618f, travel) - travel * .5f);
        }
    }
}
