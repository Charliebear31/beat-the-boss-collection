using System;
using System.Collections.Generic;
using UnityEngine;

public class BranderWeaponScript : TouchHoldWeaponScript
{
	public float BurnTime = 3f;

	public float BurnDamageCooldown = 0.2f;

	public float[] BetweenBurnCooldown = new float[2] { 3f, 1f };

	public float RemainMaxAlpha = 1f;

	public Transform AnchorTransform;

	public AudioClip sizzlingEndSound;

	private AudioSource sizzlingSound;

	public tk2dSprite BranderImage;

	public string HotBranderImageName = "BranderHot";

	public string CoolBranderImageName = "Brander";

	private bool isBurning;

	private bool canBurn = true;

	private float startBurnTime;

	public ParticleSystem[] allHotPS;

	private HashSet<string> BrandsAppeared = new HashSet<string>();

	protected override void Update()
	{
		if (!isBurning)
		{
			base.Update();
		}
	}

	protected void OnTriggerEnter(Collider collider)
	{
		CheckAndBurn(collider);
	}

	protected void OnTriggerStay(Collider collider)
	{
		CheckAndBurn(collider);
	}

	private void CheckAndBurn(Collider collider)
	{
		if (!canBurn || !(collider.gameObject.name == "head"))
		{
			return;
		}
		if (boss == null)
		{
			boss = PlayScene.instance.GetBoss();
		}
		if (!(boss == null))
		{
			isBurning = true;
			canBurn = false;
			startBurnTime = Time.time;
			HingeJoint hingeJoint = base.gameObject.AddComponent<HingeJoint>();
			if (AnchorTransform != null)
			{
				hingeJoint.anchor = AnchorTransform.localPosition;
			}
			hingeJoint.axis = Vector3.back;
			hingeJoint.connectedBody = boss.head.GetComponent<Rigidbody>();
			InvokeRepeating("DoBurnDamage", 0f, BurnDamageCooldown);
			Invoke("StopBurning", BurnTime);
			if (!SoundManager.instance.IsSoundMuted())
			{
				sizzlingSound = AnchorTransform.gameObject.GetComponent<AudioSource>();
				sizzlingSound.Play();
			}
		}
	}

	private void DoBurnDamage()
	{
		if (boss == null)
		{
			boss = PlayScene.instance.GetBoss();
		}
		if (!(boss == null))
		{
			SendBossDamage(boss.head, iCanSetExpression: true);
			Vector3 position = AnchorTransform.position;
			position.z = -0.7f;
			PlayScene.instance.InstantiateManagedGO(GetExplosionPrefabOnBoss(), position, Quaternion.identity);
		}
	}

	private void StopBurning()
	{
		CancelInvoke("DoBurnDamage");
		if (isBurning)
		{
			if (sizzlingSound != null)
			{
				sizzlingSound.Stop();
			}
			if (boss == null)
			{
				boss = PlayScene.instance.GetBoss();
			}
			if (boss != null)
			{
				SoundManager.instance.PlaySound(sizzlingEndSound, boss.head.transform.position);
			}
			else
			{
				SoundManager.instance.PlaySound(sizzlingEndSound);
			}
			if (boss != null && remainPrefabs.Length > 0)
			{
				Vector3 position = AnchorTransform.position;
				position.z = -0.51026f;
				GameObject gameObject = PlayScene.instance.InstantiateManagedGO(remainPrefabs[0], position, Quaternion.identity);
				BranderRemainScript component = gameObject.GetComponent<BranderRemainScript>();
				gameObject.transform.parent = boss.head.transform;
				float num = Time.time - startBurnTime;
				float num2 = Mathf.Min(num / BurnTime, 1f);
				num2 *= RemainMaxAlpha;
				string text = component.InitRemain(num2, currentSkin);
				if (weaponID == WeaponID.Brander && text != string.Empty)
				{
					BrandsAppeared.Add(text);
					if (BrandsAppeared.Count >= component.ScarImageNames.Length)
					{
						if (GameModel.isTestMode)
						{
							Debug.Log("All brands seen.");
						}
						ObjectiveModel.instance.AddToObjective(ObjectiveID.ObjTrivia24, 1);
					}
				}
			}
			Invoke("SetCanBurn", BetweenBurnCooldown[base.weaponLevelInInt]);
			BranderImage.SetSprite(CoolBranderImageName);
			ParticleSystem[] array = allHotPS;
			foreach (ParticleSystem particleSystem in array)
			{
				particleSystem.enableEmission = false;
			}
		}
		HingeJoint component2 = base.gameObject.GetComponent<HingeJoint>();
		if (component2 != null)
		{
			UnityEngine.Object.Destroy(component2);
		}
		isBurning = false;
	}

	private void SetCanBurn()
	{
		canBurn = true;
		BranderImage.SetSprite(HotBranderImageName);
		ParticleSystem[] array = allHotPS;
		foreach (ParticleSystem particleSystem in array)
		{
			particleSystem.enableEmission = true;
		}
	}

	public override void HideWeapon(Vector3 iBeganPos, Vector3 iEndedPos)
	{
		CancelInvoke("StopBurning");
		StopBurning();
		base.HideWeapon(iBeganPos, iEndedPos);
	}

	public override void InitializeCustomization(SkinID skinID)
	{
		isCustomizable = true;
		currentSkin = skinID;
		WeaponInfo weaponInfo = GameModel.instance.weaponModel.GetWeaponInfo(weaponID);
		weaponInfo.updatedWeaponSkinDelegate = (WeaponInfo.UpdatedWeaponSkinDelegate)Delegate.Combine(weaponInfo.updatedWeaponSkinDelegate, new WeaponInfo.UpdatedWeaponSkinDelegate(SkinChangeHandler));
	}

	protected override void SkinChangeHandler(WeaponID wepID, SkinID sknID)
	{
		if (weaponID != wepID)
		{
			Debug.LogWarning("Mismatched weapon id");
		}
		else
		{
			currentSkin = sknID;
		}
	}
}
