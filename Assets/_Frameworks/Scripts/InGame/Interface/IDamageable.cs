using UnityEngine;

namespace InGame.Interface
{
    public interface IDamageable
    {
        void TakeDamage(GameObject instigator, int damageAmount);
    }
}
