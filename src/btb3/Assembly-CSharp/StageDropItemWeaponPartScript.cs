using System.Collections;
using UnityEngine;

public class StageDropItemWeaponPartScript : StageDropItemScript
{
	public delegate void SpawnItemDelegate(GameObject original, GameObject spawned);

	public Color[] colors;

	public tk2dSprite bottomImage;

	public GameObject weaponPartItemPrefab;

	protected WeaponPartID weaponPartToSpawn;

	public SpawnItemDelegate spawnItemDelegate;

	protected static Vector3 DROPPED_SIZE = new Vector3(0.4f, 0.4f, 0.4f);

	protected Transform theTransform;

	private Color thisColor;

	protected override void Start()
	{
		base.Start();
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
		while (base.gameObject.activeSelf)
		{
			yield return new WaitForSeconds(1f);
			if (theTransform != null)
			{
				float sqrMagnitude = theTransform.position.sqrMagnitude;
				if (sqrMagnitude > 100f && PlayScene.instance.GetCurrentBoss() != null)
				{
					base.transform.position = PlayScene.instance.GetCurrentBoss().headTransform.position;
				}
				continue;
			}
			break;
		}
	}

	public void SetContents(WeaponPartID weaponPartID)
	{
		weaponPartToSpawn = weaponPartID;
	}

	protected override IEnumerator CollectSoon()
	{
		if (isCollecting)
		{
			yield return new WaitForSeconds(Random.value * 0.5f);
			if (GetComponent<Collider>() != null)
			{
				Object.Destroy(GetComponent<Collider>());
			}
			GameObject weaponPartItemGO = GHTool.CreateHUDPrefab(weaponPartItemPrefab, base.gameObject.transform.position);
			if (weaponPartItemGO != null)
			{
				weaponPartItemGO.transform.localScale = DROPPED_SIZE;
				if (weaponPartItemGO.GetComponent<WeaponPartItemScript>() != null)
				{
					weaponPartItemGO.GetComponent<WeaponPartItemScript>().setColor(thisColor);
					weaponPartItemGO.GetComponent<WeaponPartItemScript>().Start();
					if (weaponPartToSpawn != 0)
					{
						weaponPartItemGO.GetComponent<WeaponPartItemScript>().weaponPartID = weaponPartToSpawn;
					}
				}
			}
			if (spawnItemDelegate != null)
			{
				spawnItemDelegate(base.gameObject, weaponPartItemGO);
			}
			Object.Destroy(base.gameObject);
		}
		yield return null;
	}
}
