using UnityEngine;

namespace Raccooninja
{
    /// <summary>Drifts an effect sprite upward (wisps, steam). FxSprite handles the shrink and fade.</summary>
    public class RiseAndFade : MonoBehaviour
    {
        public float speed = 0.9f;
        private void Update() => transform.position += Vector3.up * (speed * Time.deltaTime);
    }
}
