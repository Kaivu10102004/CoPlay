using System.Collections;
using UnityEngine;

public class MechanicsTrigger : MonoBehaviour
{
    public static MechanicsTrigger Instance;


    [Header("Not SLime")]
    public GameObject mudPool;
    public GameObject BombSlow;
    public GameObject smallPotion;

    [Header("Common")]
    public GameObject Spring;
    public Sprite SlowHammer;
    public Sprite lightFlicker;
    public GameObject lightFlickerer;
    public Sprite horn;
    public Sprite slimeCookie;
    public GameObject saltWater;
    public GameObject quickSand;
    public GameObject jingleBell;

    [Header("Kha")]
    public GameObject Meteor;
    public Sprite levelingTalisman;
    public Sprite ragePotion;
    public Sprite SpeedyBoot;
    public GameObject sauceBomb;
    public Sprite slowTime;
    public GameObject slimeBait;
    public Sprite slimeSword;

    [Header("Hiem")]
    public GameObject forstWand;
    public Sprite reviveTalisman;
    public GameObject rainSlime;
    public Sprite immortalPotion;
    public Sprite soulSuckingSword;
    public Sprite ancientBook;

    [Header("Tinh Anh")]
    public Sprite goliathArmor;
    public Sprite slimeCall;
    public Sprite divineWand;


    [Header("Slimes")]
    public GameObject slime;
    public GameObject EliteSlime;
    public GameObject poisonSlime;
    public GameObject SplitSlime;
    public GameObject KnockbackSlime;
    public GameObject ExplosiveSlime;
    public GameObject kingSlime;
    public GameObject fireSlime;

    [Header("Sprites")]





    [Header("effect")]
    public ParticleSystem SummoningEffect;
    public ParticleSystem SlimeDieEffect;
    public ParticleSystem particlePrefab;
    void Awake()
    {
        Instance = this;
    }

    /// <summary>
    /// Runs the same summon / shop ability logic used by <see cref="DraggableShopItem"/> (local or after <see cref="ShopSummonPhotonEventBus"/> on all peers).
    /// </summary>
    public void ExecuteShopAbility(DraggableShopItem.AbilityType abilityType, Vector3 spawnPos)
    {
        switch (abilityType)
        {
            case DraggableShopItem.AbilityType.Slime:
                SummonSlime(spawnPos, 1);
                break;
            case DraggableShopItem.AbilityType.FiveSlime:
                SummonSlime(spawnPos, 5);
                break;
            case DraggableShopItem.AbilityType.StickyDrySlime:
                StickyDrySlime(spawnPos);
                break;
            case DraggableShopItem.AbilityType.SlowBomb:
                SlowBomb(spawnPos);
                break;
            case DraggableShopItem.AbilityType.SmallHealingPotion:
                SmallHealingPotion(spawnPos);
                break;
            case DraggableShopItem.AbilityType.LightFlicker:
                LightFlicker();
                break;
            case DraggableShopItem.AbilityType.Spring:
                TriggerSpring(spawnPos);
                break;
            case DraggableShopItem.AbilityType.Hammer:
                TriggerHammer(spawnPos);
                break;
            case DraggableShopItem.AbilityType.SummoningHorn:
                HornSummoning();
                break;
            case DraggableShopItem.AbilityType.SlimeCookie:
                SlimeCookie();
                break;
            case DraggableShopItem.AbilityType.SaltWater:
                SaltWater(spawnPos);
                break;
            case DraggableShopItem.AbilityType.ExplosiveSlime:
                SummoningExplosiveSlime(spawnPos);
                break;
            case DraggableShopItem.AbilityType.Quicksand:
                QuickSand(spawnPos);
                break;
            case DraggableShopItem.AbilityType.PoisonSlime:
                SummoningPoisonSlime(spawnPos);
                break;
            case DraggableShopItem.AbilityType.JingleBell:
                JingleBell(spawnPos);
                break;
            case DraggableShopItem.AbilityType.EliteSlime:
                SummoningEliteSlime(spawnPos);
                break;
            case DraggableShopItem.AbilityType.MeteorRain:
                MeteorRain(spawnPos);
                break;
            case DraggableShopItem.AbilityType.LevelingTalisman:
                LevelingTalisman();
                break;
            case DraggableShopItem.AbilityType.RagingPotion:
                RagingPotion();
                break;
            case DraggableShopItem.AbilityType.SplitSlime:
                SummoningSplitSlime(spawnPos);
                break;
            case DraggableShopItem.AbilityType.SpeeddyBoot:
                SpeeddyBoot();
                break;
            case DraggableShopItem.AbilityType.KnockbackSlime:
                SummoningKnockBackSlime(spawnPos);
                break;
            case DraggableShopItem.AbilityType.SauceBomb:
                SauceBomb(spawnPos);
                break;
            case DraggableShopItem.AbilityType.SlowedTime:
                SlowedTime();
                break;
            case DraggableShopItem.AbilityType.SlimeBait:
                SlimeBait(spawnPos);
                break;
            case DraggableShopItem.AbilityType.SlimeSword:
                SlimeSword();
                break;
            case DraggableShopItem.AbilityType.KingSlime:
                KingSlime(spawnPos);
                break;
            case DraggableShopItem.AbilityType.FrostWand:
                FrostWand(spawnPos);
                break;
            case DraggableShopItem.AbilityType.ReviveTalisman:
                ReviveTalisman();
                break;
            case DraggableShopItem.AbilityType.ImmortalPotion:
                ImmortalPotion();
                break;
            case DraggableShopItem.AbilityType.SlimeRain:
                SlimeRain();
                break;
            case DraggableShopItem.AbilityType.SoulSuckingSword:
                SoulSuckingSword();
                break;
            case DraggableShopItem.AbilityType.AncientBook:
                AncientBook();
                break;
            case DraggableShopItem.AbilityType.FireSlime:
                FIreSlime(spawnPos);
                break;
            case DraggableShopItem.AbilityType.GoliathArmor:
                GoliathArmor();
                break;
            case DraggableShopItem.AbilityType.SlimeCall:
                SlimeCall();
                break;
            case DraggableShopItem.AbilityType.DestructionWand:
                DestructionWand();
                break;
        }
    }

