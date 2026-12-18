using System.Collections;
using UnityEngine;

public class StageDropItemWeaponPartScript : StageDropItemScript
{
	public delegate void SpawnItemDelegate(GameObject original, GameObject spawned);

	public Color[] colors;

	public tk2dSprite bottomImage;

	protected static Vector3 DROPPED_SIZE = new Vector3(0.4f, 0.4f, 0.4f);

	protected WeaponPartID weaponPartToSpawn;

	private Transform theTransform;

	private Color thisColor;

	public SpawnItemDelegate spawnItemDelegate;

	private new void Start()
	{
		thisColor = new Color(1f, 1f, 1f, 1f);
		if (colors.Length > 0)
		{
			thisColor = colors[Random.Range(0, colors.Length)];
		}
		if (bottomImage != null)
		{
			bottomImage.color = thisColor;
		}
		base.gameObject.transform.localScale = DROPPED_SIZE;
		theTransform = base.transform;
		StartCoroutine(CheckIfDropOutOfStageEnum());
	}

	private IEnumerator CheckIfDropOutOfStageEnum()
	{
		while (base.gameObject.active)
		{
			yield return new WaitForSeconds(1f);
			if (theTransform != null)
			{
				float distanceToOrign = theTransform.position.sqrMagnitude;
				if (distanceToOrign > 100f && PlayScene.instance.GetCurrentBoss() != null)
				{
					base.transform.position = PlayScene.instance.GetCurrentBoss().headTransform.position;
				}
			}
		}
	}

	public void SetContents(WeaponPartID weaponPartID)
	{
		weaponPartToSpawn = weaponPartID;
	}

	protected override void CollectItem()
	{
		MonoBehaviour.print("AAAAA");
		if (!isCollecting)
		{
			isCollecting = true;
			GHTool.PlaySound(collectSound, 0.5f);
			if (iRewardType == RewardType.WeaponPart)
			{
				StartCoroutine(CollectSoon());
			}
		}
	}

	protected override IEnumerator CollectSoon()
	{
		if (isCollecting)
		{
			yield return new WaitForSeconds(Random.value * 0.5f);
			if (base.collider != null)
			{
				Object.Destroy(base.collider);
			}
			GameObject weaponPartItemPrefab = Resources.Load("HUD/WeaponPartItem") as GameObject;
			GameObject weaponPartItemGO = GHTool.CreateHUDPrefab(weaponPartItemPrefab, base.gameObject.transform.position, thisColor);
			WeaponPartItemScript weaponPartItem = weaponPartItemGO.GetComponent<WeaponPartItemScript>();
			weaponPartItem.transform.localScale = DROPPED_SIZE;
			if (spawnItemDelegate != null)
			{
				spawnItemDelegate(base.gameObject, weaponPartItemGO);
			}
			if (weaponPartToSpawn != 0)
			{
				weaponPartItem.InitScript(weaponPartToSpawn, iShowReward: false);
			}
			else
			{
				weaponPartItem.InitScript(GameModel.instance.PickBossDroppedWeaponPart(), iShowReward: false);
			}
			Object.Destroy(base.gameObject);
		}
		yield return null;
	}
}
