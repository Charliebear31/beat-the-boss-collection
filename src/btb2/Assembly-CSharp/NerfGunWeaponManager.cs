using UnityEngine;

public class NerfGunWeaponManager : GunWeaponManager
{
	public GameObject Chamber;

	protected bool rotate;

	protected bool rotated;

	public float rotateTime = 0.3f;

	protected float rotateDelay;

	public float triggerDisplacement = 0.01f;

	protected Transform triggerT;

	protected Vector3 orgPos;

	protected bool triggerReady;

	public AudioClip NerfGunReloadSound;

	protected bool reload;

	protected float reloadTimer;

	protected int reloadNum;

	public float reloadOffset;

	private bool reloadSoundPlayed;

	protected override void Start()
	{
		base.Start();
		if (WeaponTrigger != null)
		{
			triggerT = WeaponTrigger.transform;
			orgPos = triggerT.localPosition;
			triggerReady = true;
		}
	}

	protected override void Update()
	{
		base.Update();
		if (rotateDelay > 0f)
		{
			rotateDelay -= Time.deltaTime;
		}
		if (reload && reloadTimer > 0f)
		{
			reloadTimer -= Time.deltaTime;
		}
		if (rotate && !rotated)
		{
			Chamber.GetComponent<tk2dSprite>().color = new Color(1f, 1f, 1f, 1f - rotateDelay / rotateTime);
		}
		else if (rotate)
		{
			Chamber.GetComponent<tk2dSprite>().color = new Color(1f, 1f, 1f, 1f * (rotateDelay / rotateTime));
		}
		if (rotate && rotateDelay <= 0f)
		{
			if (rotated)
			{
				rotated = false;
			}
			else
			{
				rotated = true;
			}
			rotate = false;
		}
		if (WeaponTrigger != null && triggerReady && !TriggerRotated)
		{
			triggerT.localPosition = new Vector3(orgPos.x, orgPos.y + Mathf.Abs(triggerDisplacement), orgPos.z);
		}
		else if (WeaponTrigger != null && triggerReady && TriggerRotated)
		{
			triggerT.localPosition = new Vector3(orgPos.x, orgPos.y - Mathf.Abs(triggerDisplacement), orgPos.z);
		}
		if (reload)
		{
			if (!reloadSoundPlayed)
			{
				GHTool.PlaySound(NerfGunReloadSound, theTransform.position);
				reloadSoundPlayed = true;
			}
			if (reloadNum >= ammoCount[GetWeaponLevel()])
			{
				reload = false;
			}
			if (reloadTimer <= 0f)
			{
				reloadNum++;
				reloadTimer = (reloadTime[GetWeaponLevel()] - reloadOffset) / (float)ammoCount[GetWeaponLevel()];
			}
		}
	}

	public override void WeaponManagerAction(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, TouchType iTouchType)
	{
		float num = ammoRemain;
		base.WeaponManagerAction(iTouchedGO, iBeganPos, iEndedPos, iTouchType);
		if ((float)ammoRemain < num && Chamber != null)
		{
			rotate = true;
			rotateDelay = rotateTime;
		}
	}

	protected override void ReloadGun()
	{
		reloadNum = 0;
		reloadTimer = reloadOffset;
		reload = true;
		reloadSoundPlayed = false;
		base.ReloadGun();
	}
}