    public void TriggerItemPop(Sprite itemSprite = null, GameObject itemPrefab = null)
    {
        StartCoroutine(PlayEffect(itemSprite, itemPrefab));
    }

    IEnumerator PlayEffect(Sprite itemSprite, GameObject itemPrefab)
    {
        GameObject itemObj;

        if (itemPrefab != null)
        {
            itemObj = Instantiate(itemPrefab);
        }
        else if (itemSprite != null)
        {
            itemObj = new GameObject("PopupItem");
            SpriteRenderer sr = itemObj.AddComponent<SpriteRenderer>();
            sr.sprite = itemSprite;
            sr.sortingOrder = 100;
        }
        else
        {
           yield break;
        }

        Vector3 spawnPos = Camera.main.ViewportToWorldPoint(new Vector3(0.5f, 0.5f, 10f));
        itemObj.transform.position = spawnPos;
        Vector3 baseScale = itemObj.transform.localScale;

        Renderer targetRenderer = itemObj.GetComponentInChildren<Renderer>();
        Color startColor = targetRenderer != null ? targetRenderer.material.color : Color.white;

        float elapsed = 0f;
        while (elapsed < 0.2f)
        {
            float t = elapsed / 0.2f;
            itemObj.transform.localScale = Vector3.Lerp(Vector3.zero, baseScale * 1f, t);
            elapsed += Time.deltaTime;
            yield return null;
        }

        elapsed = 0f;
        while (elapsed < 0.3f)
        {
            float t = elapsed / 0.3f;
            itemObj.transform.localScale = Vector3.Lerp(baseScale * 1f, Vector3.zero, t);

            if (targetRenderer != null)
            {
                Color newColor = startColor;
                newColor.a = Mathf.Lerp(startColor.a, 0, t);
                targetRenderer.material.color = newColor;
            }

            elapsed += Time.deltaTime;
            yield return null;
        }

        if (particlePrefab != null)
        {
            Instantiate(particlePrefab, itemObj.transform.position, Quaternion.identity);
        }

        Destroy(itemObj);
    }


    /// <summary>
    /// Spawns a summoned monster through the network bus and plays the local summon VFX.
    ///
    /// <see cref="ExecuteShopAbility"/> already runs on every peer (the shop event bus
    /// broadcasts the drag-drop), so the monster itself must only be created by the
    /// authoritative peer and replicated — otherwise each client would build its own copy.
    /// The particle effect stays local because it is pure presentation.
    /// </summary>
    private void SummonNetworkedMonster(GameObject monsterPrefab, Vector3 pos)
    {
        if (monsterPrefab != null && MonsterNetworkIdentity.HasMonsterAuthority)
        {
            MonsterSpawnPhotonEventBus.SpawnMonster(monsterPrefab, pos);
        }

        if (SummoningEffect != null)
        {
            Instantiate(SummoningEffect, pos, Quaternion.identity);
        }
    }

    //Phe Lieu
    public void SummonSlime(Vector3 pos, int num)
    {
        for (int i = 0; i < num; i++)
        {
            SummonNetworkedMonster(slime, pos);
        }
    }
    public void SmallHealingPotion(Vector3 pos)
    {
        GameObject player = GameObject.FindWithTag("Player");
        Instantiate(smallPotion, pos, Quaternion.identity);
    }
    public void StickyDrySlime(Vector3 pos) => Instantiate(mudPool, pos, Quaternion.identity);
    public void SlowBomb(Vector3 pos) => Instantiate(BombSlow, pos, Quaternion.identity);


    //Common
    public void LightFlicker()
    {
        TriggerItemPop(lightFlicker);
        Instantiate(lightFlickerer);
    }

