using UnityEngine;

public class WeaponPartStageObjectScript : StageObjectScript
{
	public WeaponPartID weaponPartID;

	public WeaponPartInfo weaponPartInfo;

	public bool showReward;

	protected override void Start()
	{
		base.Start();
		weaponPartInfo = GameModel.instance.GetWeaponPartInfo(weaponPartID);
		if (!weaponPartInfo.hasFound)
		{
		}
	}

	protected override void Update()
	{
		base.Update();
	}

	protected override void ClickAction(Vector3 iBeganPos, Vector3 iCurrentPos)
	{
		weaponPartInfo.MakeWeaponPartFound();
		Object.Destroy(base.gameObject);
		GHTool.PlaySound(Sound.soundPurchase);
		GameObject iPrefab = Resources.Load("HUD/WeaponPartItem") as GameObject;
		GameObject gameObject = GHTool.CreateHUDPrefab(iPrefab, new Vector2(0f, 0f));
		WeaponPartItemScript component = gameObject.GetComponent<WeaponPartItemScript>();
		component.InitScript(weaponPartID, showReward);
	}

	protected override void SwipeAction(Vector2 iSwipeNormalizedDirection, float iSwipeForce)
	{
	}
}
