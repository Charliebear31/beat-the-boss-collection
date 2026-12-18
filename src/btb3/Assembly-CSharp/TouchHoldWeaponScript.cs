using UnityEngine;

public class TouchHoldWeaponScript : WeaponScript
{
	public bool LookRotation = true;

	public float MaxDragSpeed = 10f;

	protected BossScript boss;

	private float timestamp;

	protected override void Start()
	{
		base.Start();
		boss = PlayScene.instance.GetBoss();
	}

	protected override void Update()
	{
		base.Update();
		if (LookRotation)
		{
			if (boss == null)
			{
				boss = PlayScene.instance.GetBoss();
			}
			Quaternion rotation = Quaternion.LookRotation(boss.head.transform.position - theTransform.transform.position, new Vector3(0f, 0f, -1f));
			rotation.x = 0f;
			rotation.y = 0f;
			base.gameObject.transform.rotation = rotation;
		}
	}

	public virtual void MoveWeapon(Vector3 iBeganPos, Vector3 iEndedPos)
	{
		float num = Time.time - timestamp;
		Vector3 b = iEndedPos;
		b.z = ((!weaponInFrontOfBoss) ? (-0.48f) : (-0.54f));
		theTransform.position = Vector3.Lerp(theTransform.position, b, num * MaxDragSpeed);
		timestamp = Time.time;
	}

	public virtual void HideWeapon(Vector3 iBeganPos, Vector3 iEndedPos)
	{
		theTransform.position = GHConst.POS_OFF_SCREEN;
	}
}
