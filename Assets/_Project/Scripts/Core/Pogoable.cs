using System;
using UnityEngine;

namespace Raccooninja
{
    /// <summary>Down-slashing this bounces the player (spikes, enemy shells, acorn bombs, etc.).</summary>
    public class Pogoable : MonoBehaviour
    {
        /// <summary>Raised when the player pogos off this object (e.g. acorn bombs pop).</summary>
        public event Action Pogoed;

        public void NotifyPogoed() => Pogoed?.Invoke();
    }
}
