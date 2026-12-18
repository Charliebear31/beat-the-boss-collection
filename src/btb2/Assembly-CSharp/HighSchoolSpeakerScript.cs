using System.Collections;
using UnityEngine;

public class HighSchoolSpeakerScript : StageObjectScript
{
	public AudioClip soundDmgHit;

	public GameObject soundWavePS;

	public Transform soundWaveTran;

	public int MaxHitPoints = 5;

	public float hitCoolDown = 1f;

	public float minVelSqr = 30f;

	public string WorkingImageName;

	public string BrokenImageName;

	public GameObject brokenEffectPrefab;

	protected int HP;

	protected bool canBeHit;

	protected bool isBroken;

	protected override void Start()
	{
		base.Start();
		HP = MaxHitPoints;
		canBeHit = true;
		isBroken = false;
		SetupSparksPS();
	}

	protected override void Update()
	{
		base.Update();
	}

	public bool IsBroken()
	{
		return isBroken;
	}

	public void playSoundWavePS()
	{
		if (soundWavePS != null && soundWaveTran != null)
		{
			PlayScene.instance.InstantiateManagedGO(soundWavePS, soundWaveTran.position, Quaternion.identity).transform.parent = soundWaveTran;
		}
	}

	protected void OnCollisionEnter(Collision iCollision)
	{
		if (HP > 0)
		{
			if (canBeHit && (bool)iCollision.gameObject.rigidbody && iCollision.gameObject.rigidbody.velocity.sqrMagnitude > minVelSqr)
			{
				HP--;
				canBeHit = false;
				GHTool.PlaySound(soundDmgHit, base.transform.position);
				StartCoroutine(DelayAllowHit(hitCoolDown));
				if (HP == 0)
				{
					DestroyWorkingSpeaker();
				}
			}
		}
		else
		{
			OnBrokenCollisionEnter(iCollision);
		}
	}

	protected virtual void DestroyWorkingSpeaker()
	{
		SwitchToBrokenImage();
		isBroken = true;
		if (brokenEffectPrefab != null)
		{
			PlayScene.instance.InstantiateManagedGO(brokenEffectPrefab, base.transform.position, Quaternion.identity);
		}
	}

	protected void SwitchToBrokenImage()
	{
		tk2dSprite component = base.gameObject.GetComponent<tk2dSprite>();
		if (component != null && BrokenImageName != null && BrokenImageName.Trim() != string.Empty)
		{
			int spriteIdByName = component.GetSpriteIdByName(BrokenImageName);
			if (spriteIdByName > 0)
			{
				component.spriteId = spriteIdByName;
			}
		}
	}

	protected virtual void OnBrokenCollisionEnter(Collision iCollision)
	{
	}

	protected IEnumerator DelayAllowHit(float iInterval)
	{
		yield return new WaitForSeconds(iInterval);
		canBeHit = true;
	}

	protected void SetupSparksPS()
	{
	}
}