    public void TriggerSpring(Vector3 pos) => Instantiate(Spring, pos, Quaternion.identity);
    public void TriggerHammer(Vector3 pos)
    {
        // Stat changes belong to the peer running the monster AI; its move speed is what
        // PhotonTransformView replicates. Applying them on an observer too would fight the
        // incoming stream and slow that client's copies twice.
        if (MonsterNetworkIdentity.HasMonsterAuthority)
        {
            StartCoroutine(Hammer());
        }

        TriggerItemPop(SlowHammer);
    }
    IEnumerator Hammer()
    {
        EnemyBase[] slimes = Object.FindObjectsByType<EnemyBase>(FindObjectsSortMode.None);
        foreach (EnemyBase enemy in slimes)
        {
            enemy.moveSpeed *= 0.9f;
        }
        yield return new WaitForSeconds(10f);
        foreach (EnemyBase enemy in slimes)
        {
            enemy.moveSpeed *= 10/9f;
        }
    }

    public void HornSummoning()
    {
        TriggerItemPop(horn);
    }

    public void SlimeCookie()
    {
        TriggerItemPop(horn);

        // Attack damage is resolved on the authoritative peer only (see MonsterBase.TakeDamage).
        if (!MonsterNetworkIdentity.HasMonsterAuthority)
        {
            return;
        }

        SlimeMonster[] slimes = Object.FindObjectsByType<SlimeMonster>(FindObjectsSortMode.None);
        foreach (MonsterBase enemy in slimes) {
            StartCoroutine(SlimeNeutralize(enemy));
        }
    }
    IEnumerator SlimeNeutralize(MonsterBase slime)
    {
        var temp = slime.attackDamage;
        slime.attackDamage = 0f;

        yield return new WaitForSeconds(5);
        slime.attackDamage = temp;
    }
    public void SaltWater(Vector3 pos) => Instantiate(saltWater, pos, Quaternion.identity);
    public void SummoningExplosiveSlime(Vector3 spawnPos)
    {
        SummonNetworkedMonster(ExplosiveSlime, spawnPos);
    }
    public void QuickSand(Vector3 spawnPos)
    {

    }
    public void SummoningPoisonSlime(Vector3 spawnPos)
    {
        SummonNetworkedMonster(poisonSlime, spawnPos);
    }
    public void JingleBell(Vector3 spawnPos)
    {
        
    }
    public void SummoningEliteSlime(Vector3 spawnPos)
    {
        SummonNetworkedMonster(EliteSlime, spawnPos);
    }


    //Kha
    public void MeteorRain(Vector3 pos) => Instantiate(Meteor, pos, Quaternion.identity);

    public void LevelingTalisman()
    {

    }

    public void RagingPotion()
    {

    }
    public void SummoningSplitSlime(Vector3 spawnPos)
    {
        SummonNetworkedMonster(SplitSlime, spawnPos);
    }
    public void SpeeddyBoot()
    {
        StartCoroutine(SpeedBoot());
    }

    IEnumerator SpeedBoot()
    {
        PlayerMovement player = GameObject.FindWithTag("Player").GetComponent<PlayerMovement>();
        //player.moveSpeed *= 1.2f;
        yield return new WaitForSeconds(10);

        //player.moveSpeed *= 5f / 6f;

    }

    public void SummoningKnockBackSlime(Vector3 spawnPos)
    {
        SummonNetworkedMonster(KnockbackSlime, spawnPos);
    }

    public void SauceBomb(Vector3 pos) => Instantiate(sauceBomb, pos, Quaternion.identity);
    public void SlowedTime()
    {
        StartCoroutine(TimeSlower());
    }
    IEnumerator TimeSlower()
    {
        Time.timeScale = 0.5f;
        yield return new WaitForSeconds(2);
        Time.timeScale = 1f;
    }
    public void SlimeBait(Vector3 spawnPos)
    {

    }

    public void SlimeSword()
    {

    }







    //Hiem
    public void KingSlime(Vector3 spawnPos)
    {
        SummonNetworkedMonster(kingSlime, spawnPos);
    }
    public void FrostWand(Vector3 spawnPos)
    {

    }
    public void ReviveTalisman()
    {

    }
    public void ImmortalPotion()
    {

    }
    public void SlimeRain()
    {

    }
    public void SoulSuckingSword()
    {

    }
    public void AncientBook()
    {

    }


    //Tinh Anh
    public void FIreSlime(Vector3 spawnPos)
    {
        SummonNetworkedMonster(fireSlime, spawnPos);
    }
    public void GoliathArmor()
    {

    }
    public void SlimeCall()
    {

    }
    public void DestructionWand()
    {
        SlimeMonster[] slimes = Object.FindObjectsByType<SlimeMonster>(FindObjectsSortMode.None);
        foreach (MonsterBase enemy in slimes)
        {
            Instantiate(SlimeDieEffect, enemy.transform.position, Quaternion.identity);

            // Kill through the normal death path: it plays the animation, freezes physics and
            // lets MonsterNetworkVitalitySync report the death to observers, which then run
            // their own Die(). Destroying the object outright here would only clear this
            // screen and leave the monster alive elsewhere.
            if (MonsterNetworkIdentity.HasMonsterAuthority)
            {
                enemy.Die();
            }
        }
    }
}