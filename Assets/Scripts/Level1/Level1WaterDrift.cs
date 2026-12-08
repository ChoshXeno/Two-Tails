using UnityEngine;

namespace TwoTails.Level1
{
    public sealed class Level1WaterDrift : MonoBehaviour
    {
        [SerializeField] private Transform[] streaks = System.Array.Empty<Transform>();
        [SerializeField] private Vector3 direction = Vector3.back;
        [SerializeField] private float travel = 2f;
        [SerializeField] private float speed = .8f;
        private Vector3[] starts;

        private void Awake()
        {
            starts = new Vector3[streaks?.Length ?? 0];
            for (int i = 0; i < starts.Length; i++)
                if (streaks[i] != null) starts[i] = streaks[i].localPosition;
        }

        private void Update()
        {
            float distance = Time.time * speed;
            if (travel <= 0f) return;
            for (int i = 0; i < starts.Length; i++)
                if (streaks[i] != null)
                    streaks[i].localPosition = starts[i] + direction *
                        (Mathf.Repeat(distance + i * .618f, travel) - travel * .5f);
        }
    }
}
