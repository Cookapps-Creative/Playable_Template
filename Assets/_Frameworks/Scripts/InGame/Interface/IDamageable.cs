using UnityEngine;

namespace InGame
{
    public interface IDamageable
    {
        void TakeDamage(GameObject instigator, int damageAmount);
    }
}
