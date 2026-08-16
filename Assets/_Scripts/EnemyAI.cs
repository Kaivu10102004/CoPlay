using System.Collections;
using UnityEngine;

public class EnemyAI : MonsterBase
{
    [SerializeField] private float roamingInterval = 2f;

    protected override void Start()
    {
        base.Start();
        StartCoroutine(RoamingRoutine());
    }

    private IEnumerator RoamingRoutine()
    {
        while (!IsDead)
        {
            if (BrainState != MonsterBrainState.Roaming)
            {
                yield return null;
                continue;
            }

            SetMoveDirection(GetRoamingDirection());
            yield return new WaitForSeconds(roamingInterval);
        }
    }

    private Vector2 GetRoamingDirection()
    {
        return new Vector2(Random.Range(-1f, 1f), Random.Range(-1f, 1f)).normalized;
    }
}
