using UnityEngine;

public class WaterGunWeaponScript : GunWeaponScript
{
	public bool isHotWater;

	public GameObject HotWaterHitPS;

	public WaterGunWeaponManager WaterGunManager;

	private Color HotBossColor = new Color(1f, 0.5f, 0.5f, 1f);

	protected override void OnCollisionEnter(Collision iCollision)
	{
		if (iCollision.gameObject.tag == GHConst.TAG_BODY_PART && isHotWater)
		{
			woundID = WoundID.Swollen;
			GameObject gameObject = null;
			if (HotWaterHitPS != null)
			{
				gameObject = PlayScene.instance.InstantiateManagedGO(HotWaterHitPS, iCollision.transform.position + new Vector3(0f, 0f, -0.01f), Quaternion.identity);
			}
			if (gameObject != null)
			{
				gameObject.transform.parent = iCollision.transform;
			}
			if (WaterGunManager != null && !PlayScene.instance.GetBoss().IsBossDead())
			{
				if (!WaterGunManager.colorHasChanged())
				{
					PlayScene.instance.GetBoss().changeEntireBossColour(HotBossColor, 1f, dontHealColourUntilNextDeath: true);
					WaterGunManager.changeColorBack();
				}
				WaterGunManager.updateHitTimeStamp();
			}
		}
		base.OnCollisionEnter(iCollision);
	}
}
